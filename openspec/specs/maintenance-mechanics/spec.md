# maintenance-mechanics Specification

## Purpose

Defines the mechanics who keep lifts running: hiring and dismissing them at a maintenance garage, their wage and snowmobile, how they choose and claim jobs, travel to a lift's top station, work and go on or return, and how they are saved.

## Requirements

### Requirement: Hiring a mechanic

The player SHALL hire mechanics into one resort-wide pool, not at a single garage. Hiring MUST be refused while no Maintenance garage is built, and while the pool holds 4 mechanics for every built garage. Each hire MUST add one mechanic whose home garage is the garage with the fewest mechanics based there (lowest garage id on a tie), idle there, with one snowmobile parked on its forecourt.

#### Scenario: No garage yet
- **WHEN** the player tries to hire a mechanic before any Maintenance garage is built
- **THEN** nothing is added and nothing is charged

#### Scenario: Hire
- **WHEN** the player hires a mechanic with one garage built and no mechanics
- **THEN** the pool has 1 mechanic, idle at that garage, and 1 snowmobile is parked on its forecourt

#### Scenario: Spread over garages
- **GIVEN** garage 1 with 2 mechanics and garage 2 with 1 mechanic
- **WHEN** the player hires a mechanic
- **THEN** the new mechanic's home garage is garage 2

#### Scenario: Full garage
- **GIVEN** 2 built garages and 8 mechanics
- **WHEN** the player tries to hire another mechanic
- **THEN** nothing is added and Hire mechanic is shown disabled

### Requirement: Mechanic wage

Each mechanic SHALL cost Tl 230 per game day. The first day's wage MUST be taken from the balance when the mechanic is hired, and then again at the start of every following game day for each employed mechanic. The balance MAY go below zero.

#### Scenario: Two mechanics, one new day
- **WHEN** a new game day starts with 2 mechanics employed
- **THEN** Tl 460 is taken from the balance

### Requirement: Dismissing a mechanic

The player SHALL be able to dismiss any mechanic of the pool. A dismissed mechanic MUST be removed with their snowmobile at once, wherever they are. A job they had claimed MUST become free for other mechanics. A lift they were working on MUST keep its condition and status unchanged. A mechanic driving a groomer at night MUST NOT be dismissable until the groomer is back; the Dismiss button then shows "Driving tonight".

#### Scenario: Dismissed on the way
- **WHEN** a mechanic driving to a broken-down lift is dismissed
- **THEN** the mechanic and snowmobile disappear, and the lift's repair can be claimed by another mechanic

#### Scenario: Driving a groomer
- **WHEN** the player tries to dismiss a mechanic who is driving a groomer tonight
- **THEN** the mechanic stays and Dismiss is shown disabled with "Driving tonight"

### Requirement: Jobs

A lift SHALL need a repair when it is broken down. It SHALL need a service when it is closed for safety, when its condition is below 80%, or when it failed an inspection and the required work is not done yet (`lift-inspections`). Each job MUST be claimed by at most one mechanic at a time.

#### Scenario: One mechanic per lift
- **WHEN** two idle mechanics look for work and one lift needs a service
- **THEN** only one of them claims it and the other stays idle

#### Scenario: Failed inspection at Good condition
- **WHEN** a lift at 91% fails its yearly inspection because of its age
- **THEN** it needs a service, and an idle mechanic claims it at their next look for work

### Requirement: Looking for work

An idle mechanic at the garage SHALL look for work every 15 game minutes and as soon as a lift breaks down. They MUST claim repairs before services. Among jobs of the same kind they MUST claim the job whose lift top station is nearest to the garage.

#### Scenario: Repair first
- **WHEN** an idle mechanic looks for work while a near lift needs a service and a far lift is broken down
- **THEN** the mechanic claims the repair on the far lift

### Requirement: Travel to the top station

A mechanic with a job SHALL ride their snowmobile from where they are to the lift's top station, in a straight line over the terrain at 30 km/h along the ground. The travel MUST take game time in proportion to the distance along the ground.

#### Scenario: Travel time
- **WHEN** a mechanic sets off for a top station 1,000 m away along the ground
- **THEN** they arrive after 2 game minutes

### Requirement: Work at the station

