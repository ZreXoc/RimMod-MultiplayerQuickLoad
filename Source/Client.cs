using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace MultiplayerQuickLoad;

internal static class Client
{
    const string Reload = "CT.MQL.HostReload";
    static readonly Type Runtime = AccessTools.TypeByName("ColonyTogether.SessionRuntime");
    static readonly Type Remote = AccessTools.TypeByName("ColonyTogether.Remote");
    static readonly FieldInfo RemoteError = AccessTools.Field(Remote, "Error");
    static readonly FieldInfo Admitted = AccessTools.Field(Remote, "admitted");
    static readonly FieldInfo CurrentClient = AccessTools.Field(AccessTools.TypeByName("ColonyTogether.Bridge"), "Client");
    static readonly FieldInfo Connection = AccessTools.Field(Runtime, "connection");
    static readonly FieldInfo Password = AccessTools.Field(Connection.FieldType, "Password");
    static readonly FieldInfo RetryJoin = AccessTools.Field(Runtime, "retryJoin");
    static readonly FieldInfo RetryError = AccessTools.Field(Runtime, "retryError");
    static readonly FieldInfo Lifecycle = AccessTools.Field(Runtime, "Lifecycle");
    static readonly PropertyInfo Generation = AccessTools.Property(Lifecycle.FieldType, "Generation");
    static readonly MethodInfo BeginJoin = AccessTools.Method(Runtime, "BeginJoin");
    static readonly MethodInfo HostEnded = AccessTools.Method(AccessTools.TypeByName("ColonyTogether.ModSettingsProfile"), "HostEnded");
    static readonly Action<Action, Action<Exception>> AfterPatches = AccessTools.Method(Runtime, "AfterSessionPatches").CreateDelegate<Action<Action, Action<Exception>>>();
    static long SessionNumber => (long)Generation.GetValue(Lifecycle.GetValue(null));
    static bool Idle => Current.ProgramState == ProgramState.Entry && Connection.GetValue(null) == null;

    [ThreadStatic] static bool sendingReload;
    internal static void NotifyReload(Action farewell)
    {
        sendingReload = true;
        try { farewell(); }
        finally { sendingReload = false; }
    }

