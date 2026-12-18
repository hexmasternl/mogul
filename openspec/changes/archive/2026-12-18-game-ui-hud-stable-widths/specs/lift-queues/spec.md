## ADDED Requirements

### Requirement: Wait badge keeps its width

A wait badge's text SHALL reserve the width of its `00 min` template, measured with the widest digit of its font, so the badge's width MUST NOT change while the wait changes between 5 and 99 min. A wait wider than the template grows the badge once, and the badge keeps that width while it exists.

#### Scenario: Wait gains a digit
- **WHEN** a lift's wait goes from 9 min to 12 min
- **THEN** its badge reads "12 min" and its width stays the same
