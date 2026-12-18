# visitor-movement Specification

## Purpose

How visitors move through the resort between their accommodation or parking lot, lifts and slopes, which lifts and slopes they may use, and how the player is warned when visitors get stuck.

## Requirements

### Requirement: Walk to the nearest lift or slope

A visitor who goes out SHALL go from their accommodation or parking lot to the nearest lift base station or slope start zone they may use, measured as travel time: walking over the terrain, or riding the shuttle bus when that is quicker (see the `shuttle-bus` capability). Walking visitors MUST carry their skis or board.

#### Scenario: Two lifts
- **GIVEN** a hotel 150 m from lift A's base station and 600 m from lift B's base station, both usable by the guest, and no shuttle line
- **WHEN** the guest goes out
- **THEN** the guest walks to lift A

#### Scenario: Bus makes a far lift nearer
- **GIVEN** a hotel 40 m from a bus stop, lift A's base station 700 m away on foot, and lift B's base station 900 m away on foot but 50 m from a stop on the same line
- **WHEN** the guest goes out and the bus route to lift B takes less time than the walk to lift A
- **THEN** the guest rides the bus and goes to lift B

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

### Requirement: Visitors stay within their skill

A visitor SHALL NOT ski a slope whose current colour (`slope-grooming`: one colour harder while it has moguls) is above their skill level, and SHALL NOT join the queue of a lift whose end station has no way down they can ski or ride. A gondola that carries riders down counts as a way down from each of its upper stations. A lift that leads only to harder slopes and no ride down MUST NOT be chosen as the nearest lift.

#### Scenario: Beginner and a red slope
- **GIVEN** a lift whose only slope down is red
- **WHEN** a beginner looks for a lift
- **THEN** the beginner does not queue for that lift

#### Scenario: Beginner and a gondola
- **GIVEN** a gondola whose top station connects only to a red slope
- **WHEN** a beginner looks for a lift
- **THEN** the beginner may queue for the gondola, because they can ride it down again

#### Scenario: Blue slope with moguls
- **GIVEN** a lift whose only slope down is blue and at mogul level 1
- **WHEN** a visitor who skis up to blue looks for a lift
- **THEN** the visitor does not queue for that lift, and does so again once the slope has been groomed

### Requirement: Stuck visitors

A visitor SHALL become stuck when they are at a place with no lift, slope or walk they may use to go on or to get home, and nothing changes for 5 game minutes. A stuck visitor MUST stay in place, try again when the network changes, and continue as soon as a way exists.

#### Scenario: Dead-end slope
- **GIVEN** a slope whose end zone connects to no lift, no slope and no building
- **WHEN** a visitor skis it to the end and 5 game minutes pass
- **THEN** the visitor is stuck at the end zone

#### Scenario: Fixed by the player
- **GIVEN** a visitor stuck at a slope end zone
- **WHEN** the player builds a lift whose base station lies in that end zone
- **THEN** the visitor joins that lift's queue

### Requirement: Stuck visitors raise one notification per place

When visitors become stuck, the player SHALL get one Urgent notification per place (end zone, start zone or lift station), not one per visitor. Its message MUST name the place and the number of visitors stuck there, and it MUST carry the place's world location so it offers Show me. A place is notified again only after it has been clear of stuck visitors.

#### Scenario: Many visitors, one notification
- **WHEN** 12 visitors get stuck at the same end zone
- **THEN** one Urgent notification is raised for that end zone, its message says 12 visitors are stuck, and it offers Show me

#### Scenario: Show me
- **WHEN** the player opens the stuck notification and taps Show me
- **THEN** the camera moves so the end zone is at the centre of the screen

### Requirement: Stuck at the end of the day

A visitor who is still stuck at 18:00 SHALL be moved back to their accommodation or parking lot, and counted as stuck in the day's visitor statistics.

#### Scenario: Never freed
- **GIVEN** a stay guest stuck at a dead-end slope since 14:00
- **WHEN** the clock reaches 18:00
- **THEN** the guest is placed in their accommodation and the day's stuck count includes them

### Requirement: Visitors are drawn where they are

Every visitor outside a building SHALL be drawn at their simulated position with the pose for what they are doing: walking with skis or a board, standing in a queue, riding, or skiing or boarding. Visitors inside a building MUST NOT be drawn. The game MUST keep its frame-rate target with 500 visitors in the resort.

#### Scenario: Visible skier
- **WHEN** a visitor skis a slope in view of the camera
- **THEN** a skier or snowboarder with that visitor's appearance is drawn moving down the slope

#### Scenario: 500 visitors
- **WHEN** 500 visitors are in the resort on the Medium quality tier
- **THEN** the game keeps its frame-rate target

### Requirement: Riding a gondola

At a gondola station, visitors SHALL be able to board in either direction the gondola runs from that station, and get off at any later station on their way, including the mid-station. A visitor at a gondola's top or mid-station with no slope there they can ski, or who is heading home, MUST ride the gondola down instead of becoming stuck, as long as it runs. A visitor who rides down gets off at the lower station and continues from there as from a slope end zone.

#### Scenario: Ride down after the day
- **GIVEN** a visitor at a gondola's top station at 16:00 whose only way down is a black slope
- **WHEN** they head home
- **THEN** they ride the gondola down to the base station and walk home from there

