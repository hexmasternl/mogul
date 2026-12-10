## MODIFIED Requirements

### Requirement: Node states

Each node SHALL have exactly one state, derived from the research progress: **Invented** when it has been invented; **Coming soon** when it is planned; **On** when it is switched on; **Off** when every prerequisite is invented and it is not switched on; **Locked** otherwise. A node is **available** when it is On or Off. The states are used by the simulation and the Research panel list; the tree itself is not shown to the player.

#### Scenario: Available after its prerequisite
- **GIVEN** a game where `research.lifts.triple-chair` is invented
- **WHEN** the state of `research.lifts.quad-chair` is read
- **THEN** it is Off, and so available

#### Scenario: Locked without its prerequisite
- **WHEN** the state of `research.lifts.quad-chair` is read in a new game
- **THEN** it is Locked

#### Scenario: Switched on
- **GIVEN** a new game where the player switched on `research.lifts.triple-chair`
- **WHEN** its state is read
- **THEN** it is On

### Requirement: Planned nodes

A planned node SHALL be part of the tree, but MUST NOT be shown in the Research panel, MUST NOT be switchable on, and MUST NOT count as invented for any other node's prerequisites.

#### Scenario: Planned node cannot be started
- **WHEN** the player tries to switch on `research.snow.grooming-basics`
- **THEN** the request is refused and it is not listed in the Research panel

### Requirement: Older saves get research data

When any save is loaded, every node that is not planned and unlocks a catalogue item built in that save SHALL count as invented. A save written before research data existed SHALL also load with the start set available and no node switched on. Every built structure MUST be restored and keep working, whatever the lock state of its type.

#### Scenario: Old save with a detachable
- **GIVEN** a save without research data that holds a built Detachable Six and a Button lift
- **WHEN** it is loaded
- **THEN** both lifts are restored and run, `research.lifts.detachable-six` is Invented, and the Detachable Six can be built again

#### Scenario: Old save keeps locks for unbuilt types
- **GIVEN** a save without research data that holds only Button lifts and Regular apartments
- **WHEN** it is loaded
- **THEN** the T-bar and the Double chairlift can be built, and the Triple chairlift and every hotel are locked

#### Scenario: Save with a gondola built before gondolas were gated
- **GIVEN** a save with research data in which `research.lifts.gondola` is not invented and a Gondola 8 is built
- **WHEN** it is loaded
- **THEN** the gondola is restored and runs, `research.lifts.gondola` is Invented, and Gondola 8 and Gondola 10 can be built

#### Scenario: Switched-on node invented by a built item
- **GIVEN** a save in which `research.lifts.gondola` is switched on and not invented, and a Gondola 8 is built
- **WHEN** it is loaded
- **THEN** `research.lifts.gondola` is Invented and no longer switched on

### Requirement: Removed node ids in saves

A save SHALL load when it names a node id that the tree no longer holds, such as `research.lifts.tbar`. Such an id MUST be ignored wherever it appears (invented, switched on, active, queued or with saved points): it raises no error, unlocks nothing, applies no effect, is not switched on, and is not written back on the next save. Its saved points are dropped.

#### Scenario: Invented T-bar node in a save
- **GIVEN** a save that lists `research.lifts.tbar` and `research.hospitality.hotels` as invented
- **WHEN** it is loaded
- **THEN** it loads without an error, `research.hospitality.hotels` is Invented, the T-bar can be built, and the next save does not list `research.lifts.tbar`

#### Scenario: Active T-bar node in a save
- **GIVEN** an older save whose active project is `research.lifts.tbar` with 30 points and whose queue holds `research.hospitality.hotels`
- **WHEN** it is loaded
- **THEN** it loads without an error, `research.lifts.tbar` is not switched on and not written back, and `research.hospitality.hotels` is switched on

## ADDED Requirements

### Requirement: Prerequisites gate switching on

A node SHALL be switchable on only when it is not planned, not invented, and every prerequisite is invented. A request that breaks this rule MUST be refused and change nothing. A switched-on node never loses its prerequisites, because invented nodes stay invented.

#### Scenario: Refuse a node with a missing prerequisite
- **WHEN** the player tries to switch on `research.lifts.quad-chair` in a new game
- **THEN** the request is refused and no node is switched on

#### Scenario: Switch on after the prerequisite
- **GIVEN** `research.lifts.triple-chair` is invented
- **WHEN** the player switches on `research.lifts.quad-chair`
- **THEN** it is On

## REMOVED Requirements

### Requirement: Prerequisites gate starting and queueing

**Reason**: There is no active project or queue to start or queue into; projects are switched on or off.
**Migration**: See "Prerequisites gate switching on". Queueing behind an unfinished prerequisite is no longer possible: a project appears and can be switched on once its prerequisites are invented.
