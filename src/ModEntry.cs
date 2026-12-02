using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace QuickGiveUp;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string ModId = "QuickGiveUp";

    public static void Initialize()
    {
        new Harmony(ModId).PatchAll(typeof(ModEntry).Assembly);
        Log.Info($"[{ModId}] Initialized");
    }
}
