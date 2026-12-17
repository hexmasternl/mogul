## MODIFIED Requirements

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
