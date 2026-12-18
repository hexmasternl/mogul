## MODIFIED Requirements

### Requirement: Speed control group on the HUD

The HUD SHALL show a speed control group in the top-left corner, directly below the money pill and left-aligned with it, with five buttons from left to right: Pause, Play, Fast, Faster and Fastest. Each button MUST show only an icon, with no visible text, at the same icon size on every button. Each button MUST have the accessible label of its speed, and a hit target of at least 44×44 reference pixels, with `space-2` between buttons.

#### Scenario: Group layout
- **WHEN** the HUD is shown at 1920×1080
- **THEN** the speed control group lies directly below the money pill, left-aligned with it, and shows Pause, Play, Fast, Faster and Fastest from left to right, each at least 44×44 reference pixels

#### Scenario: Icons only
- **WHEN** the HUD is shown with the default speed factors and the player selects each speed in turn
- **THEN** no speed button shows any visible text such as `15×`, `60×`, `120×` or `300×`, selected or not, and the icons of Play, Fast, Faster and Fastest have the same size as the Pause icon

#### Scenario: Accessible label names the speed
- **WHEN** the HUD is shown and Fast is not selected
- **THEN** the Fast button's accessible label starts with "Fast"

### Requirement: HUD still fits with the speed control group

With the five-button speed control group, every HUD element SHALL stay fully visible and MUST NOT overlap any other element, at every window size from 1280×720 to 3840×2160, every aspect ratio from 4:3 to 21:9 and every UI scale the settings allow.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the speed control group, the money pill, the Resort, time, weather and visitors pills, the notification bar and the Build button are all fully visible and none of their bounds intersect

## REMOVED Requirements

### Requirement: Speed buttons show their factor

**Reason**: The visible factor text (`15×`, `60×`, `120×`, `300×`) made the speed buttons busy and told the player little; the icons and their order already show which speed is faster (issue #128).

**Migration**: The speed buttons show only their icon (see "Speed control group on the HUD"). The factor stays available in words in each running speed's accessible label, and the factors themselves are unchanged ("Five game speeds").
