using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ImGuiFontChooserDialog;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Bindings.ImGui;

namespace PluginChatOverlay;

public sealed partial class Plugin
{
    private IFontAtlas? fontAtlas;
    private IFontHandle? chatFont;
    private SingleFontChooserDialog? fontChooser;
    private string fontNotice = "";
    private string fontName = PluginText.Get("DalamudDefault");
    private bool fontWasAvailable;
    private void ApplyUiVisibility()
    {
        pi.UiBuilder.DisableCutsceneUiHide = !settings.HideDuringCutscene;
        // User UI hide and gpose continue to follow Dalamud's normal behavior.
    }
    private void RebuildChatFont()
    {
        settings.NormalizeLineSpacing();
        chatFont?.Dispose(); chatFont = null; fontWasAvailable = false; fontNotice = ""; fontName = PluginText.Get("DalamudDefault");
        fontSizeEdited = false;
        InvalidateRowLayouts();
        try
        {
            var id = FontChoice.Restore(settings.FontIdType, settings.FontIdJson) ?? DalamudDefaultFontAndFamilyId.Instance;
            if (settings.FontIdType.Length > 0) fontName = id.Family.GetLocalizedName("ja-jp") + " / " + id.GetLocalizedName("ja-jp");
            fontAtlas ??= pi.UiBuilder.CreateFontAtlas(FontAtlasAutoRebuildMode.Async, false, "Plugin Chat Overlay fonts");
            chatFont = new SingleFontSpec { FontId = id, SizePx = settings.FontSize, LetterSpacing = settings.EffectiveLetterSpacing }.CreateFontHandle(fontAtlas);
        }
        catch (Exception ex) { fontNotice = PluginText.Get("CouldNotRestoreTheFontUsing"); log.Warning(ex, "Chat font unavailable"); }
    }
    private void UpdateFontChooser()
    {
        if (fontChooser != null)
        {
            fontChooser.Draw();
            if (fontChooser.ResultTask.IsCompleted)
            {
                try
                {
                    if (fontChooser.ResultTask.IsCompletedSuccessfully && fontChooser.ResultTask.Result is { } selected)
                    {
                        FontChoice.Store(settings, selected.FontId);
                        settings.FontSize = Math.Clamp(MathF.Round(selected.SizePx), 10, 36);
                        RebuildChatFont(); Save();
                    }
                }
                catch (Exception ex) { fontNotice = PluginText.Get("CouldNotChangeTheFont"); log.Warning(ex, "Font selection failed"); }
                finally { fontChooser.Dispose(); fontChooser = null; }
            }
        }
        if (chatFont != null && chatFont.Available != fontWasAvailable)
        {
            fontWasAvailable = chatFont.Available;
            InvalidateRowLayouts();
        }
        if (chatFont?.LoadException != null) fontNotice = PluginText.Get("CouldNotLoadTheFontUsing");
    }
    private bool DrawFontSettings()
    {
        ImGui.TextWrapped(PluginText.Get("Font") + fontName);
        if (UiButton(PluginText.Label("ChooseFont")))
        {
            fontChooser?.Dispose();
            fontChooser = new((Dalamud.Interface.UiBuilder)pi.UiBuilder, false, "Plugin Chat Overlay font chooser")
            { Title = PluginText.Get("ChatFont"), PreviewText = PluginText.Get("ChatPreviewABCAbc") };
            IFontId id = DalamudDefaultFontAndFamilyId.Instance;
            try { id = FontChoice.Restore(settings.FontIdType, settings.FontIdJson) ?? id; }
            catch { /* A missing saved font must not prevent opening the chooser. */ }
            fontChooser.SelectedFont = new SingleFontSpec { FontId = id, SizePx = settings.FontSize, LetterSpacing = settings.EffectiveLetterSpacing };
        }
        ImGui.SameLine();
        var changed = UiButton(PluginText.Label("ResetToDefaultFont"));
        if (changed) { settings.FontIdType = ""; settings.FontIdJson = ""; RebuildChatFont(); }
        UiDescription(PluginText.Get("SelectAGameOrSystemFont"));
        if (fontNotice.Length > 0) ImGui.TextWrapped(fontNotice);
        return changed;
    }
}
