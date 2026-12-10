# guest-reviews Specification

## Purpose

TBD - created by archiving change game-play-guest-reviews. Update Purpose after archive.

## Requirements

### Requirement: One review per departing group

When a visitor group leaves the resort for good (a day visitor group going home, a stay group at the end of its stay or when it ends the stay early), exactly one member of the group SHALL write a review. The writer MUST be chosen deterministically from the group. A group that leaves the resort the day it arrives without any day rating MUST NOT write a review.

#### Scenario: Day visitors go home
- **WHEN** a day visitor group of three goes home in the evening
- **THEN** the feed gains exactly one review, written by one of the three

#### Scenario: Stay group within a stay
- **WHEN** a stay group goes to its accommodation on the second night of a five-night stay
- **THEN** no review is written

#### Scenario: Same review every run
- **GIVEN** the same save and the same commands
- **WHEN** the game runs at normal speed and, separately, at the fastest speed
- **THEN** the same reviews are written with the same writers, stars and sentences

### Requirement: Review contents

A review SHALL hold the writer's name, skill level and budget, whether they were a stay guest or a day visitor, the number of days of the visit, the stars, the sentence, the main topic and, when it has one, the place it names, and the game date it was written.

#### Scenario: Review fields
- **WHEN** Lena K., an intermediate standard-budget stay guest, ends a four-day stay
- **THEN** her review shows "Lena K.", Intermediate, Standard, Stay guest, 4 days, its stars, its sentence and the date

### Requirement: Stars follow the visit rating

The stars of a review SHALL follow the writer's visit rating: below 20 → 1 star, 20–39 → 2, 40–59 → 3, 60–79 → 4, 80 and up → 5.

#### Scenario: Unhappy visit
- **WHEN** the writer's visit rating is 34
- **THEN** the review has 2 stars

#### Scenario: Excellent visit
- **WHEN** the writer's visit rating is 86
- **THEN** the review has 5 stars

### Requirement: The sentence matches the experience

The sentence SHALL be chosen from templates by star band and by the writer's visit tally: reviews of 1–3 stars lead with the topic with the largest negative sum, reviews of 4–5 stars lead with the topic with the largest positive sum, and the place of that topic MUST be named when it has one. A review whose tally is empty MUST use a neutral template for its star band. The template MUST be chosen deterministically.

#### Scenario: Queues spoiled the visit
- **GIVEN** a writer with visit rating 30 whose largest negative topic is Lifts & queues at the Dorfbahn
- **WHEN** the review is written
- **THEN** it has 2 stars, its topic is Lifts & queues, and its sentence names the Dorfbahn

#### Scenario: Great runs
- **GIVEN** a writer with visit rating 84 whose largest positive topic is Pistes on the Wiese
- **WHEN** the review is written
- **THEN** it has 5 stars, its topic is Pistes, and its sentence names the Wiese

#### Scenario: Nothing happened
- **GIVEN** a writer with visit rating 55 and an empty tally
- **WHEN** the review is written
- **THEN** it has 3 stars, a neutral sentence and no place

### Requirement: Bounded, saved feed

The feed SHALL keep the latest 200 reviews; when a new review would exceed that, the oldest MUST be dropped. The feed MUST be saved and restored. An older save MUST load with an empty feed.

#### Scenario: Full feed
- **GIVEN** a feed of 200 reviews
- **WHEN** a new review is written
- **THEN** the feed still holds 200 reviews and the oldest is gone

#### Scenario: Save and load
- **GIVEN** a feed of 57 reviews
- **WHEN** the game is saved and loaded
- **THEN** the feed holds the same 57 reviews in the same order

### Requirement: Guest reviews panel

The Resort menu SHALL have an entry **Guest reviews** that opens the Guest reviews panel. The panel MUST be anchored to the left screen edge between the top HUD row and the bottom bar, MUST close with its Close button, a tap outside it or Escape, MUST scroll by drag, mouse wheel or scrollbar, and MUST update while open. It shows the average stars (one decimal) and the number of reviews for the current filter, then the reviews, newest first.

#### Scenario: Open the panel
- **WHEN** the player opens the Resort menu and chooses Guest reviews
- **THEN** the menu closes and the Guest reviews panel shows the average stars, the count and the newest review first

#### Scenario: No reviews yet
- **WHEN** no group has left the resort yet
- **THEN** the panel says that no guest has written a review yet

#### Scenario: New review while open
- **WHEN** a review is written while the panel is open
- **THEN** it appears at the top and the average and count update

### Requirement: Guest reviews panel is touch-ready

Every control in the Guest reviews panel (filters, filter options, Show me, Clear filters, Close) SHALL be at least 44×44 px and work with a single tap or click. No information in the panel MUST depend on hover, and no action MUST need a right-click or a keyboard shortcut.

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open the panel, change every filter, use Show me and close the panel

### Requirement: Filters

The panel SHALL filter the reviews by stars (all, or 1 to 5), skill level (all, or one level), budget (all, or one budget) and topic (all, or one topic). Filters MUST combine, and the average and count MUST follow the filter. When no review matches, the panel MUST say so and offer a control that clears the filters. Filters are not saved.

#### Scenario: Only one-star reviews
- **GIVEN** a feed with 12 one-star reviews out of 80
- **WHEN** the player chooses the 1-star filter
- **THEN** 12 reviews are listed and the average is 1.0

#### Scenario: Combined filter
- **WHEN** the player chooses topic Lifts & queues and skill level Beginner
- **THEN** only beginners' reviews about lifts and queues are listed, and the average is theirs

#### Scenario: Nothing matches
- **WHEN** no review matches the chosen filters
- **THEN** the panel says no reviews match and shows a Clear filters button that restores all reviews

### Requirement: Show me from a review

A review that names a lift, slope or building that still exists SHALL have a Show me button that moves the camera to it and selects it, opening its details panel. A review whose place no longer exists MUST show the name it was written with and no Show me button.

#### Scenario: Show the lift
- **WHEN** the player taps Show me on a review that names the Dorfbahn
- **THEN** the camera moves to the Dorfbahn's base station and the Dorfbahn's details panel opens

#### Scenario: Demolished lift
- **GIVEN** a review that names a lift that has since been demolished
- **WHEN** the panel shows it
- **THEN** the sentence keeps the lift's name and the review has no Show me button
