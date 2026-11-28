using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace PluginChatOverlay;

public sealed partial class Plugin
{
    private static string[] LayoutPages =>  [PluginText.Get("Appearance"), PluginText.Get("Scrollbar"), PluginText.Get("TextAndFonts"), PluginText.Get("LinksAndTimestamps"), PluginText.Get("ChatSideButtons"), PluginText.Get("ToastNotifications")];
    private static readonly string LayoutResetIcon = FontAwesomeIcon.Undo.ToIconString();

    private bool DrawLayoutSettings()
    {
        var changed = false;
        if (minasisFrame) return changed | (workspace.Tab == 5 ? DrawLayoutResetSettings() : DrawLayoutPage(workspace.Tab));
        if (!ImGui.BeginTabBar("DetailedLayoutTabs")) return changed;
        try
        {
            var pages = LayoutPages;
            for (var i = 0; i < pages.Length; i++)
            {
                if (!ImGui.BeginTabItem(pages[i] + "###layout-settings-" + i)) continue;
                try { changed |= DrawLayoutPage(i); }
                finally { ImGui.EndTabItem(); }
            }
            if (BeginLayoutResetTab())
            {
                try { changed |= DrawLayoutResetSettings(); }
                finally { ImGui.EndTabItem(); }
            }
        }
        finally { ImGui.EndTabBar(); }
        return changed;
    }

    private static MinasisUI.UiChoice[] AppearanceModes =>  [new("standard", PluginText.Get("DefaultStandardStyle")), new("custom", PluginText.Get("Custom"))];
    private static MinasisUI.UiChoice[] BackgroundModes =>  [new("normal", PluginText.Get("NormalBaseBackgroundColor")), new("darken", PluginText.Get("MultiplyBlack"))];
    private bool DrawAppearanceModeSettings()
    {
        var mode = (int)settings.AppearanceMode;
        var changed = AppearanceDropdown("chat-appearance", PluginText.Get("ChatAppearance"), ref mode, AppearanceModes);
        if (changed)
        {
            settings.AppearanceMode = (ChatAppearanceMode)mode;
            InitializeCustomAppearance();
            fontChooser?.Dispose(); fontChooser = null;
            RebuildChatFont();
        }
        UiDescription(settings.IsCustomAppearance
            ? PluginText.Get("UsesYourCustomAppearanceWithEither")
            : PluginText.Get("UsesTheSelectedUISDefault"));
        UiDescription(PluginText.Get("SwitchingRetainsYourSettings"));
        return changed;
    }
    private void DrawCustomAppearanceNotice()
    {
        if (!settings.IsCustomAppearance)
            UiDescription(PluginText.Get("TheseControlsAreAvailableInCustom"));
    }
    private bool AppearanceDropdown(string id,string label,ref int selected,MinasisUI.UiChoice[] choices)
        => UiDropdown(id,label,ref selected,choices,280 * ImGuiHelpers.GlobalScale);

    private bool DrawLayoutPage(int page)
    {
        var body = ImGui.BeginChild("DetailedLayoutBody-" + page, Vector2.Zero, false);
        try
        {
            if (!body) return false;
            return page switch
            {
                0 => SettingsCard("appearance-mode", DrawAppearanceModeSettings) | DrawDetailedWindowAppearance(),
                1 => DrawCustomScrollbarSettings(),
                2 => DrawChatTextSettings(),
                3 => DrawChatLinkSettings() | (minasisFrame && DrawNativeButtonSettings()),
                4 => minasisFrame ? DrawPluginToastSettings() : DrawNativeButtonSettings(),
                5 => DrawPluginToastSettings(),
                _ => false,
            };
        }
        finally { ImGui.EndChild(); }
    }

    private bool DrawCustomScrollbarSettings()
    {
        DrawCustomAppearanceNotice();
        ImGui.BeginDisabled(!settings.IsCustomAppearance);
        try { return DrawScrollbarAppearance(); }
        finally { ImGui.EndDisabled(); }
    }

    private static bool BeginLayoutResetTab()
    {
        ImGui.PushFont(UiBuilder.IconFont);
        try
        {
            var iconSize = ImGui.CalcTextSize(LayoutResetIcon);
            ImGui.SetNextItemWidth(Math.Max(44 * ImGuiHelpers.GlobalScale,
                iconSize.X + ImGui.GetStyle().FramePadding.X * 2 + 12 * ImGuiHelpers.GlobalScale));
            // The hidden label preserves tab interaction while the icon is centered explicitly.
            var selected = ImGui.BeginTabItem("###LayoutReset", ImGuiTabItemFlags.Trailing | ImGuiTabItemFlags.NoTooltip);
            var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();
            ImGui.GetWindowDrawList().AddText(min + (max - min - iconSize) / 2,
                ImGui.GetColorU32(ImGuiCol.Text), LayoutResetIcon);
            return selected;
        }
        finally { ImGui.PopFont(); }
    }

    private bool DrawLayoutResetSettings()
    {
        var body = ImGui.BeginChild("DetailedLayoutResetBody", Vector2.Zero, false);
        try
        {
            if (!body) return false;
            var io = ImGui.GetIO();
            var changed = false;
            if (minasisFrame)
            {
                if (workspace.Flow.GuardedResetButton("layout-reset", PluginText.Get("ResetLayout"))) { ResetLayoutSettings(); changed = true; }
            }
            else
            {
                if (UiButton(PluginText.Label("ResetLayout")) && io.KeyCtrl && io.KeyShift) { ResetLayoutSettings(); changed = true; }
                UiTooltip(PluginText.Get("HoldShiftCtrlAndClick"));
            }
            return changed;
        }
        finally { ImGui.EndChild(); }
    }

    private void ResetLayoutSettings()
    {
        settings.ResetLayout();
        ResetWindowLayoutDefaults();
        fontChooser?.Dispose(); fontChooser = null;
        RebuildChatFont();
    }
}
