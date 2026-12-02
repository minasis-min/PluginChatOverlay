using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PluginChatOverlay;

public sealed partial class Plugin
{
    private bool DrawWindowDisplaySettings() => SettingsCard("DrawWindowDisplaySettings", DrawWindowDisplaySettingsBody);
    private bool DrawWindowDisplaySettingsBody()
    {
        var changed = false;
        UiSection(PluginText.Get("WindowDisplay"));
        var title = settings.ShowWindowTitle;
        if (UiCheckbox(PluginText.Label("ShowChatTitleBar"), ref title)) { settings.ShowWindowTitle = title; changed = true; }
        var tabs = settings.ShowTabs;
        if (UiCheckbox(PluginText.Label("ShowChatTabBar"), ref tabs)) { SetTabBarVisible(tabs); changed = true; }
        UiDescription(PluginText.Get("WithBothBarsOffOnlyThe"));
        return changed;
    }
    private bool DrawDetailedWindowAppearance() => SettingsCard("DrawDetailedWindowAppearance", DrawDetailedWindowAppearanceBody);
    private bool DrawDetailedWindowAppearanceBody()
    {
        var changed = EnsureWindowLayoutDefaults();
        UiSection(PluginText.Get("BackgroundEdgesPaddingAndBorder"));
        var alpha = settings.BackgroundAlpha * 100;
        if (UiSlider(PluginText.Label("BackgroundOpacity"), ref alpha, 0, 100)) { settings.BackgroundAlpha = alpha / 100; changed = true; }

        ImGui.BeginDisabled(!settings.IsCustomAppearance);
        try
        {
            var background = (int)settings.BackgroundMode;
            if (AppearanceDropdown("chat-background", PluginText.Get("BackgroundBlendMode"), ref background, BackgroundModes))
            { settings.BackgroundMode = (ChatBackgroundMode)background; changed = true; }
            UiDescription(PluginText.Get("NormalDrawsTheBaseBackgroundColor"));
            var blur = settings.BackgroundBlur;
            var strength = settings.BlurStrength;
            if (minasisFrame)
            {
                if (workspace.SettingsForm.EnabledSlider("background-blur", PluginText.Get("EdgeBlurWidthPx"),
                    ref blur, ref strength, .1f, 24, "%.1f px"))
                { settings.BackgroundBlur = blur; settings.BlurStrength = strength; changed = true; }
            }
            else
            {
                if (UiCheckbox(PluginText.Label("SoftenBackgroundEdges"), ref blur)) { settings.BackgroundBlur = blur; changed = true; }
                if (blur && UiSlider(PluginText.Label("EdgeBlurWidthPx"), ref strength, .1f, 24, "%.1f px"))
                { settings.BlurStrength = strength; changed = true; }
            }
            if (minasisFrame) workspace.SettingsForm.CardDivider();
            else ImGui.Separator();
            var customLayout = settings.CustomWindowLayout;
            if (UiCheckbox(PluginText.Label("CustomizePaddingAndBorder"), ref customLayout)) { settings.CustomWindowLayout = customLayout; changed = true; }
            ImGui.BeginDisabled(!customLayout);
            try
            {
                var x = settings.InnerPaddingX;
                if (AppearanceInteger(PluginText.Label("HorizontalPaddingPx"), ref x, 0, 40)) { settings.InnerPaddingX = x; changed = true; }
                var y = settings.InnerPaddingY;
                if (AppearanceInteger(PluginText.Label("VerticalPaddingPx"), ref y, 0, 40)) { settings.InnerPaddingY = y; changed = true; }
                var border = settings.BorderWidth;
                if (AppearanceInteger(PluginText.Label("BorderThicknessPx"), ref border, 0, 8)) { settings.BorderWidth = border; changed = true; }
                changed |= AppearanceColor(PluginText.Get("BorderColor"), settings.BorderColor, color => settings.BorderColor = color);
                var rounding = settings.WindowRounding;
                if (AppearanceInteger(PluginText.Label("CornerRadiusPx"), ref rounding, 0, 24)) { settings.WindowRounding = rounding; changed = true; }
                if (minasisFrame
                    ? workspace.Flow.Command("reset-window-layout", PluginText.Get("ResetPaddingAndBorder"), SoftCharcoalFlowUiKit.CommandRole.Quiet)
                    : UiButton(PluginText.Label("ResetPaddingAndBorder"))) { ResetWindowLayoutDefaults(); changed = true; }
            } finally { ImGui.EndDisabled(); }
            UiDescription(PluginText.Get("SetBorderThicknessToToHide"));
        }
        finally { ImGui.EndDisabled(); }
        return changed;
    }
    private bool DrawScrollbarAppearance() => SettingsCard("DrawScrollbarAppearance", DrawScrollbarAppearanceBody);
    private bool DrawScrollbarAppearanceBody()
    {
        var changed = false;
        UiSection(PluginText.Get("Scrollbar"));
        var show = settings.ScrollbarDisplay != 0;
        if (UiCheckbox(PluginText.Label("ShowScrollbar"), ref show)) { settings.ScrollbarDisplay = show ? 1 : 0; changed = true; }
        if (show)
        {
            var automatic = settings.ScrollbarDisplay == 1;
            if (UiCheckbox(PluginText.Label("ShowOnlyWhileScrollingOrHovering"), ref automatic)) { settings.ScrollbarDisplay = automatic ? 1 : 2; changed = true; }
            var left = settings.ScrollbarLeft;
            if (UiCheckbox(PluginText.Label("PlaceOnTheLeft"), ref left)) { settings.ScrollbarLeft = left; settings.ScrollbarPositionX = null; settings.ScrollbarOffsetX = 0; changed = true; }
            changed |= DrawScrollbarColorSettings();
            changed |= DrawScrollbarPlacementSettings();
        }
        UiDescription(PluginText.Get("AutoHideReservesSpaceSoText"));
        UiDescription(PluginText.Get("TheLeftEdgeIsAPositive"));

        return changed;
    }
    private bool DrawScrollbarColorSettings()
    {
        var changed = false;
        var rgba = ImGui.ColorConvertU32ToFloat4(settings.ResolveScrollbarColor(ImGui.GetColorU32(ImGuiCol.ScrollbarGrab)));
        var rgb = new Vector3(rgba.X, rgba.Y, rgba.Z);
        ImGui.SetNextItemWidth(240);
        var colorChanged = minasisFrame
            ? workspace.SettingsForm.Color("scrollbar-color", PluginText.Get("ScrollbarColor"), ref rgba)
            : ImGui.ColorEdit3(PluginText.Label("ScrollbarColor"), ref rgb, ImGuiColorEditFlags.Uint8);
        if (colorChanged)
        {
            if (minasisFrame) rgb = new(rgba.X, rgba.Y, rgba.Z);
            settings.ScrollbarColor = ImGui.ColorConvertFloat4ToU32(new(rgb, rgba.W));
            changed = true;
        }
        var scrollbarAlpha = rgba.W * 100;
        if (UiSlider(PluginText.Label("ScrollbarOpacity"), ref scrollbarAlpha, 0, 100))
        { settings.ScrollbarColor = ImGui.ColorConvertFloat4ToU32(new(rgb, scrollbarAlpha / 100)); changed = true; }
        var outline = settings.ScrollbarOutline;
        if (UiCheckbox(PluginText.Label("ShowScrollbarGlow"), ref outline)) { settings.ScrollbarOutline = outline; changed = true; }
        if (outline)
        {
            changed |= AppearanceColor(PluginText.Get("ScrollbarGlowColor"), settings.ScrollbarOutlineColor, color => settings.ScrollbarOutlineColor = color);
            var outlineWidth = settings.ScrollbarOutlineWidth;
            if (AppearanceInteger(PluginText.Label("ScrollbarGlowSpreadPx"), ref outlineWidth, 1, 4)) { settings.ScrollbarOutlineWidth = outlineWidth; changed = true; }
        }
        return changed;
    }

