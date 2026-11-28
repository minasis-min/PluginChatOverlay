using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace PluginChatOverlay;

public sealed partial class Plugin
{
    private int gameFilterSubject, gameFilterCategory;
    private bool? gameFilterLabelsEnglish;
    private IReadOnlyDictionary<uint, string> localizedGameFilterLabels = new Dictionary<uint, string>();

    private void RefreshGameFilterLabels()
    {
        if (gameFilterLabelsEnglish == PluginText.IsEnglish) return;
        gameFilterLabelsEnglish = PluginText.IsEnglish;
        localizedGameFilterLabels = gameLogCatalog.LoadLabels(PluginText.IsEnglish);
    }
    private static MinasisUI.UiChoice[] GameSubjectChoices =>  GameLogCatalog.Subjects.Select((s, i) => new MinasisUI.UiChoice(i.ToString(), s)).ToArray();
    private static MinasisUI.UiChoice[] GameCategoryChoices =>  [new("chat", PluginText.Get("Chat")), new("battle", PluginText.Get("Battle")), new("announce", PluginText.Get("Announcements"))];
    private bool DrawGameLogFilters(ChatTab tab)
    {
        UiSection(PluginText.Get("GameLogs"));
        var filter = tab.GameLogs;
        var enabled = filter.Enabled;
        var changed = false;
        if (UiCheckbox(PluginText.Label("ShowGameLogsOnThisTab"), ref enabled)) { filter.Enabled = enabled; changed = true; }
        var showMapMessages = filter.ShowMapMessages;
        if (UiCheckbox(PluginText.Label("ShowMessagesWithMapLinks"), ref showMapMessages)) { filter.ShowMapMessages = showMapMessages; changed = true; }
        UiDescription(PluginText.Get("MessagesWithMapLinksCanBe"));
        if (!settings.CopyGameLogs) UiDescription(PluginText.Get("EnableCopyGameLogsUnderGeneral"));
        UiDescription(PluginText.Get("SelectedLogsAreCopiedTheGame"));
        if (!gameLogCatalog.Available) { UiDescription(gameLogCatalog.Diagnostic); return changed; }
        ImGui.BeginDisabled(!filter.Enabled);
        try
        {
            changed |= DrawGameLogBulkActions(filter);

            UiDropdown("game-category",PluginText.Get("Category"),ref gameFilterCategory,GameCategoryChoices,280 * ImGuiHelpers.GlobalScale);
            if (gameFilterCategory == 1)
            {
                UiDropdown("battle-subject",PluginText.Get("Source"),ref gameFilterSubject,GameSubjectChoices,280 * ImGuiHelpers.GlobalScale);
            }
            changed |= DrawGameLogCategory(filter, gameFilterCategory == 0 ? 1 : gameFilterCategory == 2 ? 2 : gameFilterSubject + 4);
        }
        finally { ImGui.EndDisabled(); }
        return changed;
    }
    private bool DrawGameLogBulkActions(GameLogFilter filter)
    {
        var changed = false;
        if (UiButton(PluginText.Label("SelectAll")))
        { filter.Rows.UnionWith(gameLogCatalog.Entries.Select(e => e.Id)); changed = true; }
        ImGui.SameLine();
        if (UiButton(PluginText.Label("ClearAll"))) { filter.Rows.Clear(); changed = true; }
        return changed;
    }
    private bool DrawGameLogCategory(GameLogFilter filter, int category)
    {
        RefreshGameFilterLabels();
        var entries = gameLogCatalog.Category(category);
        var changed = false;
        if (UiButton(PluginText.Label("SelectThisList"))) { filter.Rows.UnionWith(entries.Select(e => e.Id)); changed = true; }
        ImGui.SameLine();
        if (UiButton(PluginText.Label("ClearThisList"))) { filter.Rows.ExceptWith(entries.Select(e => e.Id)); changed = true; }
        var visible = ImGui.BeginChild("NativeFilterEntries", new(0, 290 * ImGuiHelpers.GlobalScale), false);
        try
        {
            if (visible) foreach (var entry in entries)
            {
                var selected = filter.Rows.Contains(entry.Id);
                var label = localizedGameFilterLabels.GetValueOrDefault(entry.Id, entry.Name);
                if (!UiListCheckbox(label + "###game-filter-" + entry.Id, ref selected)) continue;
                if (selected) filter.Rows.Add(entry.Id); else filter.Rows.Remove(entry.Id);
                changed = true;
            }
        }
        finally { ImGui.EndChild(); }
        return changed;
    }
}
