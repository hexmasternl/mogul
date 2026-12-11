# Mogul design system

Version 1 · 2026-12-02 · Live copy: https://claude.ai/artifact/WWBw8AykAQ8cpkx8J9We2M
Visual reference: [showcase.html](showcase.html) / [showcase.pdf](showcase.pdf)

Mogul is a ski resort building and management game. Its look is a winter day in the Alps: white snow, clear blue sky and deep blue shade, with warm golden-hour light on the peaks for the moments that matter. The interface should feel like the resort's own signage and office paperwork. It is calm and readable, with numbers you can trust, so the player feels like the owner rather than someone playing a toy.

This first version covers colour, type, spacing, radius, shadow and touch sizes. It has no components or logo yet.

## Principles

1. **Snow and sky first.** Most of the screen is the 3D mountain. UI panels are very light blue (`surface-200`) with dark-blue text (`ink`), so they sit on the snow without glaring.
2. **Gold marks what matters.** Headings take the golden-hour colour: `gold` on a `dusk` title bar or at night, `heading` on light panels. Gold is for titles only, never for body text or buttons.
3. **Believable, not photoreal.** The game should be realistic enough that you believe you own the resort, but simple enough to run smoothly on a laptop and later on a tablet.
4. **Every action works by touch.** Hit targets are at least `hit-target` (44px). Nothing depends on hover or right-click. Placement uses Confirm and Cancel buttons.

## Art direction: grounded, performance-first

| Do | Avoid |
| --- | --- |
| Real proportions for lifts, chalets, pylons and people, so scale reads correctly | Cartoon exaggeration such as huge heads or bendy buildings |
| Low-to-mid poly models with smooth normals and clean silhouettes | High-poly detail, normal-map-heavy assets, photogrammetry |
| Flat or lightly textured materials from a shared palette atlas (snow, timber, slate, steel, pine) | A unique texture per object |
| One warm key light (sun) and a cool sky fill, with lighting baked where possible | Many dynamic lights and real-time GI |
| Golden-hour tint at the start and end of each day, which matches the UI headings | Heavy post-processing, bloom or film grain |
| Simple instanced trees, rocks and skiers with LODs and impostors in the distance | Individually animated crowds at full detail |
| Snow as a white-to-`sky` gradient with soft blue shade on north faces | Pure white snow with no shading, which looks flat and hurts the eyes |

Skiers are small, readable figures in bright jackets, so you can follow them down a piste and read the flow at a glance.

## Colour tokens

Two themes: **Day** (default) and **Night skiing**.

| Token | Day | Night | Use |
| --- | --- | --- | --- |
| `snow` | `#ffffff` | `#ffffff` | Pure white. Snow highlights, input fields and cards on a panel, text on `brand` and `dusk` fills. |
| `surface-100` | `#f4f9fe` | `#0b1a2e` | App chrome and full-screen menus (title screen, season summary). |
| `surface-200` | `#eaf3fc` | `#12263f` | **The reading ground**: every panel, dialog and details panel. Body text is `ink` on this. |
| `surface-300` | `#d3e4f5` | `#1a3352` | Inset wells, hovered and selected rows, pressed secondary buttons. |
| `line` | `#b4cbe3` | `#2b4a70` | Hairlines between rows and around panels. Decorative only; input borders use `ink-muted`. |
| `ink` | `#0d2a4a` | `#e4eefa` | Dark-blue body text (≥12:1 by day). |
| `ink-muted` | `#3d5a7a` | `#a9c0da` | Secondary text, units, captions, input borders, icons (6.5:1 by day). |
| `brand` | `#1f5fa8` | `#5aa2e6` | Alpine blue. Primary buttons, selection, active tool, links, focus rings. |
| `on-brand` | `#ffffff` | `#0b1a2e` | Text and icons on `brand` (6.4:1 by day). |
| `dusk` | `#13345c` | `#1d4778` | Panel title bars, top HUD strip, header bands. Carries `gold` headings. |
| `card-overlay` | `rgba(19, 52, 92, 0.85)` | `rgba(29, 71, 120, 0.85)` | `dusk` at 85 %: the fact overlay on build cards. Text on it is `snow` (≥4.5:1 over any picture). |
| `card-state` | `rgba(19, 52, 92, 0.92)` | `rgba(29, 71, 120, 0.92)` | `dusk` at 92 %: the locked or disabled band at the top of a build card picture. |
| `gold` | `#f5b942` | `#f5b942` | Golden-hour headings on `dusk` (7.1:1) and at night. Never text on light grounds. |
| `heading` | `#a85400` | `#f5b942` | Golden-hour heading text on light grounds (4.8:1 on `surface-200`). |
| `ember` | `#e07a1f` | `#f08c32` | Sunset-orange accent fill: notifications, unlock badges, income flash, milestones. Fill only; text on it is `ink`. |
| `sky` | `#9cc8ee` | `#2c5d8f` | Decorative: progress tracks, empty map areas, illustration. Never text. |
| `valid` | `#23863a` | `#4cc265` | Placement preview OK. Always with a check icon. |
| `invalid` | `#c42b1c` | `#ff6b5b` | Placement preview blocked. Always with a cross icon and a reason line. |
| `piste-green` | `#2f9e44` | `#3fb757` | Beginner piste. |
| `piste-blue` | `#1c6fd6` | `#3d8bf0` | Easy piste. |
| `piste-red` | `#d0342c` | `#ef4a40` | Intermediate piste. |
| `piste-black` | `#14181d` | `#05070a` | Expert piste. |
| `road` | `#2b3644` | `#4f5d70` | Roads map overlay: the drivable road network (valley road and built roads). Dark asphalt grey-blue, at least 3:1 against `snow` in both themes. Always with the road icon. |
| `service-road` | `#b86e12` | `#e0962a` | Roads map overlay: the groomers-only service road, hatched. Amber, told apart from `road` by hue and hatch. |
| `overlay-dim` | `#0d2a4a` | `#03080f` | Map overlays: the dark tint (about 25 %) that dims the ground the overlay does not highlight. Never text. |

