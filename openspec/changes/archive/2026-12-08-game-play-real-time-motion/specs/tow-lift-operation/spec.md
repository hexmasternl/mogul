## MODIFIED Requirements

### Requirement: Carrier poses

Carriers on the return side SHALL be in the empty pose. A carrier on the up side MUST be in the ridden pose while it carries at least one rider, and in the empty pose while it carries none. A carrier MUST change to the empty pose when its riders get off at the unloading point. The game MUST still be able to show any carrier on the up side in its ridden pose on request (for tools and previews).

#### Scenario: No riders yet
- **WHEN** a newly built tow lift runs with nobody in its queue
- **THEN** every carrier is in the empty pose

#### Scenario: Carrying a rider
- **WHEN** a visitor boards a carrier at the loading point
- **THEN** that carrier is in the ridden pose all the way up, and changes to the empty pose when the visitor gets off at the unloading point

#### Scenario: Ridden pose on request
- **WHEN** a carrier on the up side is set to the ridden pose
- **THEN** it shows the ridden pose until it reaches the top bullwheel, where it changes to the empty pose
