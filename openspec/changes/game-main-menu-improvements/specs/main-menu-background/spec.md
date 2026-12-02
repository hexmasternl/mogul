## Purpose

The layered alpine scene behind the main menu: its layers and art rules, the depth motion that makes it read as 3D, how it covers every window shape, its Day and Night variants, and its performance budget.

## ADDED Requirements

### Requirement: Layered vector scene

The main menu background SHALL be a stack of at least six full-screen vector (SVG) layers drawn back to front: sky, distant range, hero peak, mid ridge with forest, village and lift line, and foreground snow with pines. Optional layers (such as clouds) MAY sit between them. Layers above the sky MUST be transparent outside their shapes.

#### Scenario: Layers drawn in depth order
- **WHEN** the main menu is shown
- **THEN** the sky is drawn first, each nearer layer is drawn over the layers behind it, and the foreground snow is the last background layer under the menu

#### Scenario: Sharp at high resolution
- **WHEN** the main menu is shown at 3840×2160
- **THEN** layer edges are drawn crisply, with no visible pixelation or blurring from upscaling

### Requirement: Art follows the design system

Background art SHALL use the design-system palette and art direction: snow as a white-to-`sky` gradient with blue shade on north faces, `dusk` for deep shade, and golden-hour `gold` and `ember` light on the peaks. It MUST contain no text, logos or real-world brand marks, and MUST NOT use pure white snow without shading.

#### Scenario: Palette review
- **WHEN** the colours used in the layer files are listed
- **THEN** each is a design-system colour token value or a tint, shade or gradient stop between two token values

### Requirement: Depth motion

Each layer SHALL drift continuously and slowly by an amount proportional to its nearness: the sky moves least or not at all, and the foreground moves most. The largest displacement of any layer MUST stay within 2% of the screen width, and one motion cycle MUST take at least 20 seconds.

#### Scenario: Nearer layers move more
- **WHEN** the main menu has been shown for several seconds with no input
- **THEN** every layer has moved, and each layer's displacement is greater than or equal to that of every layer behind it

#### Scenario: Motion stays subtle
- **WHEN** layer positions are sampled over a full motion cycle at 1920×1080
- **THEN** no layer moves more than 38 pixels from its rest position and no layer moves faster than 12 pixels per second

### Requirement: Pointer parallax on desktop

With a mouse, the layers SHALL also shift slightly toward the opposite side of the pointer's position, again in proportion to nearness, easing smoothly to the new offset. Touch input MUST NOT move the layers, and the menu MUST work fully without this effect.

#### Scenario: Mouse moves to the right
- **WHEN** the player moves the mouse from the centre of the screen to its right edge
- **THEN** the layers ease toward the left within about half a second, nearer layers by more than distant ones

#### Scenario: Touch does not move the scene
- **WHEN** the player taps or drags a finger anywhere on the main menu
- **THEN** layer positions follow only the ambient drift

#### Scenario: Pointer leaves the window
- **WHEN** the mouse pointer leaves the game window
- **THEN** the pointer offset eases back to zero

### Requirement: Full coverage of every window shape

The background SHALL fill the whole screen at every supported resolution (1280×720 to 3840×2160) and aspect ratio (4:3 to 21:9), including at the extremes of motion. The bottom of the foreground layer and the top of the sky MUST never show an empty edge or the clear colour.

#### Scenario: Ultrawide window
- **WHEN** the window is 3440×1440 and the layers are at their largest displacement
- **THEN** no part of the screen shows anything other than background art or UI

#### Scenario: Window resized while the menu is shown
- **WHEN** the player resizes the window from 16:9 to 4:3
- **THEN** the background re-fits within the same frame, with no gap at any edge and the hero peak still visible

### Requirement: Day and Night variants

The background SHALL have a Day variant (golden-hour afternoon) and a Night variant (night skiing: dark sky, lit pistes and village lights), and SHALL show the variant that matches the active UI theme. When the theme changes, the background MUST cross-fade to the other variant in under one second, with no blank frame.

#### Scenario: Night theme at start-up
- **WHEN** the game starts with the Night theme saved in settings
- **THEN** the main menu shows the Night variant from the first frame

#### Scenario: Theme switched from Settings
- **WHEN** the player switches the theme from Day to Night in the settings panel over the main menu
- **THEN** the background cross-fades to the Night variant in under one second, and the scene is fully drawn throughout

### Requirement: Background is decorative only

The background SHALL never take focus, receive clicks or taps, or block input to the menu, and MUST NOT carry information the player needs.

#### Scenario: Click on the scene
- **WHEN** the player clicks or taps the background outside the menu
- **THEN** nothing happens and keyboard focus stays where it was

### Requirement: Performance budget

The background SHALL be drawn and animated within the 1 ms per-frame UI budget on the reference laptop (integrated graphics, 1080p, Medium), and MUST stop animating while the game window is minimised or the main menu scene is unloaded.

#### Scenario: Frame cost on the reference laptop
- **WHEN** the main menu runs for 60 seconds on the reference hardware at 1920×1080
- **THEN** the profiler shows the background's update and draw cost averaging under 1 ms per frame

#### Scenario: Leaving the menu
- **WHEN** the player chooses New game and the Game scene loads
- **THEN** no background layer is updated or drawn any more
