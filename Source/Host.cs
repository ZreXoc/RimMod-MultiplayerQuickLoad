using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MultiplayerQuickLoad;

internal static class Host
{
    // Re-enter MP's saved-game hosting flow to create a fresh authority and roster.
    private static readonly Type Runtime = AccessTools.TypeByName("ColonyTogether.SessionRuntime");
    private static readonly Func<bool> NativeHost = AccessTools.PropertyGetter(Runtime, "NativeHost").CreateDelegate<Func<bool>>();
    private static readonly Func<bool> Dedicated = AccessTools.PropertyGetter(AccessTools.TypeByName("ColonyTogether.DedicatedServer"), "On").CreateDelegate<Func<bool>>();
    private static readonly Func<bool> Autosaving = AccessTools.PropertyGetter(AccessTools.TypeByName("ColonyTogether.SlicedAutosave"), "Holding").CreateDelegate<Func<bool>>();
    private static readonly MethodInfo GetLobby = AccessTools.PropertyGetter(Runtime, "Lobby");
    private static readonly FieldInfo Settings = AccessTools.Field(GetLobby.ReturnType, "Settings");
    private static readonly MethodInfo Copy = AccessTools.Method(Settings.FieldType, "Copy");
    private static readonly Func<bool> Production = AccessTools.PropertyGetter(Runtime, "Production").CreateDelegate<Func<bool>>();
    private static readonly Action<bool, bool> Farewell = AccessTools.Method(AccessTools.TypeByName("ColonyTogether.SessionFarewell"), "Send").CreateDelegate<Action<bool, bool>>();
    private static readonly Action Leave = AccessTools.Method(Runtime, "Leave").CreateDelegate<Action>();
    private static readonly Action<Action, Action<Exception>> AfterPatches = AccessTools.Method(Runtime, "AfterSessionPatches").CreateDelegate<Action<Action, Action<Exception>>>();
    private static readonly MethodInfo HostSavedGame = AccessTools.Method(Runtime, "HostSavedGame");

    private sealed record Save(string Name, string Path, long Length, DateTime Written)
    {
        internal bool Unchanged()
        {
            var file = new FileInfo(Path);
            return file.Exists && file.Length == Length && file.LastWriteTimeUtc == Written;
        }
    }

    private static (Task<Save> task, object lobby, Dialog_MessageBox notice, bool waiting)? checking;
    private static (Save save, object settings)? reopen;

    private static bool Hosting => Current.ProgramState == ProgramState.Playing && NativeHost() && !Dedicated();

    private static bool ShowCheckNotice(object lobby)
    {
        if (checking is not { } active || active.lobby != lobby) return false;
        if (Find.WindowStack.IsOpen(active.notice)) Find.WindowStack.Notify_ManuallySetFocus(active.notice);
        else Find.WindowStack.Add(active.notice);
        return true;
    }

    [HarmonyPatch(typeof(OptionListingUtility), nameof(OptionListingUtility.DrawOptionListing), typeof(Rect), typeof(List<ListableOption>))]
    private static class Menu
    {
        // MP removes the vanilla LoadGame option by label. Keep its action (and any
        // save-browser patches) and its original availability, including permadeath.
        [HarmonyBefore("Rimworld.Multiplayer")]
        private static void Prefix(List<ListableOption> __1)
        {
            if (!Hosting) return;
            string load = "LoadGame".Translate();
            foreach (var option in __1)
                if (option.label == load) { option.label = "MQL_LoadMenu".Translate(); break; }
        }
    }

    [HarmonyPatch(typeof(GameDataSaveLoader), nameof(GameDataSaveLoader.LoadGame), typeof(string))]
    private static class Load
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(string __0)
        {
            if (!Hosting) return true; // Includes the native client snapshot and startup loads.
            var lobby = GetLobby.Invoke(null, null);
            if (ShowCheckNotice(lobby)) return false;
            if (Current.Game.Info.permadeathMode || LongEventHandler.AnyEventNowOrWaiting || checking != null || reopen.HasValue)
            {
                Messages.Message("MQL_BlockedLoad".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("MQL_ConfirmReload".Translate(__0), () =>
            {
                if (lobby == null || !Hosting || GetLobby.Invoke(null, null) != lobby || ShowCheckNotice(lobby) || checking != null || reopen.HasValue) return;
                if (string.IsNullOrEmpty(__0) || Path.GetFileName(__0) != __0)
                {
                    Failed(new InvalidDataException());
                    return;
                }
                string path = GenFilePaths.FilePathForSavedGame(__0);
                var notice = new Dialog_MessageBox("MQL_CheckingSave".Translate(__0), "Close".Translate())
                {
                    forcePause = false, absorbInputAroundWindow = false, onlyOneOfTypeAllowed = false, soundAppear = null
                };
                checking = (Task.Run(() => Inspect(__0, path)), lobby, notice, false);
                ShowCheckNotice(lobby);
            }, destructive: true));
            return false;
        }
    }

