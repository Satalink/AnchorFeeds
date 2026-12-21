# AnchorFeeds skins

Skins control **layout, typography, chrome, shape, and density**. They do not own colors. Colors come from the selected **Theme** (Light, Dark, Charcoal, System Desktop, or a future Custom palette). You can mix any valid skin with any theme.

AnchorFeeds loads skins as **plain YAML or JSON token files**. It never runs scripts, never loads user XAML, and never loads DLLs from the skins folder. If a skin file is missing or malformed, AnchorFeeds skips it and falls back to the built-in **Classic** skin instead of crashing.

## Where the `skins` folder lives

| Mode | Folder |
| --- | --- |
| Portable Mode (default) | `skins` beside `AnchorFeeds.exe` |
| Installed / Portable Mode off | `%LOCALAPPDATA%\anchorfeeds\skins` |
| This repository | `skins/` at the repo root, copied beside the app when you build |

AnchorFeeds also scans the other location, so a skin dropped in either folder can still be found. If the same `id` exists in both places, the later scan wins: portable mode prefers the folder beside the executable last, and installed mode prefers `%LOCALAPPDATA%\anchorfeeds\skins` last.

The included skins **Classic**, **Broadcast Studio**, **Modern Glass**, and **Editorial Desk** are always available, even if the `skins` folder is empty. A user skin cannot reuse those ids.

## Folder structure

Use one folder per skin, with a `skin.yaml` (or `skin.yml` / `skin.json`) manifest:

```text
skins/
  README.md
  starter-classic/
    skin.yaml
  my-night-desk/
    skin.yaml
```

You can also drop a single file in the skins folder:

```text
skins/
  my-night-desk.yaml
```

The file name, or the folder name when the file is `skin.yaml`, becomes the default `id` if the manifest omits `id`.

## File format

YAML is the recommended format because it is easy to read and comment. JSON with the same keys is also accepted.

```yaml
id: my-night-desk
display_name: My Night Desk
tokens:
  headline_font_family: Georgia
  headline_font_size: 20
  body_font_family: Segoe UI
  body_font_size: 13
  card_corner_radius: 10
  button_corner_radius: 4
  input_corner_radius: 4
  window_corner_radius: 0
  content_spacing: 14
  control_spacing: 8
  border_thickness: 1
  card_elevation: subtle
  player_bar_style: classic
  backdrop_mode: none
  title_bar_height: 36
  player_title_font_size: 24
  show_on_air_badge: false
  sidebar_style: standard
  list_item_style: row
```

Rules:

- `id` must be 1–64 characters: lowercase letters, digits, `.`, `_`, or `-`. It cannot be `classic`, `broadcast-studio`, `modern-glass`, or `editorial-desk`.
- `display_name` is the label shown in **Settings → Interface → Skin**.
- Any omitted token inherits the Classic value.
- Manifests must be 64 KB or smaller.
- `.xaml`, `.dll`, `.exe`, and script files are ignored.

## Skin tokens

| Token | What it controls | Classic default | Allowed values |
| --- | --- | --- | --- |
| `headline_font_family` | Headline / title typeface | `Segoe UI` | Installed font family name |
| `headline_font_size` | Headline size | `18` | `10`–`48` |
| `body_font_family` | Body and UI typeface | `Segoe UI` | Installed font family name |
| `body_font_size` | Body / UI size | `12` | `8`–`32` |
| `card_corner_radius` | Cards, panes, and player surfaces | `8` | `0`–`32` |
| `button_corner_radius` | Buttons | `0` | `0`–`32` |
| `input_corner_radius` | Text boxes and combo boxes | `0` | `0`–`32` |
| `window_corner_radius` | Outer window chrome | `0` | `0`–`24` |
| `content_spacing` | Outer content margin | `16` | `0`–`48` |
| `control_spacing` | Gap between related controls | `8` | `0`–`32` |
| `border_thickness` | Card and pane borders | `1` | `0`–`8` |
| `card_elevation` | Card shadow style | `none` | `none`, `subtle`, `layered` |
| `player_bar_style` | Player bar treatment | `classic` | `classic`, `broadcast`, `glass`, `editorial` |
| `backdrop_mode` | Window backdrop / glass | `none` | `none`, `acrylic`, `mica` |
| `title_bar_height` | Custom title bar height | `36` | `24`–`64` |
| `player_title_font_size` | Now-playing headline size | `24` | `12`–`48` |
| `show_on_air_badge` | Title-bar **ON AIR** badge while audio plays | `false` | `true` or `false` |
| `sidebar_style` | Navigation pane treatment | `standard` | `standard`, `contrast`, `floating` |
| `list_item_style` | Feed Library item shape | `row` | `row`, `structured`, `card`, `editorial` |