On arriving, the mechanic SHALL step off the snowmobile (10 game seconds) and work at the top station. Service takes 30 game minutes for a Button lift, 45 for a T-bar, 90 for a fixed-grip chairlift and 150 for a detachable chairlift; a repair takes 30 more. The work time MUST be multiplied by the research mechanic work time multiplier (1.0 until a research effect changes it), read when the work starts; work already under way keeps its time. They MUST then step back on (10 game seconds).

#### Scenario: T-bar repair
- **WHEN** a mechanic arrives at a broken-down T-bar's top station with no work time research invented
- **THEN** they step off, work for 75 game minutes, the lift is restored, and they step back on

#### Scenario: T-bar repair after staff training
- **GIVEN** `research.operations.staff-training` is invented
- **WHEN** a mechanic arrives at a broken-down T-bar's top station
- **THEN** they work for 60 game minutes before the lift is restored

### Requirement: Going on or going back

After stepping back on, a mechanic SHALL claim the free repair whose top station is nearest to them, or else the nearest free service, or else the nearest lift below 90% that no one has claimed. They MUST ride on to that lift's top station. With nothing to claim, they MUST ride back to their garage and become idle there.

#### Scenario: Nearly due lift nearby
- **WHEN** a mechanic finishes a service, no lift needs a repair or service, and an unclaimed lift is at 86%
- **THEN** the mechanic rides to that lift and services it

#### Scenario: Nothing to do
- **WHEN** a mechanic finishes a service and every other lift is at 90% or more
- **THEN** the mechanic rides back to the garage and is idle there

### Requirement: Falling behind

The mechanics SHALL handle jobs only at the pace that travel and work time allow, so with more jobs than they can handle, lifts MUST keep wearing and rolling for breakdowns while they wait.

#### Scenario: Too many lifts
- **WHEN** one mechanic serves ten lifts spread over the map
- **THEN** some lifts drop into Worn and Poor while waiting, and break down more often than in a resort with enough mechanics

### Requirement: Saving mechanics

A save SHALL hold every mechanic with their garage, snowmobile, activity, claimed lift, position, heading and time left in the current activity. Each lift's condition and status MUST be saved too. Loading MUST continue every round where it was. A save from before this change MUST load with every lift at 100% and no mechanics.

#### Scenario: Save while working
- **WHEN** the game is saved with a mechanic 20 minutes into a 45-minute service, and loaded
- **THEN** the mechanic is at that top station with 25 minutes of work left

#### Scenario: Old save
- **WHEN** a save made before this change is loaded
- **THEN** all lifts are at 100%, running as saved, and there are no mechanics

### Requirement: Mechanics drive groomers at night

At 19:00 the mechanics who are idle at their garage or riding back to it SHALL be free to drive groomers; a mechanic with a claimed lift job MUST NOT be. Free mechanics MUST first be matched to groomers at their own garage, winch groomer first, by garage id; the remaining free mechanics, in mechanic id order, MUST then be matched to the remaining groomers by garage id, winch first. Each groomer MUST have at most one driver and each mechanic MUST drive at most one groomer. A mechanic driving at another garage MUST ride there first at 30 km/h. A driver MUST NOT take lift jobs during the night and MUST be idle at their home garage by 08:00. Mechanics who don't drive MUST keep looking for lift work as before.

#### Scenario: More groomers than mechanics
- **GIVEN** 2 garages with 4 groomers and 3 idle mechanics at 19:00
- **WHEN** drivers are assigned
- **THEN** 3 groomers have a driver and 1 stays parked

#### Scenario: Busy mechanic
- **GIVEN** 2 groomers and 2 mechanics, one of them repairing a lift at 19:00
- **WHEN** drivers are assigned
- **THEN** 1 groomer has a driver

#### Scenario: Own garage first
- **GIVEN** garage 1 with 1 idle mechanic and garage 2 with 2 idle mechanics, each garage with 2 groomers
- **WHEN** drivers are assigned
- **THEN** garage 2's groomers are both driven by its own mechanics and garage 1 has one driven groomer

#### Scenario: Back in the morning
- **WHEN** the clock reaches 08:00 after a night run
- **THEN** every driver is idle at their home garage and can claim lift jobs