    // Check the entire XML stream before disconnecting anyone: the vanilla preload
    // reader only inspects the header (and can continue after a malformed header).
    private static Save Inspect(string name, string path)
    {
        using var stream = File.OpenRead(path);
        var save = new Save(name, path, stream.Length, File.GetLastWriteTimeUtc(path));
        using var xml = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        if (xml.MoveToContent() != XmlNodeType.Element || xml.Name != "savegame") throw new InvalidDataException();
        bool meta = false, inGame = false, world = false, maps = false;
        while (xml.Read())
        {
            if (xml.Depth == 1)
            {
                inGame = xml.NodeType == XmlNodeType.Element && xml.Name == "game";
                if (xml.NodeType == XmlNodeType.Element && xml.Name == "meta" && !xml.IsEmptyElement) meta = true;
            }
            else if (inGame && xml.Depth == 2 && xml.NodeType == XmlNodeType.Element)
            {
                if (xml.Name == "world" && !xml.IsEmptyElement) world = true;
                if (xml.Name == "maps") maps = true;
            }
        }
        if (!meta || !world || !maps) throw new InvalidDataException();
        return save;
    }

    [HarmonyPatch(typeof(Root), "Update")]
    private static class Dispatch
    {
        private static void Postfix()
        {
            if (checking is { } active && active.task.IsCompleted)
            {
                // Send(false) skips MP's synchronous autosave flush. Let the normal
                // frame loop finish the capture before checking the file again.
                if (active.task.IsCompletedSuccessfully && Hosting && GetLobby.Invoke(null, null) == active.lobby && Autosaving())
                {
                    if (!active.waiting)
                    {
                        active.notice.text = "MQL_WaitForAutosave".Translate();
                        active.waiting = true;
                        checking = active;
                    }
                    return;
                }
                checking = null;
                Find.WindowStack.TryRemove(active.notice, false);
                try
                {
                    var save = active.task.GetAwaiter().GetResult();
                    if (!Hosting || GetLobby.Invoke(null, null) != active.lobby || LongEventHandler.AnyEventNowOrWaiting) return;
                    if (!save.Unchanged()) throw new InvalidDataException();
                    var settings = Copy.Invoke(Settings.GetValue(active.lobby), null);
                    // Send the native shutdown frame without generating or distributing
                    // a farewell save of the world the players are about to discard.
                    // toMenu=false keeps Deliver on this thread while the reload marker is set.
                    Client.NotifyReload(() => Farewell(false, false));
                    reopen = (save, settings);
                    Leave();
                }
                catch (Exception e) { reopen = null; Failed(e); }
            }
            if (reopen is not { } next || Current.Game != null || Current.ProgramState != ProgramState.Entry || LongEventHandler.AnyEventNowOrWaiting || Production()) return;
            reopen = null;
            AfterPatches(() =>
            {
                if (Production() || Current.Game != null) return;
                if (!next.save.Unchanged()) throw new InvalidDataException();
                HostSavedGame.Invoke(null, new[] { next.settings });
                // HostSavedGame opens the standard picker. The player already chose and
                // accepted version warnings in that picker before leaving the old game.
                Find.WindowStack.WindowOfType<Dialog_SaveFileList_Load>()?.Close(false);
                GameDataSaveLoader.LoadGame(next.save.Name);
            }, e =>
            {
                if (Production()) Leave();
                Failed(e);
            });
        }
    }

    private static void Failed(Exception e)
    {
        var cause = e.GetBaseException();
        Log.Warning("[MultiplayerQuickLoad] " + cause);
        string reason = cause is InvalidDataException or XmlException ? (string)"MQL_InvalidSave".Translate() : cause.Message;
        Messages.Message("MQL_ReloadFailed".Translate(reason), MessageTypeDefOf.RejectInput, false);
    }
}
