## ADDED Requirements

### Requirement: Freestyle poses

Every character SHALL be able to show these poses with the gear on the feet: **in the air** off a kicker (snowboarders with a grab of the board, skiers with a tuck), **sliding** a box or rail (snowboarders with the board across the feature, skiers with the skis across it), **landing**, and the **halfpipe hit**: riding up a wall, turning in the air and riding down again. The jump and halfpipe poses MUST follow the visitor's flight path, so the character leaves the lip of the kicker or the top of the wall and lands on the snow below.

#### Scenario: Every freestyle pose for every character
- **WHEN** each of the 20 characters is shown in each freestyle pose
- **THEN** the pose plays with the gear on the feet and no body part or gear passes through another

#### Scenario: Jump follows the kicker
- **WHEN** a visitor uses a Kicker M
- **THEN** the character leaves the snow at the kicker's lip, shows the in-the-air pose, lands on the slope below and returns to the riding pose

#### Scenario: Snowboarders have no poles in the park
- **WHEN** a snowboarder slides a rail
- **THEN** no poles are drawn
