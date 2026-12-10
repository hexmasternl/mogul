# Spec Delta

## ADDED Requirements

### Requirement: Climate follows the map

The climate table SHALL stay given at 1,200 m, with other altitudes following from the lapse rate, on every map. The current map's climate preset is applied on top: its temperature offset is added to every temperature and its precipitation factor scales the precipitation amounts. The weather's Valley and Top heights are those of the current map.

#### Scenario: Climate preset applied
- **WHEN** the weather at the same altitude, hour and seed is asked for on the base map and on a map whose preset has a temperature offset of +2 °C
- **THEN** the second map's temperature is 2 °C ± 0.1 °C higher

#### Scenario: A lower village is warmer
- **WHEN** 200 seasons are generated on the base map and on the low range
- **THEN** the low range's village (at its own valley floor) has a higher January average low than the base map's village

#### Scenario: Base map weather unchanged
- **WHEN** a season is generated on the base map with a given seed before and after this change
- **THEN** both give the same weather

#### Scenario: Valley and Top follow the map
- **WHEN** the snow depths at Valley and Top are read on the glacier range
- **THEN** they are measured at the glacier range's valley floor and its top height, not at 1,200 m and 2,400 m
