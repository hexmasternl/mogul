# service-vehicle-models Specification

## Purpose

Defines how the service vehicles look in the world: the piste groomer, the snowmobile and the snowmobile with rescue sled, at real scale, recognisable at the default camera distance, in the shared palette, with levels of detail.

## Requirements

### Requirement: One model per vehicle kind at real scale

Each of the 3 vehicle kinds SHALL have its own model at real scale (1 unit = 1 m). The piste groomer MUST be 8 to 9.5 m long including blade and tiller, at most 5.5 m wide at the blade and 2.6 to 3.2 m tall. The snowmobile MUST be 2.8 to 3.4 m long and 1.1 to 1.3 m wide. The snowmobile with rescue sled MUST be the same snowmobile with a sled 2.2 to 2.8 m long towed behind it on a rigid bar.

#### Scenario: Groomer size
- **WHEN** the piste groomer model is measured
- **THEN** it is between 8 and 9.5 m long, no more than 5.5 m wide and between 2.6 and 3.2 m tall

#### Scenario: Same snowmobile
- **WHEN** the snowmobile and the snowmobile with rescue sled are compared
- **THEN** the front vehicle is the same model, and the second one tows a rescue sled

### Requirement: Recognisable parts

The piste groomer SHALL show a cab, two wide tracks, a front blade and a rear tiller. The snowmobile SHALL show a front ski pair, a rear track, a seat and a windshield. The rescue sled SHALL show the boat-shaped akja tub in a rescue colour with a stretcher cover. Each MUST be recognisable from the default game camera distance.

#### Scenario: Groomer parts
- **WHEN** the piste groomer is viewed from the side at the default game camera distance
- **THEN** its cab, tracks, front blade and rear tiller can be told apart

#### Scenario: Sled readable
- **WHEN** the snowmobile with rescue sled is viewed from above at the default game camera distance
- **THEN** the sled behind the snowmobile is visible in its rescue colour

### Requirement: Alpine palette and shared materials

Vehicle models SHALL take their materials from the shared palette atlas only, with no unique texture per model. The piste groomer and the rescue sled MUST use strong signal colours from the palette so they stand out against snow.

#### Scenario: Shared materials
- **WHEN** the materials of the three vehicle models are listed
- **THEN** they use only the shared palette atlas

### Requirement: Triangle budgets and levels of detail

Each vehicle SHALL have a detailed and a simplified level and MUST not be drawn once it is only a few pixels tall. The detailed level MUST stay within 3,000 triangles for the piste groomer, 1,000 for the snowmobile and 1,500 for the snowmobile with rescue sled; the simplified level within 30% of that.

#### Scenario: Budget check
- **WHEN** the detailed piste groomer is drawn
- **THEN** it has no more than 3,000 triangles

#### Scenario: Culled at distance
- **WHEN** the camera moves away from a parked snowmobile until it is a few pixels tall
- **THEN** the snowmobile is no longer drawn

### Requirement: Winch groomer model

The winch groomer SHALL use the piste groomer model with a winch on its rear deck: a cable drum and a boom arm reaching up behind the cab, so it is told apart from a standard groomer at the default camera distance. It MUST keep the piste groomer's size limits, use the shared palette, and stay within 3,500 triangles at the detailed level and 30% of that at the simplified level.

#### Scenario: Told apart
- **WHEN** a piste groomer and a winch groomer stand side by side at the default camera distance
- **THEN** the winch groomer's boom arm is visible and the piste groomer has none

#### Scenario: Budget
- **WHEN** the detailed winch groomer is drawn
- **THEN** it uses at most 3,500 triangles
