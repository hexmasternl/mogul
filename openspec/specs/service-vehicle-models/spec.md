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

The piste groomer SHALL show a glazed cab with a light bar and beacon, an engine hood, a blade on hydraulic arms, two tracks with track bars and wheels, and a tiller with rubber finisher. The snowmobile SHALL show a cowling with windscreen and headlight, a two-person seat, handlebars, front skis on suspension and a rear track. The rescue sled SHALL show an akja tub in a rescue colour with side rails, a foot cover and a tow bar. Each MUST be recognisable at the default camera distance.

#### Scenario: Groomer parts
- **WHEN** the piste groomer is viewed from the side at the default game camera distance
- **THEN** its cab, tracks, front blade and rear tiller can be told apart

#### Scenario: Groomer up close
- **WHEN** the detailed piste groomer is viewed from the game camera at 40 m
- **THEN** the light bar, the blade's hydraulic cylinders, the track bars and road wheels, and the tiller's rubber finisher can be seen

#### Scenario: Snowmobile up close
- **WHEN** the detailed snowmobile is viewed from the game camera at 40 m
- **THEN** its windscreen, headlight, handlebars, two-person seat, ski suspension and rear track can be seen

#### Scenario: Sled readable
- **WHEN** the snowmobile with rescue sled is viewed from above at the default game camera distance
- **THEN** the sled behind the snowmobile is visible in its rescue colour, with its side rails and the cover over its foot end

### Requirement: Alpine palette and shared materials

Vehicle models SHALL take their colours from the shared palette atlas only and their surface detail only from the shared detail materials and baked ambient occlusion, with no unique texture or material per model. Their lamp lenses MUST use either the shared detail material or the one shared lit lamp material. The piste groomer and the rescue sled MUST use strong signal colours from the palette so they stand out against snow.

#### Scenario: Shared materials
- **WHEN** the materials of the four vehicle models are listed
- **THEN** they use only the shared palette atlas, the shared detail materials and the shared lit lamp material, and no material belongs to one model only

#### Scenario: Baked shading
- **WHEN** a groomer is seen in daylight from the default game camera
- **THEN** the area under the cab and the blade, and the track wells, are darker than the open body panels

### Requirement: Triangle budgets and levels of detail

Each vehicle SHALL have a detailed and a simplified level and MUST not be drawn once it is only a few pixels tall. The detailed level MUST stay within 8,000 triangles for the piste groomer, 9,000 for the winch groomer, 2,500 for the snowmobile and 3,500 for the snowmobile with rescue sled, including its lamp object; the simplified level within 30% of that. The simplified level MUST keep the body shape, the window band, the tracks or skis, and the groomer's blade and tiller.

#### Scenario: Budget check
- **WHEN** the detailed piste groomer is drawn
- **THEN** it has no more than 8,000 triangles

#### Scenario: Sled budget
- **WHEN** the detailed snowmobile with rescue sled is drawn
- **THEN** it has no more than 3,500 triangles, and its simplified level no more than 1,050

#### Scenario: Culled at distance
- **WHEN** the camera moves away from a parked snowmobile until it is a few pixels tall
- **THEN** the snowmobile is no longer drawn

### Requirement: Winch groomer model

The winch groomer SHALL be its own model: the piste groomer with a cable drum on its rear deck and a boom behind the cab ending in a fairlead, so it is told apart from a standard groomer at the default camera distance. It MUST keep the piste groomer's size limits and pivot, use the shared materials, and stay within its budget. Its geometry MUST NOT be built at runtime.

#### Scenario: Told apart
- **WHEN** a piste groomer and a winch groomer stand side by side at the default camera distance
- **THEN** the winch groomer's boom arm is visible and the piste groomer has none

#### Scenario: Budget
- **WHEN** the detailed winch groomer is drawn
- **THEN** it uses at most 9,000 triangles

### Requirement: Lamps on the vehicle models

Each vehicle model SHALL carry its lamp lenses: on groomers the headlights, work lights on the roof bar, tail lights and beacon lens; on the snowmobile a headlight and a tail light. With the lights on, the lenses MUST glow (white front and roof bar, red rear, amber beacon); with them off they MUST look unlit. Lamps MUST NOT add a real-time light, and parked vehicles MUST show no lit lens.

#### Scenario: Parked at night
- **WHEN** a groomer and two snowmobiles stand parked on a garage forecourt at 22:00
- **THEN** none of their lenses glows

#### Scenario: Snowmobile riding
- **WHEN** a mechanic rides a snowmobile to a lift at 18:30 in December
- **THEN** its headlight glows white and its tail light red

#### Scenario: Lamps switch with the level of detail
- **WHEN** a groomer with its lights on moves from the detailed to the simplified level
- **THEN** its lenses still glow on the simplified level

### Requirement: Seat, hitch and load points

The snowmobile model SHALL provide a seat point at the top centre of the front seat and a hitch point at its rear; the snowmobile with rescue sled SHALL also provide a load point on the floor of the sled's tub, at its open head end. These points MUST travel with the model, so riders and carried visitors are placed from them and not from fixed offsets in code.

#### Scenario: Rider on the seat
- **WHEN** a seated worker figure is placed at the snowmobile's seat point
- **THEN** it sits on the seat with its hands near the handlebars and no part of the figure passes through the cowling or windscreen at the default camera distance

#### Scenario: Load point inside the tub
- **WHEN** the load point of the snowmobile with rescue sled is measured
- **THEN** it lies inside the tub, between the side rails, in front of the foot cover

### Requirement: No snow levels on vehicles

Vehicle models SHALL have no snow cap object and MUST NOT change with the building snow levels; they look the same at None, Light, Moderate and Heavy snow.

#### Scenario: Heavy snow
- **WHEN** the snow level is Heavy
- **THEN** parked groomers and snowmobiles look the same as at None