### Colour rules

- **Golden headings on light blue.** True golden-hour yellow (`gold`) reaches only 1.6:1 on a light panel. By day, headings use `heading`, a deep amber (4.8:1). The signature look is a `dusk` title bar with `gold` text above a `surface-200` body, on every panel.
- `ember` is always a fill with `ink` text, never coloured text.
- `valid` and `invalid` always come with an icon (check or cross) and a short reason ("Too steep: 38°, max 30°"). Colour is never the only signal.
- Piste colours follow the European system, with difficulty taken from slope steepness. Piste lines and badges always get a 2px `snow` outline, so blue pistes read apart from `brand` and black pistes read on dark rock and at night.
- The night theme keeps the same roles; `gold` becomes the heading colour everywhere.

## Typography

**Barlow Condensed** for titles and headers, **Barlow** for body text and numbers. Both are free Google Fonts (SIL Open Font License) from the same superfamily. The road-sign roots read like piste and lift signage, and the clear tabular figures suit a management game full of numbers.

Load (web/prototypes): `https://fonts.googleapis.com/css2?family=Barlow+Condensed:wght@600;700;800&family=Barlow:wght@400;500;600&display=swap`
Shipped game: bundle the font files with the game rather than loading them at run time.

| Family token | Stack |
| --- | --- |
| `display` | `"Barlow Condensed", "Arial Narrow", sans-serif` |
| `body` | `Barlow, system-ui, sans-serif` |

| Style | Family | Size / line | Weight | Use |
| --- | --- | --- | --- | --- |
| `title` | display | 64 / 60px, tracking 0.01em | 800 | Game logo, title screen, season-end headline. Capitals, `heading` or `gold`. |
| `h1` | display | 36 / 40px | 700 | Screen titles: Research, Finances, Season summary. |
| `h2` | display | 26 / 30px | 600 | Panel title in a `dusk` title bar (`gold`) or section header on a panel (`heading`). |
| `h3` | display | 20 / 24px, tracking 0.02em | 600 | Group headers inside a panel. `heading` by day. |
| `body` | body | 16 / 24px | 400 | Default reading text. `ink` on `surface-200`. |
| `body-strong` | body | 16 / 24px | 600 | Emphasis and tutorial instructions. |
| `figure` | body | 20 / 24px | 600 | HUD numbers: money, guests, snow depth. Tabular figures. |
| `label` | body | 14 / 20px | 500 | Form labels, button text, stat labels, tabs. |
| `caption` | body | 13 / 18px | 400 | Units, secondary stats, timestamps. `ink-muted`. Smallest text in the game. |

Type rules: display styles for headings only; everything read in sentences or numbers uses the body family. `title` is in capitals; other headings in sentence case.

### Pairings considered (not chosen)

| | Feel | Title | Headers | Body |
| --- | --- | --- | --- | --- |
| B | 1930s Swiss travel poster | Josefin Sans 700 | Josefin Sans 600 | Nunito Sans |
| C | Modern resort brand | Archivo Expanded 800 | Archivo 700 | Atkinson Hyperlegible |
| D | Timber chalet | Alfa Slab One | Roboto Slab 600 | Source Sans 3 |

## Spacing

| Token | Value | Use |
| --- | --- | --- |
| `space-1` | 4px | Icon to label, figure to unit. |
| `space-2` | 8px | Between related controls, list row padding. |
| `space-4` | 16px | Panel padding, gap between groups. |
| `space-6` | 24px | Between panel sections; screen-edge inset for anchored panels. |
| `space-8` | 32px | Full-screen menu margins, dialog padding. |

## Radius

