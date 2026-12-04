# ski-school-catalogue Specification

## Purpose

TBD - created by archiving change assets-ski-school. Update Purpose after archive.

## Requirements

### Requirement: Two ski school items

The ski school catalogue SHALL hold exactly two items: the ski garden (`service.ski-garden`) and the ski school (`service.ski-school`), each with a display name, a footprint and the limits its placement and instructors use.

#### Scenario: Catalogue content
- **WHEN** the ski school catalogue is listed
- **THEN** it has exactly two items, "Ski garden" and "Ski school", with unique ids

### Requirement: Ski garden dimensions

The ski garden SHALL have a footprint of 40 m long and 20 m wide, a conveyor belt of 30 m along one long side inside the footprint, at least 3 ski-through boards, and a maximum ground gradient of 30 %.

#### Scenario: Garden data
- **WHEN** the ski garden item is read
- **THEN** its footprint is 40 × 20 m, its conveyor is 30 m long and its maximum gradient is 0.30

### Requirement: Ski school data

The ski school SHALL have a footprint of 16 × 10 m, 2 storeys, a starting count of 3 instructors, a minimum of 3 and a maximum of 10 instructors.

#### Scenario: School data
- **WHEN** the ski school item is read
- **THEN** it starts with 3 instructors and allows 3 to 10