`backdrop_capability` is accepted as an alias of `backdrop_mode`.

Player bar styles:

- `classic` keeps the original transport row inside the player.
- `broadcast` uses a compact studio console bar with a **News Anchor voice** caption. The live audio waveform is not part of this skin.
- `glass` uses a pill-shaped playback bar with rounded controls.
- `editorial` moves a slim **News Anchor** strip to the bottom of the window.

`backdrop_mode: mica` or `acrylic` asks Windows 11 for a real DWM system backdrop (`DwmSetWindowAttribute` / `WindowBackdropType`). On Windows 10, or when DWM rejects the request, AnchorFeeds keeps the same layout and uses a translucent or solid theme surface instead of failing.

`sidebar_style: contrast` derives a high-contrast navigation pane from the active Theme. It does not hardcode a palette, so Light, Dark, Charcoal, and System Desktop stay legible.

`show_on_air_badge: true` shows a subtle **ON AIR** badge in the title bar only while article audio is playing.

## How skins compose with themes

1. The **Theme** supplies semantic colors: window, title bar, sidebar, surfaces, text, accent, borders, live indicator, and close-button hover.
2. The **Skin** supplies structure: fonts, radii, spacing, borders, title bar height, elevation, player bar style, backdrop mode, sidebar treatment, list item shape, and the optional ON AIR badge.
3. AnchorFeeds applies the theme brushes first, then the skin tokens. Changing Theme does not reset Skin, and changing Skin does not reset Theme.

A user skin should not include color values. If you want a different palette, change the Theme, or wait for the Custom theme picker.

## Create, test, and share a skin

1. Copy `skins/starter-classic` to a new folder, for example `skins/my-night-desk`.
2. Edit `skin.yaml`. Change `id` to `my-night-desk` and set `display_name`.
3. Start AnchorFeeds, open **Settings → Interface**, and click **Refresh** next to Skin.
4. Select your skin. Theme and skin apply immediately. Click **Save** to keep the choice, or **Cancel** to restore the previous appearance.
5. If the skin does not appear, check the troubleshooting tips below. Enable verbose debug logging in **Settings → Maintenance** to see skip reasons in `AnchorFeeds-debug.log`.
6. To share the skin, zip the skin folder (`my-night-desk/skin.yaml`) and tell people to extract it into their `skins` folder.

Keep shared skins as token manifests only. Do not include executables or XAML.

## Troubleshooting

- **The skin is missing from the picker.** Confirm the file is `.yaml`, `.yml`, or `.json`, named `skin.yaml` inside a folder or placed directly in `skins`. Click **Refresh**.
- **AnchorFeeds opened with Classic instead.** The saved `appearance_skin` is missing or invalid. Restore the skin files and click **Refresh**, or pick Classic and save.
- **The skin was skipped.** A token is out of range, `id` is invalid, the file is too large, or the file looks like XAML/XML. Fix the manifest and refresh.
- **Fonts look unchanged.** Use a font family installed on that PC. If the name is wrong, WPF falls back to a default face.
- **Colors look wrong.** Colors come from Theme, not Skin. Switch Light / Dark / Charcoal / System Desktop in Settings.
- **Portable vs installed.** Portable Mode reads `skins` beside the executable. Installed mode reads `%LOCALAPPDATA%\anchorfeeds\skins`. Copy the skin into the folder that matches how you run the app.
