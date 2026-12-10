## ADDED Requirements

### Requirement: Lift upgrade nodes

A node SHALL be able to unlock lift upgrade ids from the lift upgrade catalogue, in the same `unlocks` list as catalogue items. The tree check MUST treat every lift upgrade id like a catalogue item: each MUST be unlocked by exactly one node or be in the start set. The shipped tree MUST hold these nodes (costs are tunable):

| Node id | Branch | Unlocks | Needs | Cost |
| --- | --- | --- | --- | --- |
| `research.lifts.extra-carriers` | Lifts | `upgrade.lift.extra-carriers` | – | 1.5 months |
| `research.lifts.weather-covers` | Lifts | `upgrade.lift.weather-covers` | `lifts.detachable-quad` | 2 months |
| `research.lifts.heated-seats` | Lifts | `upgrade.lift.heated-seats` | `lifts.weather-covers` | 2 months |
| `research.operations.stronger-drive` | Operations | `upgrade.lift.stronger-drive` | `operations.lift-maintenance` | 2 months |
| `research.operations.heavy-duty-sheaves` | Operations | `upgrade.lift.heavy-duty-sheaves` | `operations.lift-maintenance` | 1.5 months |

#### Scenario: Upgrade unlocked by invention
- **GIVEN** a game in which Extra carriers is locked
- **WHEN** `research.lifts.extra-carriers` is invented
- **THEN** Extra carriers can be bought for a T-bar

#### Scenario: Unreachable upgrade reported
- **WHEN** a test tree has no node that unlocks `upgrade.lift.heated-seats`
- **THEN** the tree check reports that the upgrade is not reachable

#### Scenario: Older save with a covered detachable
- **WHEN** a save without research data for these nodes holds a detachable with covers
- **THEN** it loads with `research.lifts.weather-covers` invented
