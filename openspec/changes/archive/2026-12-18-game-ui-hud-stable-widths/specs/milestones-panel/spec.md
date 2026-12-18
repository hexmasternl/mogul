## MODIFIED Requirements

### Requirement: Unclaimed badge

While one or more completed milestones are unclaimed, the Goals pill SHALL show a badge with their number as text. With none, the badge MUST be hidden. The badge MUST NOT rely on colour alone. Above 99 unclaimed milestones, the badge MUST read `99+`.

#### Scenario: Two waiting
- **WHEN** two milestones are completed and unclaimed
- **THEN** the Goals pill shows a badge reading "2"

#### Scenario: More than 99 waiting
- **WHEN** 120 milestones are completed and unclaimed
- **THEN** the Goals pill shows a badge reading "99+"

## ADDED Requirements

### Requirement: Goals badge keeps its width

While shown, the Goals badge SHALL reserve the width of its `00` template, measured with the widest digit of its font, so the Goals pill's width MUST NOT change while the count changes between 1 and 99. Showing or hiding the badge, and the count first going above 99, are the only count changes that may change its width.

#### Scenario: Count gains a digit
- **WHEN** the unclaimed count goes from 9 to 10
- **THEN** the Goals pill's width stays the same
