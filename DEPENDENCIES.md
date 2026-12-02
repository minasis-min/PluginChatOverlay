# Dependencies

PluginChatOverlay uses the libraries provided by the Dalamud host. Host DLLs are not included in Git or release archives. Obtain the matching SDK from your Dalamud installation; do not substitute a different build merely because its API level matches.

| Component | Pinned build / source | Integration |
| --- | --- | --- |
| .NET SDK | 10.0.302, latest patch within this feature band | Build tool; `global.json` |
| Dalamud | 15.0.4.2, API 15 | Host references in `.dependencies/Dalamud-15.0.4.2/` |
| FFXIVClientStructs | Source commit `7a01d7b1af981801f11367ee0c7e939bb9d9dc1a` | Host-owned client bindings |
| MinasisUI | 1.0.32, local kit verified 2026-12-02 (DLL/source SHA256 in ADOPTION.json) | Fixed MinasisUI.dll reference |

The pinned build SDK Dalamud.dll SHA256 is `45A28993F4E7DB5CFE1A2040806FCABE1B473F76F6920829AB260FA90395A041`, module ID `32ec945c-188f-4f57-bfa4-8f660e83a2b8`. The pinned FFXIVClientStructs module ID is `e7099aa7-ff31-4099-bc72-acac9c5e4510`. The build audit checks the pinned SDK file. Runtime compatibility checks use the managed methods, native layouts and game code used by each feature.

Build references: Dalamud, Dalamud.Bindings.ImGui, FFXIVClientStructs, InteropGenerator.Runtime, Lumina, Lumina.Excel, Newtonsoft.Json. Tests additionally use the host's Mono.Cecil and cimgui.dll. The SDK must include their runtime dependencies to execute checks.

MinasisUI.dll is pinned under `vendor/MinasisUI/1.0.32/`; its SHA256 is verified before building and the DLL is included in Dev output and the distribution ZIP. The MIT license and source adoption manifest are retained. Settings use WorkspaceUi, WorkspaceWindow, WorkspaceFonts and shared controls. Historical 0.1.14 sources are retained as history and are not compiled. No Demo or Preview is included.

External component licenses and attribution are listed below. PluginChatOverlay's MIT license covers its original code and assets; it does not relicense the host or game resources.

## ビルド・配布ZIPの作成

PowerShell 7と上記の.NET SDKを用意し、対応するDalamud SDKのファイルを `.dependencies/Dalamud-15.0.4.2/` に配置します。リポジトリのルートで実行してください。

```powershell
pwsh -NoProfile -File ./scripts/build.ps1
pwsh -NoProfile -File ./scripts/package.ps1
```

公開用ソースでは配布モードが既定です。成果物は `artifacts/`、一時ファイルは `.work/` に生成し、Gitには登録しません。ZIPには本体DLL、manifest、deps.json、MinasisUI DLL、両ライセンスを含めます。アイコンはReleaseの別ファイルです。

対象ゲーム版は FFXIV 2026.11.25.0000.0000 です。配布版のインストールとゲーム内の動作は、開発時のビルド・自動チェックとは別に確認します。

## External component licenses

External Components Provided by Dalamud
--------------------------------------
The following components are provided by the Dalamud host and are not
bundled with this plugin. The MIT license for PluginChatOverlay
does not replace or override their licenses.

Dalamud
License: AGPL-3.0
https://github.com/goatcorp/Dalamud/blob/2a7b31cb7bd09fc1c9ac87b5052043c1539b2f41/LICENSE

FFXIVClientStructs
Copyright (c) 2021-2023 aers.
License: MIT
https://github.com/aers/FFXIVClientStructs/blob/7a01d7b1af981801f11367ee0c7e939bb9d9dc1a/LICENSE

Lumina
License: WTFPL-2.0
https://github.com/NotAdam/Lumina/blob/master/LICENSE

Newtonsoft.Json
Copyright (c) 2007 James Newton-King.
License: MIT
https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md

Dear ImGui
Copyright (c) 2014-2026 Omar Cornut.
License: MIT
https://github.com/ocornut/imgui/blob/master/LICENSE.txt

Dalamud also provides the API bindings, native libraries,
InteropGenerator.Runtime and icon fonts used by this plugin. These are
not bundled with this plugin; their original licenses and notices remain
applicable.

ゲーム内の併用確認項目は [TESTING.md](TESTING.md) を参照してください。
