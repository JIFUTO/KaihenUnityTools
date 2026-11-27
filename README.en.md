# Kaihen Unity Tools (改変Unity便利ツール)

[日本語](README.md) | English

A small Unity editor extension that makes editing VRChat avatars a little easier.

- **Import Highlight**: highlights the assets you just imported in the Project window, so you can find them quickly
- **Hierarchy Toggles**: adds an active ON/OFF checkbox and an EditorOnly toggle button to each row of the Hierarchy

It is editor-only, so nothing from this tool is included in your avatar upload.

## Installation

### Via VCC (VRChat Creator Companion) — recommended

1. Open the [listing page](https://jifuto.github.io/KaihenUnityTools/) and click **VCCに追加** (Add to VCC)
   - If the button does not work, paste the following URL into VCC under **Settings > Packages > Add Repository**
     ```
     https://jifuto.github.io/KaihenUnityTools/index.json
     ```
2. In VCC, open your project with **Manage Project** and add **改変Unity便利ツール**

### Manual installation

1. Download `com.jifuto.kaihen-unity-tools-x.x.x.zip` from [Releases](https://github.com/JIFUTO/KaihenUnityTools/releases)
2. Create a folder named `com.jifuto.kaihen-unity-tools` inside your project's `Packages` folder and extract the zip into it

## Usage

### Import Highlight (Project window)

When you import a unitypackage or drag and drop files into the project, the new assets are highlighted.
The folders that contain them get a lighter highlight too, so you can tell where they went even while the folders are collapsed.

- For a unitypackage, everything it brings in is highlighted (including existing files it overwrites)
- For drag and drop and similar, only assets that did not exist in the project before are highlighted
- The next import replaces the highlight
- Saving or reimporting existing assets, or auto-saves by other tools, do not change the highlight
- The highlight survives script recompilation (it is reset when you close Unity)
- To clear it manually: **Tools > 改変Unity便利ツール > インポート強調をクリア** (Clear Import Highlight)

### Hierarchy Toggles

Two controls appear at the right end of each Hierarchy row.

| Control | What it does |
|---|---|
| **EO** button | Switches the tag between `EditorOnly` and `Untagged`. EditorOnly rows get a light red tint and a white name |
| Checkbox | Turns the GameObject active (visible) ON/OFF |

- **Multiple selection**: clicking any selected row applies the same state to every selected object
- **Alt + click**: also switches all child objects
- **Undo**: both can be undone with Ctrl+Z

> [!NOTE]
> Removing EditorOnly sets the tag to `Untagged`, even if the object had a different tag before.

## Settings

Open **Edit > Preferences > 改変Unity便利ツール** (or **Tools > 改変Unity便利ツール > 設定を開く** / Open Settings).

| Setting | Description |
|---|---|
| Import Highlight: Enabled / Color | Turn the feature ON/OFF and choose its color |
| Hierarchy: Enabled | Turn the feature ON/OFF |
| Adjust FaceEmo button position | Automatically moves FaceEmo's "Emo" button so it does not overlap the EO button |
| EditorOnly color | Color of EditorOnly rows and the EO button |

Settings are stored per PC and shared across all projects.

## Good to know

- **Modular Avatar previews**: toggles made with this tool are recorded for Undo (Ctrl+Z), so Modular Avatar (NDMF) previews such as Shape Changer update the moment you toggle an object — the same as toggling the checkbox in the Inspector.
- **If you use FaceEmo**: to keep the "Emo" button from overlapping, this tool changes FaceEmo's "Emo button position offset" setting. If you remove this tool and want the original position back, set that value to `20` in FaceEmo's settings.

## Requirements

- Unity 2022.3 (a VRChat SDK 3 project)

## License

[MIT License](LICENSE)
