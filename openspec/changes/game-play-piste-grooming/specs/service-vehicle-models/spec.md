## ADDED Requirements

### Requirement: Winch groomer model

The winch groomer SHALL use the piste groomer model with a winch on its rear deck: a cable drum and a boom arm reaching up behind the cab, so it is told apart from a standard groomer at the default camera distance. It MUST keep the piste groomer's size limits, use the shared palette, and stay within 3,500 triangles at the detailed level and 30% of that at the simplified level.

#### Scenario: Told apart
- **WHEN** a piste groomer and a winch groomer stand side by side at the default camera distance
- **THEN** the winch groomer's boom arm is visible and the piste groomer has none

#### Scenario: Budget
- **WHEN** the detailed winch groomer is drawn
- **THEN** it uses at most 3,500 triangles
