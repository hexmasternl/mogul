# lift-station-levelling Specification

## Purpose

TBD - created by archiving change game-play-lift-station-levelling. Update Purpose after archive.

## Requirements

### Requirement: Steep station ground is levelled

When a lift station's footprint fails its lift type's station ground check, the build tool SHALL plan a **station levelling** for it instead of reporting "Ground too steep for the ... station.", unless the levelling is refused by the rules below. This MUST apply to the base and top station of a tow lift, the base station of a cable car, and the base, mid and end station of a gondola. The cable car top station MUST keep its rock plinth check and MUST NOT be levelled. A station whose footprint already passes its check MUST NOT get a levelling.

#### Scenario: Tow lift base on a bank
- **WHEN** the player places a Button lift base station on a uniform 20° slope with no obstacles nearby
- **THEN** the station is shown as valid with a planned levelling, and no "Ground too steep for the base station." reason is shown

#### Scenario: Ground already flat enough
- **WHEN** the player places a tow lift base station on 6° ground
- **THEN** no levelling is planned and the lift price has no Terrain work part

#### Scenario: Cable car top station keeps its plinth
- **WHEN** a cable car top station is placed on 38° rock
- **THEN** its ground is accepted by the plinth rule and no levelling is planned for it

### Requirement: Levelled area and approach apron

The levelled area SHALL be the station footprint plus an **approach apron** 8 m deep and as wide as the footprint: on the side away from the line for a base station, beyond the station for a top or end station, and on both sides across the line for a gondola mid-station. Every ground point in the levelled area MUST be set to one flat height: the average height of the untouched ground in the levelled area. After levelling, the steepness inside the levelled area, away from its edges, MUST be 0° within the map's height precision.

#### Scenario: Flat at the average height
- **WHEN** a station is levelled on a uniform slope
- **THEN** the footprint and apron are flat at the average height of the ground they covered, and the station stands on that height

### Requirement: Blend band around the levelled area

Around the levelled area the ground SHALL ease from the flat height back to the untouched ground across a blend band, following the terrain editor's band rules: at least 6 m wide, wider where the levelling cuts or fills deeply, no point in the band steeper than 30°, and no step at the inner or outer edge. Ground beyond the band MUST NOT change.

#### Scenario: No ledge at the station edge
- **WHEN** a tow lift top station is levelled on a 20° slope
- **THEN** the ground meets the levelled area and the untouched slope without a step, and no point in the band is steeper than 30°

### Requirement: Ground too steep to level

A levelling that would raise or lower any ground point by more than 8 m SHALL be refused. The station MUST then be invalid with "Ground too steep to level for the base station.", "Ground too steep to level for the top station." or "Ground too steep to level for the mid-station.", and Confirm MUST be disabled.

#### Scenario: Cliff under the station
- **WHEN** the player places a gondola base station where levelling would cut 11 m into the slope
- **THEN** the station is invalid with "Ground too steep to level for the base station." and Confirm is disabled

### Requirement: What a levelling may not touch

A station SHALL be invalid, with its reason, when its levelled area or blend band touches the footprint or corridor of a built lift ("A lift is in the way."), a building or parking lot ("A building is in the way."), the road ("The road is in the way."), the outline of a built slope ("A slope is in the way."), or reaches outside the revealed play area ("Outside the area you can build in."). Rocks, the road, buildings and other lifts in the footprint or apron MUST keep making the station invalid with the lift type's existing obstacle reasons.

#### Scenario: Built slope next to the station
- **WHEN** a levelling's blend band would reach over a built blue slope
- **THEN** the station is invalid with "A slope is in the way." and the slope is unchanged

### Requirement: Line checks use the levelled ground

Every check along the line (steepest gradient, downhill track, cable or cabin clearance, pole and tower heights, spans) SHALL read the ground as it will be after the planned levellings, with its limits unchanged. Levelling a station MUST NOT make a line valid that fails a gradient check.

#### Scenario: Track still too steep
- **WHEN** both tow lift stations are levelled and the track between them has a 34° step
- **THEN** the line is invalid with "Too steep: 34°, max 30° for a tow lift."

### Requirement: Levelling shown in the preview

While a station that needs levelling is previewed, the tool SHALL draw its levelled area and blend band on the ground, styled like the terrain editor's flatten mask, and mark the trees, boulders and rock outcrops in the levelled area and band that will be cleared. The preview MUST follow the station when it moves or turns, and MUST be marked by outline style and text, never by colour alone. Nothing in the world MUST change before Confirm.

#### Scenario: Moving a levelled station
- **WHEN** the player drags a levelled base station preview to steeper ground
- **THEN** the levelled area, band and marked trees move with it, and the terrain itself is unchanged

### Requirement: Applied with the lift and saved

Confirming the lift SHALL apply every planned levelling, remove its marked trees and rocks, and build the lift in the same step. The change MUST show at once in the drawn terrain, steepness and snow, and MUST be saved and restored as a terrain edit. Cancel and Back MUST leave the terrain unchanged. Levelled ground MUST stay when the lift is later demolished or replaced.

#### Scenario: Build with levelling
- **WHEN** the player confirms a T-bar whose base station is levelled
- **THEN** the ground under the base station and its apron is flat, the marked trees are gone and the T-bar is running

#### Scenario: Saved and loaded
- **WHEN** the player saves after building a levelled lift and loads the save
- **THEN** the levelled ground is restored exactly

#### Scenario: Cancel leaves the ground
- **WHEN** the player cancels a lift whose stations show a levelling
- **THEN** the terrain, trees and balance are unchanged
