# Mogul design system

Version 1.3 · 2026-12-18 (details panel added; 1.2: art direction raised to the look-and-feel level, uniform colours added) · Live copy: https://claude.ai/artifact/WWBw8AykAQ8cpkx8J9We2M
Visual reference: [showcase.html](showcase.html) / [showcase.pdf](showcase.pdf)

Mogul is a ski resort building and management game. Its look is a winter day in the Alps: white snow, clear blue sky and deep blue shade, with warm golden-hour light on the peaks for the moments that matter. The interface should feel like the resort's own signage and office paperwork. It is calm and readable, with numbers you can trust, so the player feels like the owner rather than someone playing a toy.

This version covers colour, type, spacing, radius, shadow, touch sizes, the HUD and the details panel. It has no other components and no logo yet.

## Principles

1. **Snow and sky first.** Most of the screen is the 3D mountain. UI panels are very light blue (`surface-200`) with dark-blue text (`ink`), so they sit on the snow without glaring.
2. **Gold marks what matters.** Headings take the golden-hour colour: `gold` on a `dusk` title bar or at night, `heading` on light panels. Gold is for titles only, never for body text or buttons.
3. **Believable, not photoreal.** The game should be realistic enough that you believe you own the resort, but simple enough to run smoothly on a laptop and later on a tablet. Real shapes and materials with a soft, tidy finish; never cartoon, never hyper-real ([look-and-feel](../docs/look-and-feel.md)).
4. **Every action works by touch.** Hit targets are at least `hit-target` (44px). Nothing depends on hover or right-click. Placement uses Confirm and Cancel buttons.

## Art direction: grounded realism with a soft edge

Real things, at real sizes, made of real materials, simplified and slightly tidied up: a good architectural model or a well-made miniature village, not a cartoon and not a photograph. **A screenshot should be mistakable for a tidy real resort at thumbnail size, and obviously a game at full size.** The full standard, with a measure-by-measure recipe for buildings, visitors and staff, is [docs/look-and-feel.md](../docs/look-and-feel.md) (approved 2026-12-18); reference pictures are in [docs/look-and-feel/](../docs/look-and-feel/).

| Do | Avoid |
| --- | --- |
| Real proportions for lifts, chalets, pylons and people (adults about 7.5 heads tall), so scale reads correctly | Cartoon exaggeration such as big heads, bendy buildings, black outlines or toon shading |
| A strong silhouette first, then modelled depth where it reads: recessed windows with frames and sills, railings, rafters, gutters, clothing parts | Painted-on details, and detail nobody sees (screws, wood grain, faces, fingers, stitching) |
| Bevelled edges on big parts (2–5 cm on buildings and vehicles, 1–2 cm on lift parts and furniture) | Razor-sharp box edges, and round-overs that make things look soft |
| Colour from the shared palette atlas, multiplied with a shared greyscale **detail atlas** (planks, plaster, shingles, metal, fabric) on a second UV at real-world scale | A unique texture per object, photo textures, photogrammetry |
| Ambient occlusion baked into vertex colour, light weathering at the foot of walls | Dirt streaks, rust, damage and grime |
| Modelled snow: a drooping roof lip, rolls on rails and sills, icicles and banks on Heavy snow | Flat white slabs on roofs; pure white snow with no shading |
| A few props per building from a shared kit (ski racks, benches, firewood, lanterns) | Empty, model-like buildings |
| One warm key light (sun) and a cool sky fill; lit windows and lanterns as emissive surfaces | Real-time lights per building, real-time GI, heavy bloom or grain |
| Golden-hour tint at the start and end of each day, which matches the UI headings | Desaturated, "documentary" colour |
| LODs everywhere, with the extra detail only in LOD0 and impostors far away | Full-detail crowds and buildings at every distance |

Colours are natural and slightly warm for materials (timber, stone, slate, plaster) and clean and fairly saturated for man-made things (lift paint, signs, vehicles, clothing). Neon is allowed only on night venues.

