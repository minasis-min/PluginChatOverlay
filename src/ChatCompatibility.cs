using System.Reflection;

namespace PluginChatOverlay;

internal static class ChatCompatibility
{
    // Contract of the audited dequeue loop and event handler, after encoding normalization.
    internal const string QueueFingerprint = "6A454AE53140B8C8AD06A119165B5F6F662BCDF13B24267AC241E2A90D44310E";
    internal const string DetourFingerprint = "0585A2D0D48B42B8FAAC1886EF7AF328946A2F6FD356976004B1DCDEBDFC1153";
    internal static bool Matches(MethodBase detour, MethodBase update) =>
        MatchesFingerprints(MethodCompatibility.ChatContract(detour), MethodCompatibility.ChatContract(update));
    internal static bool MatchesFingerprints(string detour, string queue) =>
        detour == DetourFingerprint && queue == QueueFingerprint;
    internal static string Diagnose(string detour, string queue)
    {
        var changed = new List<string>();
        if (detour != DetourFingerprint) changed.Add("HandlePrintMessageDetour（通知処理）");
        if (queue != QueueFingerprint) changed.Add("UpdateQueue（プラグイン通知の出力経路）");
        return changed.Count == 0 ? "互換性あり" : "非互換: " + string.Join("、", changed) + " が変更されています。通常チャットへ通します。";
    }
}
