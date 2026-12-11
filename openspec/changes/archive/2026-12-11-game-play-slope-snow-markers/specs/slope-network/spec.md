## MODIFIED Requirements

### Requirement: Built slopes are drawn

A built slope SHALL be drawn on the terrain as prepared snow along its outline, strip and both zones, without the blue planning mask or centre line, and MUST follow the ground. Overlapping zones and strips MUST look like one area of snow with no visible seams or doubled brightness. The changed ground MUST show at once in the terrain, the camera, the other build tools and the snow on the ground.

#### Scenario: Finished look
- **WHEN** a slope has been built
- **THEN** its strip and its start and end zones show as prepared snow with no blue mask or centre line

#### Scenario: Shared zone
- **WHEN** two slopes share an end zone
- **THEN** the zone is drawn once as one area of prepared snow

## ADDED Requirements

### Requirement: Slope snow looks like terrain snow

A built slope's strip and zones SHALL use the terrain's snow colour and shading (token `snow` in sunlight towards token `sky` in shade and on north faces) and MUST be lit by the same sun and ambient light as the terrain, with no fixed colour and nothing self-lit, so that at every time of day they look like full terrain snow beside them.

#### Scenario: Sunlit and shaded faces
- **WHEN** a slope runs across a sunlit south face and a shaded north face at noon
- **THEN** on each face the slope's snow has the same colour and brightness as fully snow-covered terrain beside it, bluer on the shaded face

#### Scenario: Dark at night
- **WHEN** the sun is more than 6° below the horizon
- **THEN** the slope's strip and zones are as dark as fully snow-covered terrain beside them and nothing on them is brighter than that snow

### Requirement: Slopes always show full snow

A built slope's strip and zones SHALL always show full snow cover, also where the terrain beside them shows patchy snow or bare ground.

#### Scenario: Patchy valley ground
- **WHEN** a slope's end zone lies on valley ground where the terrain shows snow in patches
- **THEN** the whole zone shows snow, including over the bare patches
