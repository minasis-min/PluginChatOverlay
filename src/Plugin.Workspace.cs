using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using MinasisUI.Workspace;
namespace PluginChatOverlay;
public sealed partial class Plugin
{
    private static WorkspaceDefinition CreateWorkspaceDefinition() => new("PluginChatOverlay.Config.Workspace", PluginText.Get("PluginChatOverlaySettings2"), "Plugin Chat Overlay", "1.0.14.1",
    [
        new("basic", PluginText.Get("General"), FontAwesomeIcon.Cog, []),
        new("tabs", PluginText.Get("Tabs"), FontAwesomeIcon.Comments, [new("manage", PluginText.Get("Manage")), new("plugins", PluginText.Get("PluginMessages2")), new("game", PluginText.Get("GameLogs")), new("window", PluginText.Get("Windows"))]),
        new("layout", PluginText.Get("Layout"), FontAwesomeIcon.PaintBrush, [new("background", PluginText.Get("Appearance")), new("scroll", PluginText.Get("Scrollbar")), new("text", PluginText.Get("Text")), new("links", PluginText.Get("LinksAndButtons")), new("toasts", PluginText.Get("ToastNotifications")), new("reset", PluginText.Get("Reset")) { Icon = FontAwesomeIcon.Undo }]),
        new("interaction", PluginText.Get("Controls"), FontAwesomeIcon.MousePointer, []),
        new("history", PluginText.Get("History"), FontAwesomeIcon.History, []),
        new("diagnostics", PluginText.Get("Diagnostics"), FontAwesomeIcon.InfoCircle, []),
    ]);
    private static WorkspaceUi CreateWorkspace(WorkspacePreferences? preferences = null) =>
        new(CreateWorkspaceDefinition(), preferences: preferences) { UseEnglish = PluginText.IsEnglish };

    private void InitializeWorkspace()
    {
        workspaceControlTheme=ui.Theme;
        workspaceWindow = new(workspace, DrawWorkspaceContent);
        workspaceWindow.ForceMainWindow = false;
        settingsWindows.AddWindow(workspaceWindow);
        workspaceFonts = new(pi);

        workspace.Persistence.SaveRequested += request =>
        {
            settings.WorkspacePreferences = request.Preferences; Save();
            if (saveNotice.Length == 0) workspace.Persistence.AcknowledgeSaved(request.Revision);
        };
    }
    private void DrawWorkspaceConfig()
    {
        if (workspaceWindow == null) return;
        var previousTheme=ui.Theme;
        ui.Theme=workspaceControlTheme ?? previousTheme;
        try
        {
            if (workspaceWindow.IsOpen != configOpen) { workspace.IsOpen = configOpen; workspaceWindow.IsOpen = configOpen; }

            if (focusConfig) { workspaceWindow.RequestFocus = true; focusConfig = false; }
            if (resetConfigSize) { workspace.State.ExpandedSize = new(settings.ConfigWidth, settings.ConfigHeight); workspaceWindow.Size = workspace.State.ExpandedSize; resetConfigSize = false; }
            settingsChanged = false; settingsWindows.Draw(); configOpen = workspaceWindow.IsOpen;
        }
        finally { ui.Theme=previousTheme; }
    }

    private bool UpdateWorkspaceConfigSize()
    {
        if (workspace.IsCollapsed || ImGui.IsMouseDown(ImGuiMouseButton.Left)) return false;
        // Called inside a content pane: persist the root workspace, never that child.
        var size = workspace.ExpandedSize;
        if (Math.Abs(size.X - settings.ConfigWidth) < 1 && Math.Abs(size.Y - settings.ConfigHeight) < 1) return false;
        settings.ConfigWidth = size.X; settings.ConfigHeight = size.Y; return true;
    }
    private void DrawWorkspaceContent()
    {
        if (selectChatTabSettings) { workspace.Select("tabs"); selectChatTabSettings = false; }
        settingsChanged |= UpdateWorkspaceConfigSize();
        var before = RenderSettingsState.Capture(settings);
        settingsPage = workspace.Page;
        workspace.PageScrollPane("settings-page", () =>
        {
            DrawSettingsPage();
        });
        if (settingsChanged) { UpdateRenderSettings(before); ApplyUiVisibility(); Save(); }
    }
}
