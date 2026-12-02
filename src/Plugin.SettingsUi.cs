using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PluginChatOverlay;

public sealed partial class Plugin
{
    private string selectedSettingsTab = "";
    private bool selectChatTabSettings, focusConfig, scrollChatTabSettings;
    private void OpenTabSettings(string tabId)
    {
        selectedSettingsTab = tabId;
        configOpen = true; selectChatTabSettings = true; focusConfig = true; scrollChatTabSettings = true;
    }
    private string sizeEditingTab = "";
    private int editedWindowWidth, editedWindowHeight;
    private bool windowSizeEdited;
    private int editedFontSize;
    private bool fontSizeEdited;
    private static readonly string CompatibilityVersions = "Dalamud " + typeof(Dalamud.Plugin.Services.IChatGui).Assembly.GetName().Version
        + " / FFXIVClientStructs " + typeof(FFXIVClientStructs.FFXIV.Component.GUI.AtkUnitBase).Assembly.GetName().Version;
    private void ResetWindowGeometry()
    {
        settings.ResetGeometry(); resetGeometry = true;
        foreach (var state in views.Values)
        { state.ResetGeometry = true; state.HeaderDragging = false; state.PendingAltFrame = -1; state.RequestedSize = null; }
    }
    private bool DrawBasicSettings()
    {
        var changed = false;

        changed |= SettingsCard("chat-display", DrawChatDisplaySettings);
        changed |= SettingsCard("toast-toggle", DrawPluginToastToggle);
        changed |= DrawWindowDisplaySettings();
        changed |= SettingsCard("interface-settings", DrawInterfaceSettings);
        return changed;
    }
    private bool DrawChatDisplaySettings()
    {
        UiSection(PluginText.Get("ChatDisplay"));
        var changed = false;
        var enabled = settings.Enabled;
        if (UiCheckbox(PluginText.Label("SeparatePluginMessages"), ref enabled)) { settings.Enabled = enabled; changed = true; }
        var copyGame = settings.CopyGameLogs;
        if (UiCheckbox(PluginText.Label("CopyGameLogs"), ref copyGame, PluginText.Get("ShowsCopiesInPCOWhileKeeping"))) { settings.CopyGameLogs = copyGame; changed = true; }
        if (!minasisFrame) UiDescription(PluginText.Get("ShowsCopiesInPCOWhileKeeping"));
        var visible = settings.Visible;
        if (UiCheckbox(PluginText.Label("ShowChatWindow"), ref visible)) { settings.Visible = visible; changed = true; }
        var cutscene = settings.HideDuringCutscene;
        if (UiCheckbox(PluginText.Label("HideDuringCutscenes"), ref cutscene)) { settings.HideDuringCutscene = cutscene; changed = true; }
        var logout = settings.HideLoggedOut;
        if (UiCheckbox(PluginText.Label("HideWhileLoggedOut"), ref logout)) { settings.HideLoggedOut = logout; changed = true; }
        var expandedChat = settings.HideWhenNativeChatExpanded;
        if (UiCheckbox(PluginText.Label("HideWhileNativeChatIsExpanded"), ref expandedChat)) { settings.HideWhenNativeChatExpanded = expandedChat; changed = true; }
        if (nativeChatVisibility.Compatible == false)
            UiDescription(PluginText.Get("AutomaticHidingWhileNativeChatIs"));
        UiDescription(PluginText.Get("FollowsDalamudSSettingsWhenThe"));
        return changed;
    }
    private void DrawDiagnostics()
    {
        SettingsCard("compatibility", DrawCompatibilityDiagnostics);
        SettingsCard("runtime", DrawRuntimeDiagnostics);
    }
    private bool DrawCompatibilityDiagnostics()
    {
        UiSection(PluginText.Get("APICompatibilityDebug"));
        ImGui.TextWrapped(PluginText.Get("Toasts") + (toastCapture?.Diagnostic ?? "未初期化"));
        ImGui.TextUnformatted(CompatibilityVersions);
        ImGui.TextWrapped(PluginText.Get("PluginMessages") + capture.CompatibilityDiagnostic);
        ImGui.TextWrapped(PluginText.Get("GameLogCopying") + GameLogCapture.Diagnostic(settings.CopyGameLogs || gameCopySelection.ShowMapMessages,
            gameLogCatalog.Available || gameCopySelection.ShowMapMessages, gameLogCatalog.Diagnostic, capture.Compatible, capture.CompatibilityDiagnostic,
            uiFault, gameCapture.Subscribed, gameCopySelection.HasSelection));
        ImGui.TextWrapped(PluginText.Get("NativeItemTooltips") + NativeTooltipCompatibility.Diagnostic);
        if (links.TooltipStatus.Length > 0) ImGui.TextWrapped(links.TooltipStatus);
        ImGui.TextWrapped(PluginText.Get("HideWhenChatIsExpanded") + nativeChatVisibility.Diagnostic);
        ImGui.TextWrapped(PluginText.Get("TextSelection") + fragmentLayout.CompatibilityDiagnostic);
        return false;
    }
    private bool DrawRuntimeDiagnostics()
    {
        UiSection(PluginText.Get("Status"));
        ImGui.TextWrapped(capture.Status);
        ImGui.TextWrapped(PluginText.Get("MessagesAlreadyHiddenByAnotherPlugin"));
        if (uiFault)
        {
            ImGui.TextWrapped(PluginText.Get("CapturePausedAfterARenderingError"));
            if (UiButton(PluginText.Label("CopyRemainingHistory"))) ImGui.SetClipboardText(string.Join(Environment.NewLine, history.Snapshot().Select(Plain)));
        }
        ImGui.TextWrapped(PluginText.Get("PluginMessageSeparationAndGameLog"));
        ImGui.TextUnformatted(PluginText.Format("GameLogsCopiedFailed", gameCapture.Copied, gameCapture.Failures));
        ImGui.TextUnformatted(PluginText.Format("TravelMessagesSeparated", capture.AppendedRoutes));
        ImGui.TextUnformatted(PluginText.Format("QueueMatchesCapturedSkippedFailed", capture.QueueMatches, capture.Captured, capture.Passed, capture.Failures));
        ImGui.TextUnformatted(PluginText.Format("HistoryEvictedTestLinkClicks", history.Snapshot().Length, history.Evictions, testLinkClicks));
        ImGui.TextUnformatted(PluginText.Format("SeparatedAddedMessagesFromLootLogs", capture.AppendedLoot));
        ImGui.TextWrapped(PluginText.Get("ClickDalamudLinksOrMapCoordinates"));
        return false;
    }
    private bool DrawChatTextSettings()
    {
        var changed = SettingsCard("font", DrawChatTextSettingsBody);
        ImGui.BeginDisabled(!settings.IsCustomAppearance);
        try { changed |= DrawTextDecorationSettings(); }
        finally { ImGui.EndDisabled(); }
        return changed;
    }
    private bool DrawChatTextSettingsBody()
    {
        UiSection(PluginText.Get("FontAndMessageSpacing"));
        var changed = false;
        if (!fontSizeEdited) editedFontSize = (int)MathF.Round(settings.FontSize);
        ImGui.SetNextItemWidth(180);
        if (UiInputInt(PluginText.Label("TextSizePx"), ref editedFontSize, 1, 5)) fontSizeEdited = true;
        if (UiPrimaryAction(PluginText.Label("ApplyTextSize"), Dalamud.Interface.FontAwesomeIcon.Check))
        {
            settings.FontSize = Math.Clamp(editedFontSize, 10, 36);
            RebuildChatFont(); changed = true;
        }
        UiDescription(PluginText.Get("PxAppliesToMessageTextAnd"));
        var lineSpacing = settings.LineSpacing;
        ImGui.SetNextItemWidth(180);
        if (UiInputInt(PluginText.Label("LineSpacingAdjustmentPx"), ref lineSpacing, 1, 4))
        { settings.LineSpacing = lineSpacing; settings.NormalizeLineSpacing(); changed = true; }
        if (!minasisFrame) ImGui.SameLine();
        if (UiButton(PluginText.Label("ResetLineSpacing"))) { settings.LineSpacing = 0; changed = true; }
        UiDescription(PluginText.Format("ToPxNegativeValuesTightenSpacing", settings.MinimumLineSpacing));
        ImGui.BeginDisabled(!settings.IsCustomAppearance);
        try
        {
            var scale = ChatStyleSnapshot.Scale(Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale);
            var gap = (settings.CustomMessageGap ?? 0) * scale;
            ImGui.SetNextItemWidth(180);
            var gapChanged = minasisFrame
                ? workspace.SettingsForm.Decimal("message-gap", PluginText.Get("MessageSpacingPx"), ref gap, step: 1, min: 0, max: 80 * scale, format: "%.1f")
                : ImGui.InputFloat(PluginText.Get("MessageSpacingPx"), ref gap, 1, 4, "%.1f");
            if (gapChanged && float.IsFinite(gap)) { settings.CustomMessageGap = Math.Clamp(gap / scale, 0, 80); changed = true; }
            if (!minasisFrame) ImGui.SameLine();
            if (UiButton(PluginText.Label("ResetMessageSpacing")))
            { settings.CustomMessageGap = settings.CustomChatStyle?.MessageGap ?? ImGui.GetStyle().ItemSpacing.Y / scale; changed = true; }
        }
        finally { ImGui.EndDisabled(); }
        UiDescription(PluginText.Get("SpaceBetweenMessagesInCustomMode"));
        changed |= DrawFontSettings();
        DrawCustomAppearanceNotice();

        return changed;
    }
    private static readonly MinasisUI.UiChoice[] TimestampFormats = [new("padded", "[01:23]"), new("short", "[1:23]")];
    private bool DrawChatLinkSettings() => SettingsCard("DrawChatLinkSettings", DrawChatLinkSettingsBody);
    private bool DrawChatLinkSettingsBody()
    {
        var changed = false;
        UiSection(PluginText.Get("LinksAndTimestamps"));
        var tooltips = settings.LinkTooltips;
        if (UiCheckbox(PluginText.Label("ShowItemDetailsOnHover"), ref tooltips)) { settings.LinkTooltips = tooltips; changed = true; }
        UiDescription(PluginText.Get("DisplaysTheGameSItemDetails"));
        if (links.TooltipStatus.Length > 0) ImGui.TextWrapped(links.TooltipStatus);
        changed |= DrawTimestampSettings();
        UiDescription(PluginText.Get("MessageTextUsesColorsFromThe"));
        if (palette.MissingKinds.Count > 0) ImGui.TextWrapped(PluginText.Get("DefaultColorUnavailableFor") + string.Join(", ", palette.MissingKinds));
        return changed;
    }
    private bool DrawTimestampSettings()
    {
        var changed = false;
        var time = settings.ShowTime;
        if (UiCheckbox(PluginText.Label("ShowTimestamps"), ref time)) { settings.ShowTime = time; changed = true; }
        var format = settings.PadTimestampHour ? 0 : 1;
        DrawCustomAppearanceNotice();
        ImGui.BeginDisabled(!settings.IsCustomAppearance);
        try
        {
            ImGui.SetNextItemWidth(160);
            var formatChanged=UiDropdown("timestamp-format",PluginText.Get("TimestampFormat"),ref format,TimestampFormats,160 * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale);
            if (formatChanged) { settings.PadTimestampHour = format == 0; changed = true; }
        }
        finally { ImGui.EndDisabled(); }
        var rgba = ImGui.ColorConvertU32ToFloat4(settings.TimestampColor); var rgb = new Vector3(rgba.X, rgba.Y, rgba.Z);
        ImGui.SetNextItemWidth(240);
        var colorChanged = minasisFrame
            ? workspace.SettingsForm.Color("timestamp-color", PluginText.Get("TimestampColor"), ref rgba)
            : ImGui.ColorEdit3(PluginText.Label("TimestampColor"), ref rgb);
        if (colorChanged)
        {
            if (minasisFrame) rgb = new(rgba.X, rgba.Y, rgba.Z);
            settings.TimestampColor = ImGui.ColorConvertFloat4ToU32(new(rgb, 1)); changed = true;
        }
        if (!minasisFrame) ImGui.SameLine();
        if (UiButton(PluginText.Label("ResetToWhite"))) { settings.TimestampColor = 0xFFFFFFFF; changed = true; }
        return changed;
    }