    private bool DrawScrollbarPlacementSettings()
    {
        var changed = false;
        var width = settings.ScrollbarWidth;
        if (AppearanceInteger(PluginText.Label("ScrollbarWidthPx"), ref width, 2, 24)) { settings.ScrollbarWidth = width; changed = true; }
        var referenceWidth = PrimaryWindowTab?.Width ?? settings.Width;
        var referencePadding = settings.CustomWindowLayout ? settings.InnerPaddingX : settings.IsCustomAppearance && settings.CustomChatStyle is { } customStyle
            ? customStyle.Metrics[0] * ChatStyleSnapshot.Scale(Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale) : ImGui.GetStyle().WindowPadding.X;
        var offsetX = settings.ScrollbarPositionX ?? (int)MathF.Round(Math.Clamp(settings.ScrollbarLeft ? referencePadding + settings.ScrollbarOffsetX
            : referenceWidth - referencePadding - settings.ScrollbarWidth + settings.ScrollbarOffsetX, 0, Math.Max(0, referenceWidth - settings.ScrollbarWidth)));
        if (AppearanceInteger(PluginText.Label("ScrollbarXOffsetFromLeftPx"), ref offsetX, 0, 20000)) { settings.ScrollbarPositionX = offsetX; changed = true; }
        var top = settings.ScrollbarTopAdjustment ?? -settings.ScrollbarOffsetY;
        if (AppearanceInteger(PluginText.Label("ScrollbarTopExtensionPx"), ref top, -200, 200)) { settings.ScrollbarTopAdjustment = top; changed = true; }
        var bottom = settings.ScrollbarBottomAdjustment ?? settings.ScrollbarOffsetY;
        if (AppearanceInteger(PluginText.Label("ScrollbarBottomExtensionPx"), ref bottom, -200, 200)) { settings.ScrollbarBottomAdjustment = bottom; changed = true; }
        if (UiButton(PluginText.Label("ResetScrollbarPositionAndExtensions"))) { ResetScrollbarPlacement(); changed = true; }

        return changed;
    }

