# amenity-models Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: One model per amenity

Each amenity SHALL have one model in the alpine style of the other service buildings, built from the shared palette and materials: the Lift pass office as a small timber building with two sales windows under a canopy and a sign, the Locker room as a timber building with an open front showing locker banks, and the Toilet block as a small timber building with two doors and a pictogram sign. Each model MUST fit inside its footprint and show its entrance on the front edge.

#### Scenario: Models fit
- **WHEN** each amenity model is measured
- **THEN** it lies inside its footprint and its entrance faces the front edge

### Requirement: Snow levels

Each amenity model SHALL show the same four snow levels on its roof as the other buildings, following the snow cover at its position.

#### Scenario: Snow on the roof
- **WHEN** the snow cover at a Toilet block rises from none to deep
- **THEN** its roof passes through the four snow levels like a nearby apartment

### Requirement: Performance budget

Each amenity model SHALL stay within the triangle budget used for the slope-side retail models and share materials with the other buildings, with levels of detail.

#### Scenario: Budget check
- **WHEN** the automated model check runs over the amenity prefabs
- **THEN** every prefab is within the triangle budget and uses only shared materials
