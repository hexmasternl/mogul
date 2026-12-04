# visitor-character-animation Specification

## Purpose

Defines what visitors can be seen doing: the poses and animations every character has, how their gear follows the pose, how riders fit lift carriers, and how thousands of animated visitors are drawn within the frame budget.

## Requirements

### Requirement: Village poses

Every character SHALL be able to show four poses off the snow: **standing while holding gear** and **walking while carrying gear** (skis and poles on the shoulder, or the board under the arm), and **resting standing** and **resting sitting**, both without gear.

#### Scenario: Every village pose for every character
- **WHEN** each of the 20 characters is shown in each village pose
- **THEN** the pose plays with the right gear and no body part or gear passes through another

#### Scenario: No gear while resting
- **WHEN** a skier is shown resting, standing or sitting
- **THEN** no skis, poles or board are drawn on the character

### Requirement: Snow and lift poses

Every character SHALL be able to show these poses with the gear on the feet: **ready on snow** (snowboarders with the front foot strapped in), **riding a Button lift** (holding the pole, disc between the legs), **riding a T-bar** (bar behind the thighs), **sitting on a chairlift** (gear hanging, snowboarders with the board on the front foot), and **skiing or boarding** straight, turning left and turning right.

#### Scenario: Every snow pose for every character
- **WHEN** each of the 20 characters is shown in each snow and lift pose
- **THEN** the pose plays with the gear on the feet and no body part or gear passes through another

### Requirement: Looping

Standing, ready and sitting poses SHALL loop with small idle movement. Walking and skiing or boarding poses MUST loop seamlessly, with no jump where the loop restarts.

#### Scenario: Walk loop
- **WHEN** a visitor walks for several loops of the walk animation
- **THEN** no jump is visible where the loop restarts

### Requirement: Gear matches the sport

In every pose that shows gear, a skier MUST show skis and poles and a snowboarder MUST show a board, in the position the pose requires. A snowboarder MUST NOT show poles in any pose.

#### Scenario: Carrying a board
- **WHEN** a snowboarder is shown walking with gear
- **THEN** the board is held under one arm and moves with the walk

### Requirement: Turning blend

A visitor skiing or boarding SHALL lean into a turn by an amount the game sets between full left, straight and full right, and the change MUST be smooth when the amount changes from frame to frame.

#### Scenario: Gentle right turn
- **WHEN** a skier's turn amount is set halfway to the right
- **THEN** the skier is drawn leaning partway into a right turn, between the straight and the full right pose

### Requirement: Riders fit lift carriers

A visitor sitting on a chairlift SHALL be placed by the place's sitting point, with the seat under them, the back against the backrest and the gear hanging below the footrest, without passing through the chair, the bar or the riders beside them. A visitor riding a tow lift SHALL be placed so their hands hold the carrier and the disc or bar is at the carrier's ridden height of 0.6 to 0.9 m, with their gear on the snow.

#### Scenario: Full Quad chair
- **WHEN** four visitors of different heights sit on a Quad chair with the bar down
- **THEN** each sits on their place with no clipping into the chair, the bar or each other

#### Scenario: T-bar riders
- **WHEN** two visitors ride one T-bar carrier
- **THEN** the bar is behind both riders' thighs, each holds the centre pole, and both have their skis or board on the snow

### Requirement: Independent animation per visitor

Each visitor SHALL have its own pose and animation time, so that visitors in the same pose do not move in step. Changing pose MUST blend over a short time (0.15 to 0.3 s) instead of snapping.

#### Scenario: A queue of visitors
- **WHEN** 30 visitors stand ready in a row in the same pose
- **THEN** their idle movements are not in sync

#### Scenario: Pose change
- **WHEN** a visitor at the top of a lift changes from riding to skiing
- **THEN** the body moves from the one pose to the other over 0.15 to 0.3 s with no visible jump

### Requirement: Drawing budget

Visitors SHALL be drawn without a scene object per visitor. With 3,000 animated visitors in view at mixed levels of detail, drawing them MUST take at most 1.5 ms of CPU and 1.5 ms of GPU time per frame on the Medium quality tier, leaving room for lift carriers in the 2 ms visitor and carrier budget.

#### Scenario: Crowded resort
- **WHEN** 3,000 visitors in mixed poses are in view on the Medium quality tier
- **THEN** drawing them takes at most 1.5 ms of CPU and 1.5 ms of GPU per frame
