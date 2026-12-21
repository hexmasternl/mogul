# ski-patrol Specification

## Purpose

TBD - created by archiving change game-play-ski-patrol-rescue. Update Purpose after archive.

## Requirements

### Requirement: Hiring a patroller

The player SHALL be able to hire a patroller at a built rescue station. Each hire MUST add one patroller based at that station, with a snowmobile with rescue sled parked in one of the station's two parking spots. A station MUST hold at most 2 patrollers; hiring at a full station MUST change nothing.

#### Scenario: First hire
- **GIVEN** a rescue station with no patrollers
- **WHEN** the player hires a patroller there
- **THEN** the station has 1 patroller, idle at the station, with a snowmobile with rescue sled in a parking spot

#### Scenario: Full station
- **GIVEN** a rescue station with 2 patrollers
- **WHEN** the player tries to hire another
- **THEN** the station still has 2 patrollers and the balance is unchanged

### Requirement: Patroller wage

Each patroller SHALL cost Tl 200 per game day. The first day's wage MUST be taken from the balance when the patroller is hired, and then again at the start of every following game day for each employed patroller. The balance MAY go below zero.

#### Scenario: Wage over two days
- **GIVEN** a balance of Tl 10,000
- **WHEN** the player hires a patroller and one game day starts after that
- **THEN** the balance is Tl 9,600

### Requirement: Dismissing a patroller

The player SHALL be able to dismiss a patroller. A dismissed patroller MUST be removed with their snowmobile at once, wherever they are. A rescue they had claimed MUST become open again for other patrollers, with its alarm time unchanged. A patient they were carrying MUST be put down at the patroller's position, still injured, and wait there again.

#### Scenario: Dismissed during a rescue
- **GIVEN** a patroller riding to an injured visitor
- **WHEN** the player dismisses that patroller
- **THEN** the patroller and snowmobile disappear and the rescue is open again, keeping its original alarm time

### Requirement: Claiming a rescue

When an alarm is raised, the nearest free patroller SHALL claim the rescue, measured as the distance over the ground from the patroller's position to the injured visitor. A free patroller is one who is idle at their station or riding back to it. When no patroller is free, the rescue MUST wait, and the first patroller to become free MUST claim the waiting rescue nearest to them. Each rescue MUST be claimed by at most one patroller at a time.

#### Scenario: Nearest patroller goes
- **GIVEN** two idle patrollers at stations 300 m and 1,200 m from an injured visitor
- **WHEN** the alarm is raised
- **THEN** the patroller 300 m away claims the rescue

#### Scenario: All patrollers busy
- **GIVEN** the only patroller is on a rescue
- **WHEN** a second visitor is injured
- **THEN** the second rescue waits until that patroller has handed over their patient, and is then claimed by them

### Requirement: Riding to the injured visitor

A patroller with a rescue SHALL ride their snowmobile from where they are to the injured visitor, in a straight line over the terrain at 30 km/h along the ground. The ride MUST take game time in proportion to the distance along the ground.

#### Scenario: Ride time
- **WHEN** a patroller rides 1,000 m along the ground to an injured visitor
- **THEN** the ride takes 2 game minutes

### Requirement: Treatment on the spot

On reaching the injured visitor, the patroller SHALL step off (10 game seconds), treat the visitor and load them onto the sled for 10 game minutes, and step back on (10 game seconds). The moment the patroller reaches the visitor ends the rescue's response time.

#### Scenario: Treatment time
- **WHEN** a patroller reaches an injured visitor
- **THEN** 10 game minutes and 20 game seconds later they ride off with the visitor on the sled

### Requirement: Taking the patient down

With the patient loaded, the patroller SHALL ride to the nearest built medical centre and hand the patient over in 5 game minutes. When no medical centre is built, the patroller MUST ride back to their own station and hand the patient over there to the valley ambulance in 5 game minutes, after which the patient leaves the resort; a stay guest's group then ends its stay early, leaving the next morning as on a departure day.

#### Scenario: With a medical centre
- **GIVEN** a built medical centre
- **WHEN** a patroller has loaded an injured visitor
- **THEN** they ride to the medical centre and, after 5 game minutes, the visitor is a patient there

