## ADDED Requirements

### Requirement: Marking a drop zone

The Helipad details panel SHALL have a **Mark drop zone** button that starts a two-step placement: the player taps a drop point, then a return point. The preview SHALL show a flag at the drop point, the descent line from the drop point to the return point, its vertical drop and horizontal length, and whether it is valid, with the reason when it is not. The drop zone is created only by **Confirm**; **Back** returns to the drop point step and **Cancel** ends the placement without a change. Marking a drop zone is free.

#### Scenario: Touch-only marking
- **GIVEN** a helipad
- **WHEN** the player taps Mark drop zone, taps a high snowy point, taps a lift base station 600 m lower and taps Confirm
- **THEN** a drop zone exists with that drop point and return point, and a flag marker is drawn at the drop point

#### Scenario: Tap never confirms
- **WHEN** the player taps a valid return point
- **THEN** the drop zone is only previewed until Confirm is tapped

### Requirement: Drop zone validity

A drop zone SHALL be valid only when all of these hold, and the preview MUST show the first failing reason, in this order:
1. "Outside the open area": the drop point lies in a revealed area.
2. "Too low": the drop point is at least 2,200 m high.
3. "Too steep to land": the mean ground slope within 10 m of the drop point is at most 25°.
4. "Space taken": the drop point is at least 15 m from any slope, lift line or structure.
5. "Pick a slope or lift base": the return point is a slope start or end zone, or a lift base station.
6. "Not enough drop": the return point is at least 300 m lower than the drop point.
7. "Too far": the horizontal distance is at most 4 km.
8. "Descent too steep": no 20 m stretch of the descent, sampled on the terrain, is steeper than 45°.
9. "Too many drop zones": the helipad has fewer than 3 drop zones.

#### Scenario: Too low
- **WHEN** the player taps a drop point at 2,050 m
- **THEN** the preview is invalid with the reason "Too low"

#### Scenario: Not enough drop
- **GIVEN** a drop point at 2,600 m
- **WHEN** the player taps a lift base station at 2,400 m as the return point
- **THEN** the preview is invalid with the reason "Not enough drop"

#### Scenario: Fourth drop zone
- **GIVEN** a helipad with 3 drop zones
- **WHEN** the player previews another valid drop zone for it
- **THEN** the preview is invalid with the reason "Too many drop zones"

### Requirement: A descent is not a slope

A drop zone's descent SHALL NOT be a slope: it has no colour, is not groomed, does not clear trees, is not part of the slope network and does not block buildings. It MUST be drawn as a dashed line only while the drop zone or its helipad is selected, or during marking.

#### Scenario: Descent through forest
- **WHEN** a drop zone is confirmed with a descent crossing a forest
- **THEN** every tree remains and no slope is added to the network

### Requirement: Opening, closing and removing drop zones

Tapping a drop zone's flag SHALL open its details panel with its height, vertical drop, descent length, drops today, its status (Open, Closed, or "Closed: no way back"), and the buttons **Open / Close** and **Remove**. New drop zones start Open. Remove MUST ask for Confirm / Cancel. When the slope or lift of a drop zone's return point is removed, the drop zone SHALL close with the status "Closed: no way back" and cannot be opened again. Removing a helipad removes its drop zones.

#### Scenario: Closing a drop zone
- **GIVEN** an open drop zone with no guests waiting for it
- **WHEN** the player taps Close
- **THEN** its status is Closed and no new bookings go to it

#### Scenario: Return slope demolished
- **GIVEN** a drop zone whose return point is the end zone of a slope
- **WHEN** that slope is demolished
- **THEN** the drop zone shows "Closed: no way back" and its Open button is disabled

### Requirement: Drop zones are saved

Drop zones (helipad, drop point, return place, descent, status, drops today) SHALL be saved and restored.

#### Scenario: Round trip
- **GIVEN** two drop zones, one closed
- **WHEN** the game is saved and loaded
- **THEN** both exist with the same points and the same statuses