**People.** Visitors are small, readable figures in bright, real clothing (a jacket with collar, yoke and pockets, trousers over the boots, mittens, helmet with goggles or a hat), so you can follow them down a piste and read the flow at a glance. 20 designs (10 women, 10 men) with randomised clothing colours make every visitor look different.

**Staff uniforms** are fixed so staff stand out in any crowd (see [Uniform colours](#uniform-colours)).

## Uniform colours

Staff wear fixed colours from the 3D palette atlas (`art/blender/mogul_blender.py`, the swatch names in brackets); they are scene colours, not UI tokens, so they are not in `tokens.json`. Only skin and hair vary. Orange is reserved for instructors and red for workers; a visitor never wears a full uniform. The same in both themes, since the scene lighting does the night.

| Token | Value | Use |
| --- | --- | --- |
| `uniform-instructor` | `#ff8a1c` (`instructor-orange`) | Ski instructors: bright orange two-piece suit, `snow` waist stripe and back panel, `snow` helmet. |
| `uniform-worker` | `#d22a1e` (`signal-red`) | Mechanics and other workers: bright red one-piece suit with silver reflective bands on chest, arms and shins, black belt and beanie. |
| `uniform-medic` | `#ffffff` (`snow`) | Medical staff (ski patrol, rescuers, medical centre): white ski suit with a large `signal-red` cross on the back of the jacket, red helmet and mittens. |
| `uniform-medic-cross` | `#d22a1e` (`signal-red`) | The red cross on the medic's back. |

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

Shuttle bus paint: `brand`. The shuttle bus body is painted `brand` alpine blue through the same per-draw paint tint as the cars (game-art-detail-cars-buses), with a white band on `snow` below the windows and a `concrete` roof with a `brand` centre stripe, so it reads as the resort's bus and never as snow from above.

## Layout and touch

- Panels are anchored to screen edges with a `space-6` inset, `radius-md` corners, `shadow-panel` and `space-4` padding, and they can collapse.
- Every tappable thing is at least `hit-target` square, with `space-2` between neighbours.
- Focus and selection use a 3px `brand` ring, which also marks the selected 3D object.
- Inspect info lives in a details panel opened by click or tap, never in a hover tooltip.

## HUD

The HUD is the layer that stays over the 3D world during play. Players glance at it dozens of times a minute, so it has to stay still: **the figures change, the shapes do not.** Several values update on every HUD poll (money, visitors, weather, time). If each pill took its width from its current text, the whole top bar would twitch whenever one of them gained or lost a digit. Preview the HUD, with a side-by-side demo of content-sized and reserved-width pills, in [showcase.html](showcase.html#hud).

### Layout

```
┌──────────────────────────────────────────────────────────────────────────────────────┐
│ (Home) [Money] [Goals]      [Notification]       [Resort] [Time] [Weather] [Visitors] │
│ [Speed controls]                                                                      │
│                                                                                       │
│                         3D world · lift wait badges over base stations                │
│                                                                                       │
│                            [Build row: 5 build tiles]                                 │
│ (Overlays)                        [Build]                         [Camera controls]   │
└──────────────────────────────────────────────────────────────────────────────────────┘
```

- The top bar holds three slots. The left slot has the Home button, the money pill and the Goals pill, with the speed controls directly below the money pill. The centre slot has the notification pill. The right slot has the Resort, time, weather and visitors pills.
- When the centre slot is too narrow, the notification pill moves to a second row under the top bar. As a last step the pills' inner gaps narrow from `space-4` to `space-2` (the *tight* state). Every label stays.
- The bottom bar holds the Overlays button on the left, the Build button in the centre (its row of build tiles folds up above it) and the camera controls on the right. Debug read-outs stack above the camera controls.
- Panels the HUD opens (the Resort menu, Milestones, Weather, the notification drawer) hang below or above the element that opened it. They are panels, not part of the HUD.

### Elements

| Element | Where | Kind | Shows | Width |
| --- | --- | --- | --- | --- |
| Home button | Top left | Round button, 46px | Home icon. Asks before returning to the main menu. | Fixed |
| Money pill | Top left | Read-out | Balance `Tl 12,480`. When the balance is negative, a warning icon and `−Tl 3,200`. Flashes `ember` on income. | Reserved |
| Goals pill | Top left | Button, opens Milestones | Goals icon, "Goals", an `ember` badge with the number of unclaimed rewards | Reserved badge |
| Speed controls | Under the money pill | Group of 5 buttons | Pause, play, fast, faster, fastest; the active speed in `brand` | Fixed |
| Notification pill | Top centre | Button | The unread count or, for a new notification, its icon and title with OK (takeover: `snow` fill, `brand` text); the centred handle opens the drawer | Fixed per state |
| Resort pill | Top right | Button, opens the Resort menu | Resort icon, "Resort", chevron | Fixed |
| Time pill | Top right | Read-out | Sun or moon icon, `Sun 1 Nov · 08:00` | Reserved |
| Weather pill | Top right | Button, opens Weather | Sky icon, temperature, wind; divider; snow depth at Top and in the Valley | Reserved |
| Visitors pill | Top right | Read-out | Guests in the Resort and on the Slopes | Reserved |
| Overlays button | Bottom left | Round button | Map overlays toggle | Fixed |
| Build button and row | Bottom centre | Button and `build-tile` row | Slopes, Lifts, Accommodation, Services, Food and drink | Fixed |
| Camera controls | Bottom right | Collapsible strip | North, zoom in and out, rotate left and right, tilt up and down | Fixed |
| Lift wait badge | Over a busy lift's base station | Badge, tappable | Queue band icon and wait `14 min` | Reserved |

### Pill anatomy

- **Body:** `surface-200` fill, 1px `line` border, fully round ends, `shadow-panel`, at least `hit-target` tall, `space-4` padding left and right. In Unity a 999px radius turns into an ellipse, so the pill uses half its height (23px for a 46px pill).
- **Content, left to right:** `icon` (24px, `ink`), `space-1`, optional caption (`caption`, `ink-muted`), `space-1`, figure (`figure`: Barlow 600, 20/24). Groups inside one pill are separated by a `space-4` gap (`space-2` when tight) or by a 1px `line` divider, 24px high, with `space-2` on both sides.
- **States of a pill that is a button:** focus is a 3px `brand` border; open (its panel is showing) is a `brand` border; selected is a `surface-300` fill with a `brand` border. Read-out pills have no states.
- Pills sit `space-2` apart. Pills never shrink below their reserved width; when the top bar runs out of room, the layout steps above apply instead.

### Stable widths

1. **Each changing figure reserves the width of its widest expected text, its *template*.** A pill's width comes from its templates, never from its current values. Static text (captions, "Goals", "Resort") needs no template.
2. **Templates use `0` for every digit.** Barlow's digits are not all equally wide, and UI Toolkit has no tabular-figures switch. So at run time each `0` is replaced with Barlow 600's widest digit before measuring. The width is measured again when the font size or UI scale changes (on `GeometryChangedEvent`), as the time pill already does, and set as the figure's `min-width`.
3. **Numbers align right inside their reserved slot.** The units digit stays in one place, like a counter, and the caption next to it never moves. Text read-outs (the time pill) align left.
4. **A value that outgrows its template grows the slot once.** The slot keeps the new width for the rest of the session and never shrinks back. Width can then change at most once per added digit, not on every update.
5. **Only events may change a pill's width, never ticking values.** The notification pill changing between count and takeover, the Goals badge appearing, the window being resized and the UI scale changing are all events. The money pill always reserves room for its warning icon (left empty while the balance is positive), so a balance that hovers around zero doesn't change the pill's width.
6. **A label's text is only rewritten when its formatted string changes.** Writing the same text again would still mark the layout dirty.

| Slot | Format | Template | Notes |
| --- | --- | --- | --- |
| Money | `Tl 12,480` · `−Tl 3,200` · `Tl 123.5 M` | `−Tl 00,000,000` | From 100 M the balance shortens to one decimal and `M`, which always fits. Also reserves the warning icon and `space-1`. |
| Goals badge | `3` | `00` | Above 99 the badge shows `99+`. |
| Time | `Sun 1 Nov · 08:00` | `Wed 30 Sep · 23:59` | Already in place (time pill). |
| Temperature | `−4 °C` | `−00 °C` | |
| Wind | `33 km/h` | `000 km/h` | |
| Snow depth, Top and Valley | `114 cm` | `000 cm` each | |
| Visitors, Resort and Slopes | `1,240` | `00,000` each | |
| Lift wait | `14 min` | `00 min` | A badge floats over the world, so it never pushes other UI around, but its width still shouldn't change with every update. |
| Notification count | `No new notifications` · `3 Unread notifications` | `No new notifications` | The template is the widest of the count texts (`00 Unread notifications` if that measures wider). The takeover title truncates with an ellipsis at the slot's maximum width, so it never widens the top bar. |

## Details panel

The details panel is how the player reads a lift, building, slope or visitor. It opens when the player taps an object in the world and shows one object at a time. It should read like a page from the resort office: a dark title bar, a light body, short facts with their numbers lined up on the right, and the actions at the bottom. It covers part of the mountain, so it is only as tall as its content. Examples (a hotel, a slope, a visitor, a lift with upgrades and a certificate, and a panel at its maximum height) are in [showcase.html](showcase.html), section *In the game*.

### Anatomy

```
┌──────────────────────────────────┐
│ Dorfbahn                      ✕  │  title bar: dusk, h2 in gold, close button
├──────────────────────────────────┤
│ Drag lift · open                 │  subtitle / status line (optional)
│ Length                     640 m │  fact list
│ Queue                     14 min │
│                                  │
│ Upgrades                         │  section header (h3)
│ ✓ Heated seats            Fitted │  block: upgrades, certificate, list
│                                  │
│ [ Close lift ]  [ Upgrade ]      │  action row
├──────────────────────────────────┤
│ Demolish Dorfbahn? Refund Tl 900 │  confirm strip (only while asking)
│             [Cancel] [Confirm]   │
└──────────────────────────────────┘
```

| Part | Look | Notes |
| --- | --- | --- |
| Title bar | `dusk` fill; title in `h2` (display 26/30, 600) in `gold`; `space-4` padding on the left | The object's name. Long names truncate with an ellipsis; the bar never grows. |
| Close button | `hit-target` (44 × 44), transparent, `snow` glyph at `icon` size, at the right end of the title bar | Escape also closes the panel. |
| Subtitle / status line | `label` (14/20) in `ink-muted` | Optional. Kind and state in one line, for example "Drag lift · open" or "Hotel · 3 stars". |
| Fact list | Key/value rows, see [Tokens and type](#tokens-and-type) | Read-only facts. Not tappable. |
| Section header | `h3` (display 20/24, 600, tracking 0.02em) in `heading` | Starts a group: "Upgrades", "Certificate", "Day plan". |
| Status line | `icon` (24px) + `space-2` + text in `body`; the icon is a check (`valid`), a cross (`invalid`) or a neutral line icon (`ink-muted`) | Never colour alone: the text says the state ("Groomed last night", "Not groomed for 3 days"). |
| Block | A group with its own section header: an upgrade list, a certificate, a list of guests or pistes | Rows inside a block follow the fact-row rules; a row that holds a control follows the control rules. |
| Action row | Buttons `space-2` apart, wrapping to a new line when the panel is narrow | Secondary actions (Move, Demolish) on the left, the primary action last, in `brand`. |
| Confirm strip | `surface-100` band at the bottom of the panel with a 1px `line` top border and `space-4` padding; the question in `body`, then Cancel and Confirm aligned right, `space-2` apart | Shown inline while a destructive or costly action waits for an answer, instead of a pop-up. It sits below the body and never scrolls away. |

### Tokens and type

| Element | Token or style |
| --- | --- |
| Panel | `surface-200` body, `radius-md` corners, `shadow-panel` |
| Body text | `body` (16/24, 400) in `ink` |
| Fact key | `label` (Barlow 14/20) in `ink-muted`, left-aligned |
| Fact value | Barlow 600, 16/24, in `ink`, aligned right, tabular figures |
| Units, footnotes, timestamps | `caption` (13/18) in `ink-muted` |
| Small bars (visitor needs, occupancy) | `sky` track, `brand` fill, `radius-pill`; always with the value as text next to it |
| Piste difficulty | 18px swatch in the `piste-*` colour with a 2px `snow` outline, always with its name ("Red · intermediate") |

Colours come only from the tokens, so the panel follows the Day and Night themes on its own. No panel sets its own background or text colour. In Night the body is the Night `surface-200` (`#12263f`) with the Night `ink`; the title bar stays `dusk` with `gold`.

Values use the HUD formats: `Tl 12,480`, `−Tl 3,200` (with U+2212, not a hyphen), `14 min`, `640 m`, `1,100 p/h`, `−4 °C`.

### Spacing

| Between | Token |
| --- | --- |
| Body padding (all sides) | `space-4` |
| Fact rows | `space-1` |
| Key and value | at least `space-4` |
| Groups (fact list, blocks, action row) | `space-4` |
| Buttons in a row | `space-2` |

### Sizing

- **Width:** 340px reference. On screens narrower than the panel plus its insets and the camera controls, it narrows to the space that is left.
- **Height follows content.** A panel with five facts is short; a lift with its upgrade and certificate blocks is taller. The panel never stretches to fill the screen.
- **Maximum height** is the free space between the top HUD row (with the notification line, when it is on its own row) and the bottom bar (the Build button and the debug read-outs).
- **Past the maximum, only the body scrolls.** The title bar, the close button and the confirm strip never scroll and never shrink. The scrollbar sits inside the body, against its right edge.
- When content changes (a block appears, a confirm strip opens), the top edge stays put and the panel grows or shrinks downward, so the close button never moves.

### Anchoring

- Right screen edge, `space-6` inset.
- Top aligned directly under the top HUD row.
- Clear of the camera controls and the Build button: its maximum height ends above them.

### Touch

- Only controls are tappable, and every control is at least `hit-target` (44 × 44): the close button, buttons, switches, steppers, swatches and fields. A row that holds a control is at least 44px tall.
- Fact rows, status lines and section headers are text. They are not tappable and have no 44px minimum height, which keeps the panel compact.
- Nothing appears on hover. Everything in the panel is visible without it.
- The body scrolls by wheel, by dragging its scrollbar and by touch drag.
- In UI Toolkit, controls use a 48px minimum, not 44: layout snaps to physical pixels at the panel scale and can shave a 44px control to just under `hit-target` at small UI scales. 48 keeps every control at or above 44 at every scale.

### Other panels with the same look

These panels use the same title bar, body, fact rows, section headers and control rules. Only their anchoring differs where noted.

| Panel | Anchoring | Notes |
| --- | --- | --- |
| Lift passes | Keeps its own anchoring: a centred dialog over a scrim | Its buttons, fields and steppers are controls, 44px. |
| Staff | Keeps its left anchoring | Its buttons, fields and steppers are controls, 44px. |
| Milestones | Keeps its left anchoring and full height | Its rows follow the compact fact rows; every control, such as the Claim buttons, is 44px (not every row). |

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
- Components: buttons, build tile, placement Confirm/Cancel bar (sketched in the showcase, not yet specified). The HUD pills are specified in [HUD](#hud), the title-bar panel in [Details panel](#details-panel).
