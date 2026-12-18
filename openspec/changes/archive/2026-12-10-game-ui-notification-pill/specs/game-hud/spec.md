## MODIFIED Requirements

### Requirement: HUD fits every supported window shape

HUD elements SHALL stay fully visible and MUST NOT overlap each other at any window size from 1280×720 to 3840×2160 and any aspect ratio from 4:3 to 21:9, at every UI scale the settings allow. The notification pill counts as a HUD element once it has appeared. It MUST shrink to fit the space between the money pill and the Resort pill rather than overlap them.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the money pill, notification pill, Resort, Time, weather and visitors pills and the Build button are all fully visible and none of their bounds intersect

#### Scenario: Wide window
- **WHEN** the window is 2560×1080 (21:9) and the notification pill is shown
- **THEN** the notification pill stretches across the space between the money pill and the Resort pill, keeping a `space-4` gap to each