| Token | Value | Use |
| --- | --- | --- |
| `radius-sm` | 6px | Inputs, chips, piste badges, small buttons. |
| `radius-md` | 12px | Panels, dialogs, build-menu tiles, primary buttons. |
| `radius-pill` | 999px | Toggles, HUD counters, progress bars. |

## Shadow

| Token | Day | Night | Use |
| --- | --- | --- | --- |
| `shadow-panel` | `0 2px 8px rgba(13,42,74,.16)` | `0 2px 8px rgba(0,0,0,.45)` | Every panel floating over the 3D world. One level only. |

## Sizes (touch)

| Token | Value | Use |
| --- | --- | --- |
| `hit-target` | 44px | Minimum width and height of anything tappable. |
| `icon` | 24px | Standard icon inside a 44px target. |
| `build-tile` | 72px | Build-menu tiles in the bottom bar. |

## Scene colours

3D scene colours that are not UI (game-play-main-road-cars). Roads are a cleared, dark surface with snow banks and orange edge posts so they read against snow at the default camera distance. The scene uses the Day values and its lighting does the night; the Night values are for night-skiing views that light the scene brighter.

| Token | Day | Night | Use |
| --- | --- | --- | --- |
| `road-surface` | `#3b4048` | `#4a5059` | Road and main road surface (cleared asphalt). |
| `road-bank` | `#eef3f8` | `#d9e3ee` | Ploughed snow banks along both road edges. |
| `road-post` | `#e07a1f` | `#f08c32` | Edge posts every 25 m. |

## Car palette

Visitor cars (game-play-main-road-cars) get one of these colours at random when they spawn and keep it until they leave. Muted, everyday paint colours that read against snow and the dark road surface; the same in both themes, since the scene lighting does the night.

| Token | Day | Night | Use |
| --- | --- | --- | --- |
| `car-red` | `#b8342b` | `#b8342b` | Car paint. |
| `car-white` | `#e8ecf0` | `#e8ecf0` | Car paint. |
| `car-silver` | `#9aa4ae` | `#9aa4ae` | Car paint. |
| `car-black` | `#22272d` | `#22272d` | Car paint. |
| `car-navy` | `#26497c` | `#26497c` | Car paint. |
| `car-green` | `#2f6b45` | `#2f6b45` | Car paint. |
| `car-yellow` | `#d9a92f` | `#d9a92f` | Car paint. |
| `car-orange` | `#cf6526` | `#cf6526` | Car paint. |

## Layout and touch

- Panels are anchored to screen edges with a `space-6` inset, `radius-md` corners, `shadow-panel` and `space-4` padding, and they can collapse.
- Every tappable thing is at least `hit-target` square, with `space-2` between neighbours.
- Focus and selection use a 3px `brand` ring, which also marks the selected 3D object.
- Inspect info lives in a details panel opened by click or tap, never in a hover tooltip.

## Illustration: main menu background

The title screen sits on a layered alpine scene that drifts slowly, with nearer layers moving more, so it reads as depth. Preview it, including Day/Night, aspect-ratio crops and full displacement, in [main-menu-background.html](main-menu-background.html).

- **Layers, back to front:** sky, far range, hero peak, clouds, mid ridge with forest, village and drag lift, near pines, foreground snow. Each is one SVG on a shared 2560 × 1280 artboard in `game/Assets/Mogul/Content/UI/MainMenu/Background/{Day,Night}/`.
- **Generated, not hand-edited:** `node design-system/main-menu-background/generate.mjs` writes all 16 files from `tokens.json`. Day and Night share the same geometry; change the generator, not the SVGs.
- **Palette:** token colours only. Lighter and darker tints come from opacity and gradients between tokens, never new hex values. An edit-mode test enforces this.
- **Day** is a golden-hour afternoon: low sun on the right, `gold`/`ember` alpenglow on sunlit faces, `sky` shade on the others, timber chalets (`heading`) with snow roofs. **Night** is night skiing: moon and stars, moonlit faces on the left, `gold` windows, floodlit piste and lift.
- **Composition:** anything that must stay visible sits inside x 540–2020, y 190–1090. That is what remains on screen at 4:3 and 21:9 with every layer at its largest displacement.
- **SVG subset:** shapes, paths and gradients with presentation attributes only. No CSS, filters, masks, text or images, so Unity's importer draws them the same as a browser.

## Voice

Write like a resort manager's notes: short, concrete, with units. "Queue at Dorfbahn: 14 min. Add capacity or a second lift." beats "Uh oh, skiers are getting impatient!" Use metres, km/h, people per hour, € and °C. Sentence case on buttons ("Open lift", "Confirm placement").

## Still open

- Logo and wordmark. Until one exists, the name is set in `title`.
- Icon set: line icons, 2px stroke on a 24px grid, drawn in `ink`. Not yet chosen.
- Components: title-bar panel, buttons, build tile, HUD counter, placement Confirm/Cancel bar (sketched in the showcase, not yet specified).
