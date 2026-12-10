## ADDED Requirements

### Requirement: Crossings are found while drawing

While the walkway tool, the slope creator or the road tool shows a preview, every place where the preview crosses a built slope, walkway or road SHALL get a crossing marker that moves with the preview. A walkway and a slope MUST offer Footbridge (default) or Walkway tunnel; a slope and a road MUST offer Ski bridge (default) or Ski tunnel; a new slope and a built slope MUST offer At grade (default) or Ski bridge.

#### Scenario: Walkway over a slope
- **WHEN** the player draws a walkway across a built blue slope
- **THEN** the preview shows a crossing marker where they meet, set to Footbridge

#### Scenario: Slope across a road
- **GIVEN** a built road
- **WHEN** the player draws a slope whose strip crosses the road
- **THEN** the preview shows a crossing marker set to Ski bridge

#### Scenario: Slope across a slope
- **WHEN** the player draws a slope across a built slope
- **THEN** the preview shows a crossing marker set to At grade

### Requirement: Which way goes on top

A Footbridge SHALL carry the walkway over the slope, a Walkway tunnel MUST take the walkway under the slope, a Ski bridge MUST carry the slope over the road or the built slope, and a Ski tunnel MUST take the slope under the road. On a Ski bridge between two slopes, the slope being drawn MUST be the upper one.

#### Scenario: Ski bridge over a slope
- **GIVEN** a built red slope
- **WHEN** the player draws a blue slope across it and chooses Ski bridge
- **THEN** the blue slope passes over the red slope on the bridge

### Requirement: Choosing the crossing type

A click or a tap on a crossing marker SHALL select it and show its types as on-screen buttons of at least 44 × 44 reference pixels in the step bar, with the selected type highlighted and the price of each type. Choosing a type MUST update the preview, its look and the price at once. Nothing MAY depend on hover, right-click or a keyboard shortcut.

#### Scenario: Switch to a tunnel
- **GIVEN** a walkway preview with a Footbridge crossing
- **WHEN** the player taps the marker and then Walkway tunnel
- **THEN** the crossing shows as a tunnel and the quoted price changes to include the tunnel's price

### Requirement: Crossing limits

A crossing SHALL be valid only when the two ways meet at an angle of 45° or more, measured between their centre lines, and its span is 60 m or less. The span MUST be the length of the upper way that passes over the lower way's outline, plus 4 m. An invalid crossing MUST be marked with a text reason and MUST disable Confirm. An At grade crossing has no span and no angle limit.

#### Scenario: Too shallow
- **WHEN** a walkway crosses a slope at 30°
- **THEN** the crossing is invalid with the reason "Cross the slope more squarely" and Confirm is disabled

#### Scenario: Too long
- **WHEN** a walkway crosses a 70 m wide slope at right angles
- **THEN** the crossing's span is 74 m, it is invalid with the reason "Too long for a crossing" and Confirm is disabled

#### Scenario: Valid footbridge
- **WHEN** a walkway crosses a 30 m wide slope at right angles
- **THEN** the crossing is valid with a span of 34 m

### Requirement: Crossing prices

Each Footbridge, Walkway tunnel, Ski bridge and Ski tunnel SHALL cost its span in whole metres times its type's price per metre of span from the price list, shown as its own part in the tool's cost panel and charged with the build on Confirm. An At grade crossing MUST cost nothing. Every built crossing MUST have a running cost per game hour from the price list.

#### Scenario: Footbridge price
- **WHEN** a walkway preview holds a Footbridge with a 34 m span at Tl 1,500 per metre
- **THEN** the cost panel shows a crossing part of Tl 51,000

### Requirement: Crossings separate the ways

On a crossing other than At grade, visitors on the upper way and visitors on the lower way SHALL pass each other without meeting: walkers MUST NOT step onto the slope at a Footbridge or Walkway tunnel, and skiers on a Ski bridge or in a Ski tunnel MUST NOT stop for road traffic. A crossing MUST NOT change the ground, the colour of any slope or the length of any way.

#### Scenario: Walkers over a busy slope
- **GIVEN** a walkway with a Footbridge over a slope with 40 skiers on it
- **WHEN** visitors walk along the walkway
- **THEN** they cross on the footbridge and none of them is placed on the slope

#### Scenario: Colour unchanged
- **WHEN** a blue slope is built with a Ski bridge over a road
- **THEN** the slope is still blue and the ground under it is unchanged

### Requirement: At-grade slope crossings warn

When a slope preview crosses a built slope At grade, the step bar SHALL show the warning "Slopes cross: skiers from both meet here" without disabling Confirm. Choosing Ski bridge for that crossing MUST remove the warning.

#### Scenario: Warning then bridge
- **WHEN** the player draws a slope across another and leaves the crossing At grade
- **THEN** the step bar shows the warning and Confirm stays enabled
- **WHEN** the player switches the crossing to Ski bridge
- **THEN** the warning is gone

### Requirement: Crossings look like bridges and tunnels

Built crossings SHALL be shown as models in the design system's palette sized to their span: a Footbridge as a light bridge with railings and ramps over the slope, a Walkway tunnel and a Ski tunnel as a short underpass with a portal on each side of the upper way, and a Ski bridge as a snow-covered deck with side boards carrying the slope over the lower way. Visitors on the upper way MUST be drawn on the bridge or the upper surface, and visitors in a tunnel MUST be hidden between the portals.

#### Scenario: Built footbridge
- **WHEN** a walkway with a Footbridge is built
- **THEN** a bridge with railings spans the slope where the marker was, and walkers are drawn crossing on it

### Requirement: Crossing details

A click or a tap on a built crossing, with no build tool active, SHALL select it and open the details panel with its type, span, the two ways it joins (by name), its build date and its running cost per game hour. The panel MUST follow the structure-details touch rules.

#### Scenario: Inspect a ski bridge
- **WHEN** the player taps a Ski bridge carrying the Kälberhang over the village road
- **THEN** the panel shows "Ski bridge", its span, "Kälberhang over Village road", its build date and its running cost

### Requirement: Crossings are saved

Saving SHALL store every crossing (type, position, span and the two ways it joins), and loading MUST restore them with their look. Saves from before this change MUST load with no crossings.

#### Scenario: Round trip
- **WHEN** the player builds a walkway with a Walkway tunnel, saves and loads
- **THEN** the walkway and its tunnel are back
