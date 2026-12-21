# AnchorFeeds skins

Skins control **layout, typography, chrome, shape, and density**. Colors come from the selected **Theme**. Included skins **Broadcast Studio**, **Modern Glass**, and **Editorial Desk** each ship a matching default theme named after the skin. You can still override that palette with Light, Dark, Charcoal, or System Desktop. Classic has no custom default theme and uses the standard Theme list.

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
  window_bevel_width: 0
  window_bevel_strength: 0
default_theme:
  window_background: "#FF101418"
  title_bar_background: "#FF101418"
  sidebar_background: "#FF141A22"
  surface_background: "#FF1A212B"
  elevated_background: "#FF222A36"
  text_primary: "#FFF4F1EA"
  text_secondary: "#FFB7BDC6"
  accent: "#FFE0A03A"
  accent_text: "#FF1A1408"
  border: "#FF3A414C"
  live_indicator: "#FFE23B3B"
```

Rules:

- `id` must be 1–64 characters: lowercase letters, digits, `.`, `_`, or `-`. It cannot be `classic`, `broadcast-studio`, `modern-glass`, or `editorial-desk`.
- `display_name` is the label shown in **Settings → Interface → Skin**. When the skin includes `default_theme`, the same name appears in the Theme list while that skin is selected.
- Any omitted token inherits the Classic value.
- `default_theme` is optional. Omitted color tokens inherit the Light palette, then the completed palette is validated.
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
| `window_tint_opacity` | Glass window tint strength | `1` | `0.12`–`1` |
| `pane_opacity` | Glass sidebar / library / reader pane frost | `1` | `0.35`–`1` |
| `card_opacity` | Glass card and player-bar frost | `1` | `0.45`–`1` |
| `selected_opacity` | Glass selected / hovered card frost | `1` | `0.60`–`1` |
| `window_bevel_width` | Mitered outer frame depth on restored windows | `0` | `0`–`30` |
| `window_bevel_strength` | Outer-dark to inner-light bevel intensity | `0` | `0`–`1` |

`backdrop_capability` is accepted as an alias of `backdrop_mode`.

Player bar styles:

- `classic` keeps the original transport row inside the player.
- `broadcast` uses a compact studio console bar with a **News Anchor voice** caption. The live audio waveform is not part of this skin.
- `glass` uses a pill-shaped playback bar with rounded controls.
- `editorial` moves a slim **News Anchor** strip to the bottom of the window.

`backdrop_mode: mica` or `acrylic` asks Windows 11 for a real DWM system backdrop (`DwmSetWindowAttribute` / `WindowBackdropType`). Modern Glass uses `acrylic` (`DWMSBT_TRANSIENTWINDOW` / `3` on Windows 11 22621+). On Windows 10, or when DWM rejects the request, AnchorFeeds keeps the same layout and uses a translucent theme surface instead of failing.

When `backdrop_mode` is `acrylic` or `mica`, the skin applies glass material: theme colors stay in the Theme, and the skin multiplies those colors by the opacity tokens above. Omitted glass opacities use Modern Glass defaults (`0.18` window tint, `0.48` panes, `0.62` cards, `0.78` selected cards). Non-glass skins ignore the opacity tokens and stay fully opaque.

`sidebar_style: contrast` uses the Theme `sidebar_background` when that color already contrasts with the reading surface, as Editorial Desk does with its ink-navy sidebar. Otherwise it derives a high-contrast navigation pane from the active Theme so Light, Dark, Charcoal, and System Desktop stay legible.

## Default theme palette

A skin may include an optional `default_theme` block with the same color tokens as a Custom palette:

| Token | What it colors |
| --- | --- |
| `window_background` | Window chrome and outer surface |
| `title_bar_background` / `title_bar_foreground` / `title_bar_inactive_foreground` | Custom title bar |
| `sidebar_background` | Navigation pane |
| `surface_background` / `elevated_background` | Reading panes, cards, and player surfaces |
| `text_primary` / `text_secondary` / `text_muted` | Body, metadata, and muted labels |
| `accent` / `accent_hover` / `accent_pressed` / `accent_text` | Primary actions, selection, and keyword pills |
| `border` / `window_border` / `window_border_active` | Pane, card, and window borders |
| `highlight` / `selected_background` | Hover and selected rows |
| `live_indicator` | Broadcast **ON AIR** badge |
| `danger` / `close_button_hover` / `close_button_hover_foreground` / `caption_button_hover` | Close and caption buttons |
| `image_background` | Article image well |
| `article_text_background` / `article_text_foreground` | Article body text |
| `menu_hover_background` / `menu_hover_text` | Menus and combo-box highlight |

Every value must be a hex color such as `#FF2563A6`. Prefer opaque theme colors; glass skins apply translucency themselves. While the skin is selected, **Settings → Interface → Theme** lists the skin `display_name` as that default palette. Switching to another skin removes the previous default from the list.

