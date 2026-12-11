using HarmonyLib;
using Verse;

namespace MultiplayerQuickLoad;

public sealed class Bootstrap : Mod
{
    public Bootstrap(ModContentPack content) : base(content) =>
        new Harmony("zrexoc.multiplayerquickload").PatchAll(typeof(Bootstrap).Assembly);
}