    [HarmonyPatch("ColonyTogether.SessionFarewell", "Deliver")]
    static class Farewell
    {
        // Change just this farewell's native terminal reason, before native queue drain.
        static string Reason(string original) => sendingReload ? Reload : original;
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // MP 0.60 loads the reason from a generated field instead of a literal.
            var setter = AccessTools.PropertySetter(AccessTools.TypeByName("ColonyTogether.Packet"), "Error");
            int matches = 0;
            foreach (var i in instructions)
            {
                if (i.Calls(setter))
                {
                    matches++;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Farewell), nameof(Reason)));
                }
                yield return i;
            }
            if (matches != 1) throw new MissingMethodException("Expected one MP farewell error assignment");
        }
    }

    // MP's retry object already includes the address/Steam target, port, name and host pin.
    // Only pass its password in memory, and only along the marked session's own retry chain.
    static object expectedRetry;
    static System.WeakReference<object> attempt;
    static long stopAt;
    static int nextAttemptNumber;

    [HarmonyPatch("ColonyTogether.SessionRuntime", "Leave")]
    static class TerminalDisconnect
    {
        static readonly FieldInfo Error = AccessTools.Field(Runtime, "Error");
        static void Prefix()
        {
            // Update sets both errors from the same reason immediately before Leave.
            // CancelJoin only sets retryError; ordinary voluntary Leave has no retry object.
            if (RetryJoin.GetValue(null) == null || Error.GetValue(null) is not string { Length: > 0 } reason ||
                !ReferenceEquals(reason, RetryError.GetValue(null)) || expectedRetry != null) return;
            CaptureRetry();
        }
    }

    static void CaptureRetry()
    {
        var remote = CurrentClient.GetValue(null);
        var old = Connection.GetValue(null);
        var next = RetryJoin.GetValue(null);
        expectedRetry = null;
        if (remote == null || old == null || next == null) return;
        var reason = (string)RemoteError.GetValue(remote);
        bool admitted = (bool)Admitted.GetValue(remote);
        if (reason == Reload && admitted)
        {
            nextAttemptNumber = 1;
            stopAt = Environment.TickCount64 + 300_000;
        }
        else if (admitted || attempt == null || !attempt.TryGetTarget(out var owned) || owned != old ||
                 reason is not ("CT.Join.CannotReach" or "CT.Join.ConnectionLost" or "CT.Steam.ConnectFailed" or
                     "CT.Refuse.ServerStarting" or "CT.Refuse.HandshakeTimeout" or "CT.Refuse.RateLimit" or
                     "CT.Refuse.AlreadyConnected" or "CT.Refuse.SendBacklog"))
            return;
        else
            nextAttemptNumber++;
        attempt = null;
        if (Environment.TickCount64 >= stopAt)
        {
            RetryError.SetValue(null, "MQL.RejoinTimeout".Translate().ToString());
            return;
        }
        // MP only retains synced settings for its own HostLeft reasons. BeforeJoin
        // consumes that hint, so renew it for each retry of this same connection.
        HostEnded.Invoke(null, new[] { old });
        Password.SetValue(next, Password.GetValue(old));
        expectedRetry = next;
    }

    [HarmonyPatch]
    static class RetryDialog
    {
        // ShowRetry's name is generated in 0.60. Only the dialog consumes retryError.
        static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(Runtime).Single(m =>
            m.IsStatic && m.ReturnType == typeof(void) && m.GetParameters().Length == 0 &&
            PatchProcessor.GetOriginalInstructions(m).Any(i => i.LoadsField(RetryError)));
        static bool Prefix()
        {
            var next = expectedRetry;
            expectedRetry = null;
            if (next == null || next != RetryJoin.GetValue(null)) return true;
            RetryJoin.SetValue(null, null);
            RetryError.SetValue(null, "");
            Find.WindowStack.Add(new WaitWindow(next, nextAttemptNumber));
            return false;
        }
    }

    sealed class WaitWindow(object target, int attemptNumber) : Window
    {
        readonly long session = SessionNumber;
        long after = Environment.TickCount64 + (attemptNumber == 1 ? 2_000 : 4_000);
        readonly TaggedString reconnect = "MQL.ReconnectNow".Translate();
        readonly TaggedString cancel = "Cancel".Translate();
        int displayedSeconds = -1;
        TaggedString status;
        public override Vector2 InitialSize => new(440f, 155f);
        public override void PreOpen()
        {
            absorbInputAroundWindow = true;
            closeOnCancel = true;
            base.PreOpen();
        }
        public override void DoWindowContents(Rect r)
        {
            int seconds = (int)((Math.Max(0L, after - Environment.TickCount64) + 999) / 1000);
            if (seconds != displayedSeconds)
            {
                status = "MQL.WaitForHost".Translate(attemptNumber, seconds);
                displayedSeconds = seconds;
            }
            Widgets.Label(new Rect(0, 0, r.width, r.height - 45), status);
            float half = r.width / 2;
            if (Widgets.ButtonText(new Rect(half - 166, r.height - 38, 160, 38), reconnect)) after = 0;
            if (Widgets.ButtonText(new Rect(half + 6, r.height - 38, 160, 38), cancel)) Close();
        }
        public override void WindowUpdate()
        {
            base.WindowUpdate();
            if (!Idle || SessionNumber != session) { Close(false); return; }
            if (Environment.TickCount64 < after || LongEventHandler.AnyEventNowOrWaiting) return;
            Close(false);
            AfterPatches(() =>
            {
                if (!Idle || SessionNumber != session) return;
                if (Environment.TickCount64 >= stopAt) { Failed("MQL.RejoinTimeout".Translate()); return; }
                attempt = new System.WeakReference<object>(target);
                BeginJoin.Invoke(null, new[] { target });
            }, e => Failed(e.GetBaseException().Message));
        }
        static void Failed(string text)
        {
            attempt = null;
            Messages.Message(text, RimWorld.MessageTypeDefOf.RejectInput, false);
        }
    }
}