`show_on_air_badge: true` shows a subtle **ON AIR** badge in the title bar only while article audio is playing.

`window_bevel_width` and `window_bevel_strength` control the mitered outer frame around custom `WindowChrome` windows. Width is the restored-window bevel depth in pixels. Each of the four sides draws its own perpendicular gradient from a darker outer edge to a lighter inner lip, meeting at 45-degree mitered corners. Strength scales those Theme-derived edge colors and the recessed inner well. Colors always come from the active Theme, including glass frost, so Light, Dark, Charcoal, System Desktop, and custom palettes stay cohesive. User skins with `window_bevel_width` greater than `0` get the same four-side frame. Set both tokens to `0` to keep a Classic 1px window border. When the window is maximized, AnchorFeeds collapses the bevel padding to `0` so the frame sits flush with the monitor edges. Included defaults:

- **Classic:** `0` / `0` — flat 1px border.
- **Broadcast Studio:** `25` / `0.88` — machined studio-hardware bevel.
- **Modern Glass:** `25` / `0.72` — luminous frosted rim that keeps Acrylic transparency.
- **Editorial Desk:** `25` / `0.58` — refined framed desk bevel.

## How skins compose with themes

1. The **Theme** supplies semantic colors: window, title bar, sidebar, surfaces, text, accent, borders, live indicator, and close-button hover.
2. The **Skin** supplies structure: fonts, radii, spacing, borders, title bar height, elevation, player bar style, backdrop mode, sidebar treatment, list item shape, glass opacity, window bevel, and the optional ON AIR badge.
3. Selecting a skin in Settings auto-selects that skin's default theme when one is defined. You can then override the colors with Light, Dark, Charcoal, or System Desktop. Saving keeps the exact Skin + Theme pair.
4. AnchorFeeds applies the theme brushes first, then the skin tokens. Glass skins then frost those theme colors; they do not replace the palette.

Included default palettes:

- **Broadcast Studio:** deep charcoal-obsidian surfaces, elevated dark-slate cards, amber accent, broadcast-red **ON AIR** highlight, off-white text.
- **Modern Glass:** airy slate-blue / mist colors with cyan accents. The skin frosts those colors so Light, Dark, Charcoal, System Desktop, or a custom theme still read as tinted glass.
- **Editorial Desk:** ink-navy sidebar, warm newsprint reading surface, copper accent and dividers.

## Create, test, and share a skin

1. Copy `skins/starter-classic` to a new folder, for example `skins/my-night-desk`.
2. Edit `skin.yaml`. Change `id` to `my-night-desk` and set `display_name`.
3. Start AnchorFeeds, open **Settings → Interface**, and click **Refresh** next to Skin.
4. Select your skin. If the manifest includes `default_theme`, Settings auto-selects a Theme named after the skin and previews both immediately. Click **Save** to keep the choice, or **Cancel** to restore the previous appearance.
5. If the skin does not appear, check the troubleshooting tips below. Enable verbose debug logging in **Settings → Maintenance** to see skip reasons in `AnchorFeeds-debug.log`.
6. To share the skin, zip the skin folder (`my-night-desk/skin.yaml`) and tell people to extract it into their `skins` folder.

Keep shared skins as token manifests only. Do not include executables or XAML.

## Troubleshooting

- **The skin is missing from the picker.** Confirm the file is `.yaml`, `.yml`, or `.json`, named `skin.yaml` inside a folder or placed directly in `skins`. Click **Refresh**.
- **AnchorFeeds opened with Classic instead.** The saved `appearance_skin` is missing or invalid. Restore the skin files and click **Refresh**, or pick Classic and save.
- **The skin was skipped.** A token is out of range, `id` is invalid, the file is too large, or the file looks like XAML/XML. Fix the manifest and refresh.
- **Fonts look unchanged.** Use a font family installed on that PC. If the name is wrong, WPF falls back to a default face.
- **Colors look wrong.** Select the skin again to restore its default theme, or switch Light / Dark / Charcoal / System Desktop in Settings. Confirm `default_theme` hex values if you authored a user skin.
- **Portable vs installed.** Portable Mode reads `skins` beside the executable. Installed mode reads `%LOCALAPPDATA%\anchorfeeds\skins`. Copy the skin into the folder that matches how you run the app.
