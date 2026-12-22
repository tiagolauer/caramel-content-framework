using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace CaramelContentFramework.DevHarness;

internal static class AchievementFacts
{
    private const string SteamStatsType = "Steamworks.SteamUserStats";
    private const string ReadMethod = "GetAchievementAndUnlockTime";
    private const string MachineKeyPrefix = "Ach.";
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";
    private const string NotSet = "-";
    private const string Unknown = "unknown";

    public static void Report(Action<string> report)
    {
        var read = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(SteamStatsType))
            .FirstOrDefault(type => type != null)
            ?.GetMethod(ReadMethod, BindingFlags.Public | BindingFlags.Static);
        if (read == null)
        {
            report("ACH the Steam stats API is not loaded");
            return;
        }

        var listed = 0;
        foreach (var info in Achievements.All)
        {
            var arguments = new object[] { info.apiName, false, 0u };
            var known = read.Invoke(null, arguments) is true;
            var onSteam = known && arguments[1] is true;
            var onMachine = PlayerPrefs.GetInt(MachineKeyPrefix + info.apiName, 0) == 1;
            if (!onSteam && !onMachine)
            {
                continue;
            }

            listed++;
            var when = arguments[2] is uint seconds && seconds > 0
                ? DateTimeOffset.FromUnixTimeSeconds(seconds).ToLocalTime().ToString(TimeFormat, CultureInfo.InvariantCulture)
                : NotSet;
            report($"ACH {info.apiName} \"{info.name}\" steam={(known ? onSteam.ToString() : Unknown)} at={when} machine={onMachine}");
        }

        report($"ACH end listed={listed} of {Achievements.All.Count}");
    }
}
