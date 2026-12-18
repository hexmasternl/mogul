# lift-pass-offices Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: Sales points

The resort SHALL sell lift passes only at sales points: every built Lift pass office, serving 120 visitors per game hour at its entrance, and the ticket window that every built lift has at its base-station entrance, serving 30 visitors per game hour. A sales point sells only between the lifts' early-queueing time (08:00) and closing time (17:30).

#### Scenario: Lift without an office
- **GIVEN** a resort with one lift and no Lift pass office
- **WHEN** the sales points are listed
- **THEN** there is one sales point, the lift's ticket window, serving 30 per game hour

#### Scenario: Office added
- **WHEN** the player builds a Lift pass office in that resort
- **THEN** there are two sales points, serving 120 and 30 per game hour

#### Scenario: Early pass
- **WHEN** a day visitor reaches a Lift pass office at 08:05
- **THEN** they are served and walk on to a lift before it opens

### Requirement: Visitors buy a pass before their first lift

A visitor whose passes don't cover today SHALL, when going out to ski or board, walk to a sales point after any rental visit and before walking to a lift. They MUST choose the sales point with the lowest walking time from where they are plus expected wait (people in its line ÷ its rate), ties going to the lower sales point id. A visitor whose passes cover today MUST NOT visit a sales point.

#### Scenario: Office on the way
- **GIVEN** a resort with a lift, a slope loop and a Lift pass office beside the lift's base station, and no queue anywhere
- **WHEN** a day visitor goes out
- **THEN** they walk to whichever of the office and the lift's window is closer, buy their pass and walk to the lift

#### Scenario: Busy office avoided
- **GIVEN** a Lift pass office with 200 visitors in line and a lift window 100 m further away with nobody in line
- **WHEN** a day visitor chooses a sales point
- **THEN** they walk to the lift window

#### Scenario: Pass already bought
- **GIVEN** a stay guest who bought a 7-day pass on the first day of their stay
- **WHEN** they go out on the second day
- **THEN** they walk straight to a lift

### Requirement: Pass lines form and are served in order

Visitors waiting at a sales point SHALL stand one behind the other in a line in front of its entrance and be served in order of arrival at its rate. A visitor who has waited 45 game minutes without being served, or who is still in line at the lifts' closing time, MUST give up and pay nothing: a day visitor walks back and leaves the resort, a stay guest walks home and skips skiing that day and tries again the next morning.

#### Scenario: Morning rush at a window
- **GIVEN** a lift window serving 30 per game hour and no Lift pass office
- **WHEN** 60 day visitors arrive at it at 09:00
- **THEN** a line forms, it shortens by about 30 per game hour, and visitors still waiting after 45 minutes give up and leave without paying

#### Scenario: Stay guest gives up
- **WHEN** a stay guest gives up in a pass line on their first day
- **THEN** they pay nothing, go home, and on the next morning go to a sales point again

#### Scenario: Still in line at closing
- **WHEN** a visitor is still in a pass line at 17:30
- **THEN** they give up and pay nothing

### Requirement: Sales are booked per sales point

Every pass sale SHALL add the amount to the balance, book it as lift-pass income and record it against its sales point, today and this season. Each sales point MUST also keep its visitors served today, the average wait of those served today and the visitors who gave up today. Today's figures MUST reset at the start of each game day and the season figures at the start of each season.

#### Scenario: Two sales points
- **WHEN** a Lift pass office sells passes for Tl 2,000 and a lift window for Tl 500 in one day
- **THEN** lift-pass income today is Tl 2,500 in total, Tl 2,000 for the office and Tl 500 for the window

### Requirement: Long queue warning

When the expected wait at a sales point passes 20 game minutes, the player SHALL get one Warning "Long queue for lift passes" with Show me on that sales point, at most once per sales point per game day. When the sales point is a lift window, the text MUST add "Build a lift pass office nearby."

#### Scenario: Window overloaded
- **GIVEN** a resort without a Lift pass office
- **WHEN** the line at a lift window grows to 15 visitors
- **THEN** one Warning "Long queue for lift passes. Build a lift pass office nearby." with Show me is raised and no second one that day for that window

### Requirement: Pass sales state is saved

A save SHALL contain every sales point's line in order with each visitor's waiting time, the per sales point figures of today and this season, which visitors went without a pass today, and the warnings already raised today. Loading and running on MUST give the same lines, sales and income as running on without saving.

#### Scenario: Save during the rush
- **WHEN** a game is saved at 09:30 with 40 visitors in pass lines and continued
- **THEN** the same visitors stand in the same lines and the day's pass income matches a run without saving