    private void ResetScrollbarPlacement()
    {
        settings.ScrollbarPositionX = null;
        settings.ScrollbarOffsetX = settings.ScrollbarOffsetY = 0;
        settings.ScrollbarTopAdjustment = settings.ScrollbarBottomAdjustment = 0;
    }
    private bool EnsureWindowLayoutDefaults()
    {
        if (settings.WindowLayoutInitialized) return false;
        // Preserve users who already edited the earlier custom layout controls.
        if (!settings.CustomWindowLayout && settings.InnerPaddingX == 8 && settings.InnerPaddingY == 8
            && settings.BorderWidth == 1 && settings.BorderColor == 0x806E6E80 && settings.WindowRounding == 4)
            ResetWindowLayoutDefaults();
        settings.WindowLayoutInitialized = true;
        return true;
    }
    private void ResetWindowLayoutDefaults()
    {
        using var customBase = settings.IsCustomAppearance ? settings.CustomChatStyle?.Push(Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale) : null;
        var style = ImGui.GetStyle();
        settings.InnerPaddingX = (int)MathF.Round(style.WindowPadding.X);
        settings.InnerPaddingY = (int)MathF.Round(style.WindowPadding.Y);
        settings.BorderWidth = (int)MathF.Round(style.WindowBorderSize);
        settings.BorderColor = ImGui.ColorConvertFloat4ToU32(style.Colors[(int)ImGuiCol.Border]);
        settings.WindowRounding = (int)MathF.Round(style.WindowRounding);
        settings.WindowLayoutInitialized = true;
    }
    private bool DrawGlobalWindowSettings()
    {
        var changed = DrawWindowMovementSettings() | SettingsCard("snap", DrawSnapSettings);
        return changed;
    }
    private bool DrawWindowMovementSettings() => SettingsCard("DrawWindowMovementSettings", DrawWindowMovementSettingsBody);
    private bool DrawWindowMovementSettingsBody()
    {
        UiSection(PluginText.Get("WindowControls"));
        var changed = false;
        var move = settings.AllowMove;
        if (UiCheckbox(PluginText.Label("AllowChatWindowMovement"), ref move)) { settings.AllowMove = move; changed = true; }
        var altMove = settings.AltDragMove;
        ImGui.BeginDisabled(!settings.AllowMove);
        try
        {
            if (UiCheckbox(PluginText.Label("AltDragToMove"), ref altMove)) { settings.AltDragMove = altMove; changed = true; }
        }
        finally { ImGui.EndDisabled(); }
        var resize = settings.AllowResize;
        if (UiCheckbox(PluginText.Label("AllowChatWindowResizing"), ref resize)) { settings.AllowResize = resize; changed = true; }
        UiDescription(PluginText.Get("AppliesToMainAndDetachedWindows"));
        var primary = PrimaryWindowTab;
        var pinned = primary?.Pinned ?? settings.Pinned;
        if (UiCheckbox(PluginText.Label("LockTheFirstWindow"), ref pinned))
        { if (primary == null) settings.Pinned = pinned; else primary.Pinned = pinned; changed = true; }
        var pass = primary?.ClickThrough ?? settings.ClickThrough;
        if (UiCheckbox(PluginText.Label("EnableClickThroughForTheFirst"), ref pass))
        { if (primary == null) settings.ClickThrough = pass; else primary.ClickThrough = pass; changed = true; }
        if (UiButton(PluginText.Label("ExpandUnlockAndDisableClickThrough")))
        {
            if (primary == null) { settings.Pinned = false; settings.ClickThrough = false; }
            else { primary.Pinned = false; primary.ClickThrough = false; primary.Visible = true; }
            settings.Visible = true;
            if (windowModels.TryGetValue(primary?.Id ?? "main", out var host)) { host.Collapsed = false; host.CollapsedCondition = ImGuiCond.Always; host.RequestFocus = true; }
            changed = true;
        }
        UiDescription(PluginText.Get("DragTheTitleBarOrA"));
        if (UiButton(PluginText.Label("ResetAllWindowPositionsAndSizes"))) { ResetWindowGeometry(); changed = true; }
        return changed;
    }
    private bool DrawSnapSettings()
    {
        var changed = false;
        UiSection(PluginText.Get("Snapping"));
        var snap = settings.SnapWindows;
        if (UiCheckbox(PluginText.Label("SnapToScreenEdgesAndOther"), ref snap)) { settings.SnapWindows = snap; changed = true; }
        var distance = settings.SnapDistance;
        if (UiSlider(PluginText.Label("SnapDistancePx"), ref distance, 4, 40, "%.0f px")) { settings.SnapDistance = distance; changed = true; }
        return changed;
    }
    private bool DrawTextDecorationSettings() => SettingsCard("DrawTextDecorationSettings", DrawTextDecorationSettingsBody);
    private bool DrawTextDecorationSettingsBody()
    {
        UiSection(PluginText.Get("CharacterSpacingAndOutline"));
        var changed = false;
        var spacing = settings.LetterSpacing;
        if (AppearanceInteger(PluginText.Label("CharacterSpacingPx"), ref spacing, -2, 12))
        { settings.LetterSpacing = spacing; RebuildChatFont(); changed = true; }
        UiDescription(PluginText.Get("AppliesToThePCOFontNegative"));
        var edge = settings.TextOutline;
        if (UiCheckbox(PluginText.Label("OutlineText"), ref edge)) { settings.TextOutline = edge; changed = true; }
        if (edge)
        {
            var strength = settings.OutlineStrength;
            if (UiSlider(PluginText.Label("OutlineStrength"), ref strength, .1f, 3, "%.1f")) { settings.OutlineStrength = strength; changed = true; }
            changed |= AppearanceColor(PluginText.Get("OutlineColor"), settings.OutlineColor, color => settings.OutlineColor = color);
        }
        return changed;
    }
    private bool AppearanceInteger(string label, ref int value, int minimum, int maximum)
    {
        ImGui.SetNextItemWidth(200);
        var changed = UiInputInt(label, ref value, 1, 4, minimum, maximum);
        if (changed) value = Math.Clamp(value, minimum, maximum);
        return changed;
    }
    private bool AppearanceColor(string label, uint value, Action<uint> save)
    {
        ImGui.SetNextItemWidth(240);
        var rgba = ImGui.ColorConvertU32ToFloat4(value);
        var changed = minasisFrame
            ? workspace.SettingsForm.Color(SettingId(label), VisibleLabel(label), ref rgba)
            : ImGui.ColorEdit4(label, ref rgba);
        if (!changed) return false;
        save(ImGui.ColorConvertFloat4ToU32(rgba));
        return true;
    }
}
