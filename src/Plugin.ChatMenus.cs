using Dalamud.Bindings.ImGui;

namespace PluginChatOverlay;

public sealed partial class Plugin
{
    private void TabBarMenu(string windowId)
    {
        if (ImGui.MenuItem(settings.ShowTabs ? PluginText.Get("HideTabBar") : PluginText.Get("ShowTabBar"))) { SetTabBarVisible(!settings.ShowTabs); Save(); }
        if (!ImGui.BeginMenu(PluginText.Label("SwitchTab"))) return;
        try
        {
            foreach (var tab in settings.WindowTabs(windowId))
                if (ImGui.MenuItem(tab.Name + "###switch-" + tab.Id, "", View(windowId).ActiveTabId == tab.Id))
                { View(windowId).ActiveTabId = tab.Id; View(windowId).RequestedTabId = tab.Id; }
        }
        finally { ImGui.EndMenu(); }
    }

    private void WindowMenu(ChatTab? tab)
    {
        using var menuStyle = popupStyle.PushFor("WindowMenu");
        if (!ImGui.BeginPopupContextWindow("WindowMenu", ImGuiPopupFlags.MouseButtonRight | ImGuiPopupFlags.NoOpenOverItems)) return;
        try
        {
            if (ImGui.MenuItem(PluginText.Label("OpenSettings"))) configOpen = true;
            TabBarMenu(tab?.Id ?? "main");
            if (tab != null && ImGui.MenuItem(PluginText.Label("MoveTabToAnotherWindow")))
            { settings.Attach(tab, settings.Tabs.FirstOrDefault(t => t.Detached && t.Id != tab.Id)?.Id ?? "main"); tab.Visible = true; Save(); }
        }
        finally { ImGui.EndPopup(); }
    }

    private void DrawHistoryMenu(string windowId)
    {
        using var menuStyle = popupStyle.PushFor("HistoryMenu");
        if (!ImGui.BeginPopupContextWindow("HistoryMenu", ImGuiPopupFlags.MouseButtonRight | ImGuiPopupFlags.NoOpenOverItems)) return;
        try
        {
            TabBarMenu(windowId);
            if (ImGui.MenuItem(PluginText.Label("OpenSettings"))) configOpen = true;
        }
        finally { ImGui.EndPopup(); }
    }

    private void DrawLogContextMenu(ViewState state, DisplayDocument doc, DisplayDocument[] docs, string windowId)
    {
        using var menuStyle = popupStyle.PushFor("Copy");
        if (!ImGui.BeginPopupContextItem("Copy")) return;
        try
        {
            if (ImGui.MenuItem(PluginText.Label("CopyThisMessage"))) ImGui.SetClipboardText(doc.Text);
            if (state.Selection.Dragged && ImGui.MenuItem(PluginText.Label("CopySelectedText"))) CopySelection(state, docs);
            if (ImGui.MenuItem(PluginText.Label("JumpToBottom"))) { state.Follow = true; state.Jump = true; }
            if (ImGui.MenuItem(PluginText.Label("OpenSettings"))) configOpen = true;
            TabBarMenu(windowId);
        }
        finally { ImGui.EndPopup(); }
    }
}
