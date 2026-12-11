## MODIFIED Requirements

### Requirement: Nightly value per type

A lodging building's nightly value per guest SHALL follow its type, its stars and, for chalets, its size, from the nightly value tables in the balance file. The shipped values are:

| Stars | Small chalet | Medium chalet | Large chalet | Guesthouse | Hostel |
| --- | --- | --- | --- | --- | --- |
| ★ | — | — | — | Tl 35 | Tl 35 |
| ★★ | Tl 40 | Tl 55 | Tl 75 | Tl 45 | Tl 45 |
| ★★★ | Tl 50 | Tl 75 | Tl 110 | Tl 70 | Tl 60 |
| ★★★★ | Tl 65 | Tl 100 | Tl 150 | Tl 110 | — |
| ★★★★★ | Tl 80 | Tl 130 | Tl 200 | — | — |

#### Scenario: Three-star hostel
- **WHEN** a hostel has 3 stars
- **THEN** its nightly value is Tl 60 per guest

#### Scenario: Bare small chalet
- **WHEN** a Small chalet has no options enabled
- **THEN** its nightly value is Tl 40 per guest

#### Scenario: Built-out small chalet
- **WHEN** a Small chalet has every option enabled
- **THEN** its nightly value is Tl 80 per guest

#### Scenario: Five-star chalet
- **WHEN** a Large chalet has 5 stars
- **THEN** its nightly value is Tl 200 per guest