#### Scenario: Without a medical centre
- **GIVEN** no medical centre is built
- **WHEN** a patroller has loaded an injured visitor
- **THEN** they ride back to their station, and after 5 game minutes the visitor has left the resort

### Requirement: After the hand-over

After a hand-over the patroller SHALL claim the waiting rescue nearest to them, or else ride back to their station and become idle there.

#### Scenario: Nothing waiting
- **GIVEN** no rescue is waiting when a patroller hands over a patient
- **WHEN** the hand-over ends
- **THEN** the patroller rides back to their station and becomes idle there

#### Scenario: Next rescue waiting
- **GIVEN** a rescue is waiting when a patroller hands over a patient
- **WHEN** the hand-over ends
- **THEN** the patroller rides straight to that rescue without going back to the station

### Requirement: Valley rescue when there is no patrol

When an alarm is raised while no patroller is employed in the resort, the valley rescue SHALL take the rescue: it reaches the injured visitor 60 game minutes after the alarm and takes them away, and the visitor leaves the resort; a stay guest's group then ends its stay early, leaving the next morning as on a departure day. A rescue taken by the valley rescue MUST NOT be claimed by a patroller hired later.

#### Scenario: No patrol employed
- **GIVEN** no patroller is employed
- **WHEN** a visitor gets a moderate injury at 11:00
- **THEN** at 12:00 the visitor is taken away and leaves the resort, with a response time of 60 minutes

### Requirement: Response time

Every rescue SHALL record its response time: the game time from the alarm until a patroller or the valley rescue reaches the injured visitor. The game MUST keep, per game day, the number of rescues and their average response time in whole minutes, starting at zero when the lifts open.

#### Scenario: Average response
- **GIVEN** two rescues today with response times of 6 and 14 minutes
- **WHEN** today's average response time is read
- **THEN** it is 10 minutes

### Requirement: Slow rescues lower reputation

At each nightly reputation update, after the reputation has moved towards its target, the reputation SHALL be lowered by 0.5 for every rescue of that day with a response time from 20 up to 40 minutes, by 1.5 for every patroller rescue over 40 minutes, and by 2 for every valley rescue, in total at most 5 per night. Rescues under 20 minutes MUST NOT lower reputation. The reputation MUST NOT go below 0.

#### Scenario: Mixed day
- **GIVEN** a day with rescues of 8, 25 and 45 minutes by patrollers
- **WHEN** the night passes
- **THEN** the reputation is 2 lower than it would have been without these rescues

#### Scenario: Cap per night
- **GIVEN** a day with four valley rescues
- **WHEN** the night passes
- **THEN** the reputation is 5 lower than it would have been without these rescues

### Requirement: Waiting too long

When an injured visitor has waited 20 game minutes since the alarm and no patroller is riding to them or with them, the game SHALL raise one Warning notification "Injured skier still waiting" that carries the visitor's position as its world location. It MUST be raised at most once per rescue, and never for a rescue taken by the valley rescue.

#### Scenario: Busy patrol
- **GIVEN** the only patroller is busy with another rescue
- **WHEN** a second injured visitor has waited 20 minutes
- **THEN** one Warning "Injured skier still waiting" with Show me is raised for that rescue

### Requirement: Patrol at night

Patrollers SHALL keep working on rescues that are open when the lifts close, until every injured visitor has been handed over. Idle patrollers stay at their station.

#### Scenario: Rescue after closing
- **GIVEN** a patroller on a rescue at 16:30
- **WHEN** the lifts close
- **THEN** the patroller completes the rescue and the hand-over

### Requirement: Saving ski patrol

A save SHALL hold every patroller with their station, parking spot, activity, claimed rescue, carried patient, position, heading and time left in the current activity; every open rescue with its alarm time and whether it is taken by the valley rescue and has been warned about; today's rescue statistics; and the response times not yet counted in a nightly reputation update. Loading MUST continue every rescue where it was. A save from before this change MUST load with no patrollers and no rescues.

#### Scenario: Rescue survives save and load
- **GIVEN** a patroller riding down with a patient on the sled
- **WHEN** the game is saved and loaded
- **THEN** the patroller continues from the same point with the same patient and reaches the same medical centre
