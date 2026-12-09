## MODIFIED Requirements

### Requirement: Terrain editor in the build menu

The build menu SHALL have a **Slopes** entry that starts the terrain editor. While the editor runs it MUST show an options bar with its options. It MUST also show a **Close** button that ends the editor and brings the Build button back.

#### Scenario: Open the terrain editor
- **WHEN** the player opens the build menu and chooses Slopes
- **THEN** the build menu closes, the Build button is hidden and the terrain editor shows its options bar with Draw slope, Flatten surface, Clear trees and Plant trees and a Close button

#### Scenario: Close the terrain editor
- **WHEN** the player chooses Close in the terrain editor
- **THEN** the editor ends, no mask or preview stays on the ground, and the Build button is shown again

### Requirement: Flatten surface option

The options bar SHALL offer **Draw slope**, **Flatten surface**, **Clear trees** and **Plant trees**, in that order, each with an icon and its text label, and a hit target of at least 44×44 reference pixels. Draw slope MUST be selected when the editor opens. Choosing another option MUST end the current option's preview without changing anything. The selected option MUST be marked by more than colour alone.

#### Scenario: Draw slope selected on open
- **WHEN** the terrain editor opens
- **THEN** Draw slope is shown selected, with its label, and the start zone preview is shown on the ground

#### Scenario: Flatten surface selected on open
- **WHEN** the player has placed a start zone and then chooses Flatten surface
- **THEN** Flatten surface is shown selected, the slope preview disappears, nothing is built or charged, and the flatten mask is shown on the ground

#### Scenario: Switch from a pinned clearing to planting
- **WHEN** the player has pinned a Clear trees mask and then chooses Plant trees
- **THEN** Plant trees is shown selected, the clearing preview disappears, no tree is removed, nothing is charged, and the planting mask follows the pointer