#### Scenario: Skiing from the mid-station
- **GIVEN** a gondola whose mid-station exit lies in the start zone of a blue slope
- **WHEN** an intermediate skier who boarded at the base chooses that slope
- **THEN** they get off at the mid-station and ski the blue slope

#### Scenario: Stopped gondola
- **GIVEN** a visitor at a gondola's top station with no slope they can ski and the gondola broken down
- **WHEN** 5 game minutes pass
- **THEN** the visitor is stuck at the top station until the gondola runs again

### Requirement: Gondola mid-station connects to slopes

A gondola's mid-station SHALL connect to the slope start zones its exit lies in and the slope end zones its entrance lies in, like a base or end station.

#### Scenario: Slope ends at the mid-station
- **GIVEN** a green slope whose end zone contains a gondola mid-station's entrance
- **WHEN** a beginner skis it to the end
- **THEN** they can queue at the mid-station and ride up or down

### Requirement: Visitors prefer shorter waits

When a visitor can reach several lifts they may use, they SHALL choose the one with the lowest sum of walking or skiing time to its queue and its current wait. A lift whose wait is 20 min or more or Stopped MUST only be chosen when every other reachable lift also has a wait of 20 min or more or is Stopped. Every lift choice MUST follow this rule.

#### Scenario: Shorter wait wins over a short walk
- **GIVEN** a slope end zone with lift A 20 m away and a wait of 15 min, and lift B 150 m away and a wait of 2 min, both allowed for the visitor
- **WHEN** a visitor reaches the end zone and goes for a lift
- **THEN** the visitor queues for lift B

#### Scenario: Equal waits
- **GIVEN** two allowed lifts with the same wait
- **WHEN** a visitor chooses between them
- **THEN** the visitor queues for the nearer lift

#### Scenario: Only one lift
- **GIVEN** a single allowed lift with a wait of 25 min
- **WHEN** a visitor goes for a lift
- **THEN** the visitor queues for it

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

### Requirement: Lift choice after a stop

A visitor who comes out of a lift pass office or ticket window, a ski rental, a locker room, a toilet, a lesson or a mountain stop and goes on to the lifts SHALL choose their lift by **Visitors prefer shorter waits**, counting every lift they may use whose base-station entrance lies within the walk radius (300 m). They MUST NOT join the lift nearest to where they come out without this choice.

#### Scenario: After buying a pass at a lift's ticket window
- **GIVEN** two allowed lifts whose base stations are 20 m apart, lift A with a wait of 15 min and lift B with a wait of 1 min
- **WHEN** a visitor buys a pass at lift A's ticket window and goes for a lift
- **THEN** the visitor queues for lift B

#### Scenario: After a rental beside a busy lift
- **GIVEN** a ski rental next to lift A's base station, lift A with a wait of 12 min, and allowed lift B 60 m away with a wait of 2 min
- **WHEN** a rental visitor leaves the rental and goes for a lift
- **THEN** the visitor queues for lift B

#### Scenario: Neighbour with equal wait
- **GIVEN** two allowed lifts whose base stations are 20 m apart with the same wait, and a visitor coming out of a building next to lift A
- **WHEN** the visitor goes for a lift
- **THEN** the visitor queues for lift A

#### Scenario: Lift beyond the walk radius
- **GIVEN** a visitor coming out of the ticket window of lift A with a wait of 15 min, and allowed lift C 400 m away with a wait of 0 min
- **WHEN** the visitor goes for a lift
- **THEN** lift C is not a candidate and the visitor queues for lift A

### Requirement: Neighbouring lift bases

A visitor who finds themselves at a lift's base station without having chosen that lift SHALL compare it, with no walk, against every other lift they may use whose base-station entrance lies within the walk radius (300 m), using the walk time plus wait and the 20-minute rule of **Visitors prefer shorter waits**, and go to the best one. A visitor who chose a lift MUST join its queue on arrival without choosing again.

#### Scenario: Put down at a busy base
- **GIVEN** a visitor put down at lift A's base station after another lift was removed, lift A with a wait of 20 min and allowed lift B 40 m away with a wait of 3 min
- **WHEN** the visitor goes on
- **THEN** the visitor walks to lift B and queues there

#### Scenario: No back and forth
- **GIVEN** a visitor who chose lift B and is walking to it
- **WHEN** they reach lift B's base station and lift A's wait has meanwhile dropped below lift B's
- **THEN** the visitor joins lift B's queue

### Requirement: Twin lifts share the load

Lifts whose base stations stand close together and that lead to the same place SHALL share the visitors so that neither builds a long queue while the other stands empty. The same game state and commands MUST give the same lift choices at every game speed.

#### Scenario: Busy morning with twin tow lifts
- **GIVEN** two identical tow lifts whose base stations are 20 m apart and share a top, and one lift pass office beside lift A
- **WHEN** a busy morning is simulated until 12:00
- **THEN** the two lifts' peak waits today differ by no more than 3 min

#### Scenario: Two speeds
- **WHEN** the same busy morning is run once at normal speed and once at the fastest speed
- **THEN** every visitor queues for the same lifts in both runs