    private bool DrawInteraction()
    {
        return DrawGlobalWindowSettings() | SettingsCard("copy", DrawCopySettings);
    }
    private bool DrawCopySettings()
    {
        var changed = false;
        UiSection(PluginText.Get("SelectionAndCopying"));
        var ctrlCopy = settings.CopyWithCtrlC;
        if (UiCheckbox(PluginText.Label("UseCtrlCToCopySelected"), ref ctrlCopy))
        {
            settings.CopyWithCtrlC = ctrlCopy;
            if (!ctrlCopy) copyInput.Reset();
            changed = true;
        }
        var autoCopy = settings.CopyOnDragRelease;
        if (UiCheckbox(PluginText.Label("CopyAutomaticallyAfterDragging"), ref autoCopy)) { settings.CopyOnDragRelease = autoCopy; changed = true; }
        UiDescription(PluginText.Get("CtrlCClearsTheSelectionAnd"));
        if (fragmentLayout.Status.Length > 0) ImGui.TextWrapped(fragmentLayout.Status + PluginText.Get("SingleMessageCopyIsAvailableFrom"));
        return changed;
    }
    private bool DrawHistorySettings() => SettingsCard("DrawHistorySettings", DrawHistorySettingsBody);
    private bool DrawHistorySettingsBody()
    {
        UiSection(PluginText.Get("HistoryStorageAndCopying"));
        var changed = false; var limit = settings.HistoryLimit;
        if (UiInputInt(PluginText.Label("PluginMessageHistoryLimit"), ref limit)) { settings.HistoryLimit = Math.Clamp(limit, 10, History.MaxRecords); history.ApplyLimit(settings.HistoryLimit); PruneHistoryCaches(); changed = true; }
        var gameLimit = settings.GameHistoryLimit;
        if (UiInputInt(PluginText.Label("GameLogHistoryLimit"), ref gameLimit))
        { settings.GameHistoryLimit = Math.Clamp(gameLimit, 10, History.MaxRecords); history.ApplyGameLimit(settings.GameHistoryLimit); PruneHistoryCaches(); changed = true; }
        if (UiButton(PluginText.Label("CopyAllHistory"))) ImGui.SetClipboardText(string.Join(Environment.NewLine, history.Snapshot().Select(Plain)));
        if (UiGuardedButton(PluginText.Label("ClearHistory"))) ClearHistory();
        return changed;
    }

}
