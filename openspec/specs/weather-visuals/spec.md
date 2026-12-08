# weather-visuals Specification

## Purpose

How the weather from the weather service shows in the 3D world: rain near the camera, overcast light, fog from poor visibility and low cloud, and trees moving in the wind, kept cheap to render.

## Requirements

### Requirement: Rain near the camera

While it rains at the camera's view point, rain SHALL be shown around the camera, with more rain at higher intensities. Falling rain is shown only near the camera, not over the whole map. When the rain stops, it fades out within 5 seconds. Snow and sleet use the existing falling snow.

#### Scenario: Rain in the village
- **WHEN** the camera looks at the village while it rains there
- **THEN** rain falls around the camera, and after the rain stops it fades out within 5 seconds

### Requirement: Overcast light

Cloud cover SHALL dim the direct sunlight and soften its shadows, and the sky turns greyer as the cover grows. At full cover the direct sunlight is at most 30% of its clear-sky strength. Daylight still follows the sun's elevation as the daylight cycle describes.

#### Scenario: Overcast noon
- **WHEN** a clear noon and a fully overcast noon on the same date are compared
- **THEN** the overcast noon has at most 30% of the direct sunlight, softer shadows and a greyer sky

### Requirement: Fog from visibility and cloud

Distance fog SHALL follow the visibility at the camera's view point: denser with worse visibility, and none to speak of when visibility is Good. Low cloud SHALL show as a cloud layer at the cloud base, so terrain above the cloud base is hidden in cloud while the valley below stays clear.

#### Scenario: Low cloud
- **WHEN** the cloud base is at 1,900 m and the camera looks at the whole mountain from the village
- **THEN** the upper mountain is hidden in cloud and the village and lower slopes are clear

#### Scenario: Clear day
- **WHEN** the visibility is Good
- **THEN** the far end of the map is seen without visible fog

### Requirement: Trees move with the wind

Trees SHALL sway with the wind: still in calm air, gently in moderate wind and clearly in strong wind. The sway follows the wind at the trees' height.

#### Scenario: Strong wind
- **WHEN** the mean wind at the forest is 50 km/h
- **THEN** the trees sway visibly more than at 10 km/h

### Requirement: Weather changes smoothly

Weather visuals SHALL change smoothly between game hours, including during the night fast-forward, so light, fog, rain and tree sway never visibly jump.

#### Scenario: Front arriving
- **WHEN** the cloud cover rises from 20% to 100% over three game hours
- **THEN** the light dims gradually, without a visible step

### Requirement: Weather visuals stay within the frame budget

Weather visuals SHALL stay within the 1 ms per frame budget for weather effects and sky of `docs/engine.md` §10 on the reference hardware (mid-range laptop, 1080p, Medium), in the busiest weather (heavy snow or rain, fog, strong wind) as well as in clear weather.

#### Scenario: Heavy snow over the village
- **WHEN** the camera looks over the full village during heavy snow with strong wind
- **THEN** weather effects and sky take at most 1 ms of the frame
