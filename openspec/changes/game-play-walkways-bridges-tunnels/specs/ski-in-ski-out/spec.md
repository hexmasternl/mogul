## ADDED Requirements

### Requirement: When an accommodation is ski-in/ski-out

An apartment, hotel, chalet, guesthouse or hostel SHALL be ski-in/ski-out when, within 60 m of its entrance, there is both a slope end zone (ski in) and a slope start zone or a lift base station entrance (ski out). The status MUST be recomputed whenever a slope, lift, walkway or accommodation is built or changed.

#### Scenario: Between two slopes
- **GIVEN** a chalet whose entrance is 25 m from a slope end zone and 40 m from a T-bar's base station entrance
- **WHEN** the status is computed
- **THEN** the chalet is ski-in/ski-out

#### Scenario: Only ski in
- **GIVEN** a hotel 30 m from a slope end zone and 400 m from any lift or start zone
- **WHEN** the status is computed
- **THEN** the hotel is not ski-in/ski-out

#### Scenario: Slope drawn later
- **GIVEN** an apartment 20 m from a lift base station entrance and no slope nearby
- **WHEN** the player builds a slope whose end zone lies 30 m from the apartment's entrance
- **THEN** the apartment becomes ski-in/ski-out

### Requirement: Ski-in/ski-out distance

The distance for ski-in/ski-out SHALL be the shorter of the straight distance over the ground from the entrance to the zone's edge or the lift entrance, and the distance along connected walkways plus the straight distances to and from them.

#### Scenario: Walkway does not shorten a straight hop
- **GIVEN** a hotel entrance 50 m in a straight line from a slope end zone, and a 90 m walkway between them
- **WHEN** the ski-in distance is measured
- **THEN** it is 50 m

#### Scenario: Walkway shortens the distance
- **GIVEN** a lift base entrance 120 m from a chalet entrance in a straight line, and a walkway that starts 5 m from the chalet entrance and ends 5 m from the lift base entrance after 40 m
- **WHEN** the ski-out distance is measured
- **THEN** it is 50 m and counts towards ski-in/ski-out

### Requirement: Ski-in/ski-out raises the nightly value

A ski-in/ski-out accommodation's nightly value SHALL be its nightly value without the bonus multiplied by 1.15. The nightly price the player set MUST NOT change; guests deciding to arrive MUST compare the price with the raised value. Groups already staying MUST keep the price they paid.

#### Scenario: Higher value
- **GIVEN** a hotel with a nightly value of Tl 100 per guest that is not ski-in/ski-out
- **WHEN** a slope and a lift make it ski-in/ski-out
- **THEN** its nightly value is Tl 115 and its nightly price is unchanged

### Requirement: Ski-in/ski-out in the details panel

An accommodation's details panel SHALL show a Ski-in/ski-out row: "Yes, +15 % nightly value" when it is ski-in/ski-out, or "No" with what is missing ("No slope ends nearby" or "No lift or slope start nearby") when it is not.

#### Scenario: Missing ski out
- **WHEN** the player opens a hotel 30 m from a slope end zone and far from any lift or start zone
- **THEN** the row reads "No" with "No lift or slope start nearby"

#### Scenario: Ski-in/ski-out chalet
- **WHEN** the player opens a ski-in/ski-out chalet
- **THEN** the row reads "Yes, +15 % nightly value"

### Requirement: Placement preview shows ski-in/ski-out

While the player places an apartment, hotel, chalet, guesthouse or hostel, the preview SHALL show a Ski-in/ski-out badge, visible without hovering, when its entrance at the current spot would be ski-in/ski-out.

#### Scenario: Moving the preview
- **WHEN** the player moves a chalet preview from the village centre to a spot between a slope end zone and a lift base
- **THEN** the Ski-in/ski-out badge appears on the preview
