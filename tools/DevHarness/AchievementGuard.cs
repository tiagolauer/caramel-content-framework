using System.Linq;
using HarmonyLib;

namespace CaramelContentFramework.DevHarness;

internal static class AchievementGuard
{
    private const string HarmonyId = HarnessPlugin.Guid + ".achievements";

    public static bool IsOn { get; private set; }

    public static int Refused { get; private set; }

    public static void Install()
    {
        var unlock = AccessTools.Method(typeof(Achievements), nameof(Achievements.Unlock));
        if (unlock == null)
        {
            return;
        }

        new Harmony(HarmonyId).Patch(unlock, prefix: new HarmonyMethod(typeof(AchievementGuard), nameof(RefuseUnlock)));
        IsOn = Harmony.GetPatchInfo(unlock)?.Prefixes.Any(patch => patch.owner == HarmonyId) == true;
    }

    public static string Probe()
    {
        var earned = Achievements.All
            .Where(info => Achievements.IsUnlocked(info.id))
            .Select(info => (Achievements.Id?)info.id)
            .FirstOrDefault();
        if (earned == null)
        {
            return "skipped, nothing is unlocked yet";
        }

        var before = Refused;
        Achievements.Unlock(earned.Value);
        return Refused == before + 1 ? "refused" : "NOT refused";
    }

    private static bool RefuseUnlock(ref bool __result)
    {
        Refused++;
        __result = false;
        return false;
    }
}
