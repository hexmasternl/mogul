# research-tree-view Specification

## Purpose

TBD - created by archiving change game-research-tree. Update Purpose after archive.

## Requirements

### Requirement: Tree view in the Research panel

The Research panel SHALL show the research tree as a graph: one labelled lane per branch, in branch order, and one node box per node, with a line from each prerequisite to the node that needs it. A node MUST appear to the right of all of its prerequisites.

#### Scenario: Open the tree
- **WHEN** the player opens the Research panel
- **THEN** the tree shows five labelled lanes, Lifts, Pistes & Snow, Hospitality, Infrastructure and Operations, with every node in its branch's lane

#### Scenario: Prerequisite lines
- **WHEN** the tree is shown
- **THEN** a line runs from the Triple chair node to the Quad chair node, and the Quad chair node is to the right of the Triple chair node

### Requirement: Node display

Each node box SHALL show the node's name, an icon for its kind, its state, and its research cost or, while in progress, its progress. The state MUST be shown by an icon and a short text (Locked, Available, Queued, In progress, Invented, Coming soon), not by colour alone, and MUST be readable in the day and night themes.

#### Scenario: Coming soon node
- **WHEN** the tree is shown
- **THEN** the Grooming basics node reads "Coming soon"

#### Scenario: State without colour
- **WHEN** the tree is shown in greyscale
- **THEN** every node's state can still be told from its icon and text

### Requirement: Pan and zoom

The player SHALL be able to pan the tree by dragging with the mouse or one finger, and zoom it with the scroll wheel or a two-finger pinch. On-screen buttons MUST also pan (arrows), zoom in (+), zoom out (−) and frame the whole tree (Fit). The view MUST keep part of the tree visible at all times, and at the smallest zoom every node box MUST still be at least 44×44 reference pixels.

#### Scenario: Pinch to zoom
- **WHEN** the player pinches outwards with two fingers on the tree
- **THEN** the tree zooms in around the pinch centre

#### Scenario: Zoom without gestures
- **WHEN** the player taps the + button
- **THEN** the tree zooms in one step

#### Scenario: Fit
- **WHEN** the player taps Fit
- **THEN** the whole tree is framed in the view at a zoom no smaller than the smallest zoom

#### Scenario: Smallest zoom keeps hit targets
- **WHEN** the tree is zoomed out as far as it goes
- **THEN** every node box is at least 44×44 reference pixels

### Requirement: Selecting a node opens its details

Clicking or tapping a node SHALL select it and open its details card in the panel, showing the description, the prerequisites with their states, what it unlocks or the effect it applies, its cost and, when it can be researched, the estimated finish date and the Research and Queue actions. A drag that pans the tree MUST NOT select a node. Nothing in the tree MUST depend on hover or right-click.

#### Scenario: Tap a locked node
- **WHEN** the player taps the Quad chair node in a new game
- **THEN** its details card opens, lists Triple chair as a missing prerequisite, and shows no Research action

#### Scenario: Research from the card
- **WHEN** the player taps the Triple chair node in a new game and chooses Research
- **THEN** the Triple chair becomes the active project and its node reads "In progress"

#### Scenario: Drag does not select
- **WHEN** the player drags the tree starting on a node
- **THEN** the tree pans and no details card opens

### Requirement: Keyboard reaches the tree

Focus navigation SHALL move between nodes and the on-screen buttons; the submit action MUST open the focused node's details card and the cancel action MUST close an open card.

#### Scenario: Enter opens a node
- **WHEN** the Triple chair node has focus and the player presses Enter
- **THEN** the Triple chair details card opens

#### Scenario: Escape closes the card
- **WHEN** a details card is open and the player presses Escape
- **THEN** the card closes and focus returns to its node
