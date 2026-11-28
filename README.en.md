[JP](README.md) | **EN**

# Plugin Chat Overlay

Plugin Chat Overlay separates plugin notifications into an overlay with configurable tabs. It can also display copies of game logs. Both features are off by default.

## Installation

1. Add the following URL to **Custom Plugin Repositories** in Dalamud settings.
2. Install **Plugin Chat Overlay** from the plugin installer.
3. Run `/pcoverlay config`. Under 「基本」 (General), enable plugin notification separation or game log copying. Under 「タブ」 (Tabs), choose which game logs to show on each tab.

```text
https://raw.githubusercontent.com/minasis-min/Minasis-Dalamud-Plugins/main/pluginmaster.json
```

In General, use Language to switch between English and Japanese.

## Features

- Copies selected game logs to the overlay while keeping them in the game's chat. Each tab can show a different set of logs.
- Routes notifications by source plugin. Tabs can be detached into separate windows or moved back into another window.
- Preserves original chat colors and lets you adjust timestamp color, font, text size, line spacing, and background opacity.
- Copies text with drag selection and Ctrl+C or through the right-click menu. Ctrl+C can be disabled in settings.
- Supports window movement, resizing, snapping, and hiding the title bar or tab bar.
- Shows native tooltips for item links and can hide the overlay during cutscenes or while logged out.

Choose between **Dalamud Default** and **MinasisUI** for the settings UI. Dalamud Default is used initially.

## Commands

| Command | Action |
| --- | --- |
| `/pcoverlay` | Show the chat window |
| `/pcoverlay config` | Open settings |
| `/pcoverlay reset` | Clear overlay history |
| `/pcoverlay test` | Print test notifications |

## Notes

- Requires Windows x64 and Dalamud API 15. Game or Dalamud updates may temporarily interrupt notification separation.
- Some output methods and notifications already hidden by another plugin cannot be captured. Routing recognizes a leading `[Name]` or `Name:`. Notifications without a source name remain uncategorized.
- If another plugin is hiding notifications you want to capture, turn off that plugin's notification-hiding option.
- Plugin notification and game log histories each default to 100 entries and can hold up to 1,000. History clears on exit or reload. Settings are stored in Dalamud's standard configuration folder.
- Include the plugin version and steps to reproduce when reporting bugs. [Issues](https://github.com/minasis-min/PluginChatOverlay/issues)

## License

[MIT](LICENSE)
