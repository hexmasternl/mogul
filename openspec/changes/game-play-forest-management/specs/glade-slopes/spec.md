## Purpose

Glade slopes are slopes cut through forest by thinning it rather than clearing it, so advanced and expert visitors ski between the trees. This capability covers the Glade option, the thinning rules, who skis glades and how they look.

## ADDED Requirements

### Requirement: Glade switch

In step 3 of Draw slope the step bar SHALL show a **Glade** switch with a text label and a hit target of at least 44×44 reference pixels, off by default. Its state MUST be shown by more than colour alone. When less than 30% of the slope's outline area lies within 5 m of a standing tree, the switch MUST be off and disabled with the reason "Not enough forest for a glade". Changing the slope so that it falls below 30% MUST turn a glade back into a normal slope and show the reason.

#### Scenario: Glade through forest
- **WHEN** the player shapes a slope whose outline is 70% forest and taps Glade
- **THEN** the switch shows on, the preview shows the trees that stay and the price updates

#### Scenario: Open meadow
- **WHEN** the player shapes a slope over open meadow
- **THEN** the Glade switch is disabled with "Not enough forest for a glade"

### Requirement: Glade thinning

A glade SHALL remove every tree in a 6 m wide lane along its centre line and both zones, and elsewhere inside the outline keep trees so that no two kept trees stand closer than 10 m to each other, removing the rest. The choice of which trees stay MUST be the same every time for the same slope and forest. The preview MUST mark removed trees with a cross and show kept trees normally.

#### Scenario: Spacing
- **WHEN** a glade is built through dense forest
- **THEN** no tree stands within 3 m of its centre line, no tree stands inside its zones, and every pair of trees left inside the outline is at least 10 m apart

#### Scenario: Same thinning
- **WHEN** the same glade is previewed twice on the same forest
- **THEN** both previews keep exactly the same trees

### Requirement: Glade colour comes from steepness

A glade's colour SHALL be derived from its steepness exactly like any other slope's. Being a glade MUST NOT change its colour.

#### Scenario: Blue glade
- **WHEN** a glade's steepest 30 m stretch is blue steepness
- **THEN** the glade is a blue slope

### Requirement: Only advanced and expert visitors ski glades

A visitor SHALL choose a glade only when their skill level is Advanced or Expert and the glade's colour is one they can ski. Both levels MUST weigh a glade they can ski as enjoyed. Visitors of lower levels MUST NOT choose a glade, and routing for them MUST treat a glade as not skiable, so the way down they are given never uses one.

#### Scenario: Intermediate skips a glade
- **WHEN** an intermediate visitor stands at a zone whose slopes are a blue glade and a red normal slope
- **THEN** they take the red slope

#### Scenario: Expert enjoys a glade
- **WHEN** an expert visitor stands at a zone whose slopes are a blue glade and a blue normal slope
- **THEN** the glade is weighed as enjoyed and the normal blue slope is not

### Requirement: Glades look different

A built glade SHALL be drawn in its colour with a dotted edge and a tree mark at its start zone, so it can be told from a normal slope without relying on colour. Kept trees stand on the slope as normal trees.

#### Scenario: Seen from the overview
- **WHEN** a blue glade and a blue normal slope are viewed side by side
- **THEN** the glade shows a dotted edge and a tree mark, the normal slope does not
