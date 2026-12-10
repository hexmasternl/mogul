## ADDED Requirements

### Requirement: Glades are not smoothed

Building a glade SHALL NOT change the ground inside its outline, and its price MUST have no smoothing part.

#### Scenario: Glade keeps the ground
- **WHEN** a glade is built over ground with a 1.5 m hump inside its outline
- **THEN** the ground is unchanged and the price has no smoothing part

## MODIFIED Requirements

### Requirement: Building clears the slope

Building a slope SHALL remove every tree, boulder and rock outcrop whose base lies inside the slope's outline (the strip and both zones' overlap with it). For a glade slope, only the trees the glade thinning removes are taken (see glade-slopes); boulders and rock outcrops inside the outline are still removed. Planted trees count as trees. The counts removed MUST equal the counts priced in the preview.

#### Scenario: Forest cleared
- **WHEN** the player builds a slope through forest priced for 120 trees
- **THEN** exactly those 120 trees are gone and trees outside the outline remain

#### Scenario: Glade thinned
- **WHEN** the player builds a glade priced for 190 trees removed and 110 kept
- **THEN** exactly those 190 trees are gone and the 110 kept trees still stand inside the outline

### Requirement: Building smooths bumpy ground only

Building a slope that is not a glade SHALL smooth the ground inside the outline only where it is bumpy: where it differs from a smoothed surface by more than 0.5 m. No point MUST change by more than 2 m, the edge of the outline MUST blend into the untouched ground with no step, and the slope's colour MUST be the same after smoothing as in the preview. Where no point is bumpy, the ground MUST NOT change and no smoothing is charged.

#### Scenario: Smooth meadow
- **WHEN** a slope is built on a meadow with no bumps over 0.5 m
- **THEN** the ground is unchanged and the price has no smoothing part

#### Scenario: Bumpy ground
- **WHEN** a slope is built over ground with a 1.5 m hump inside its outline
- **THEN** the hump is lowered, no point moves more than 2 m and the edges show no step

### Requirement: Slopes are saved

Saving SHALL store every slope (centre line points, width, zones, colour and whether it is a glade) and every zone, and loading MUST restore them with their lift connections and their look. Saves from before slopes existed MUST load with no slopes, and saves from before glades existed MUST load with every slope as a normal slope.

#### Scenario: Round trip
- **WHEN** the player builds two slopes sharing a zone, saves and loads
- **THEN** both slopes, the shared zone and their lift connections are back

#### Scenario: Glade round trip
- **WHEN** the player builds a glade, saves and loads
- **THEN** the slope is still a glade, drawn as one, with the same trees kept
