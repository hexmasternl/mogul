## ADDED Requirements

### Requirement: Gliding through slope zones

A visitor who gets off a lift whose exit lies in a slope's start zone SHALL glide on skis or board from the exit to that slope's official start point before skiing the slope. A visitor who reaches a slope's official end point and goes on to a lift whose entrance lies in the end zone MUST glide from there to the lift's queue entrance and join the queue. Gliding visitors MUST be drawn skiing or boarding, not walking.

#### Scenario: Off the lift and onto the piste
- **GIVEN** a T-bar whose top exit lies 25 m from the official start point of a blue slope in the same start zone
- **WHEN** an intermediate skier gets off the T-bar and chooses that slope
- **THEN** they glide the 25 m to the official start point, drawn skiing, and then ski the slope

#### Scenario: Off the piste and into the queue
- **GIVEN** a slope whose end zone contains a T-bar's base-station entrance
- **WHEN** a skier reaches the slope's official end point and chooses that T-bar
- **THEN** they glide through the end zone to the T-bar's queue entrance and join the queue there

## MODIFIED Requirements

### Requirement: Ride, ski down, ride again

At a lift, visitors SHALL join its queue, board in turn and ride to the end station. At the end station they MUST choose one of the slopes that start in the connected start zone, glide to its official start point and ski it down to its official end point. From there they glide through the end zone to the queue of a connected lift, or continue on a connected slope, and repeat until they head home.

#### Scenario: A simple loop
- **GIVEN** a tow lift with one slope from its end station back to its base station
- **WHEN** a visitor reaches the lift
- **THEN** they queue, ride up, glide to the slope's start, ski the slope down, glide to the queue and queue for the lift again

#### Scenario: Choosing among slopes
- **GIVEN** a lift whose end station connects to two slopes, both at the visitor's level
- **WHEN** many visitors leave the end station
- **THEN** both slopes are used
