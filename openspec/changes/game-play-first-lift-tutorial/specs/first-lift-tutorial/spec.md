## ADDED Requirements

### Requirement: Starts on a new game

When the player starts a new game and the "Tutorial on new games" preference is On, the first-lift tutorial SHALL start at step 1 as soon as the Game scene is shown. With the preference Off it MUST NOT start. Continuing a saved game MUST NOT start it.

#### Scenario: First new game
- **GIVEN** a first launch with default settings
- **WHEN** the player chooses New game
- **THEN** the game opens with the guide card at "Step 1 of 9"

#### Scenario: Preference off
- **GIVEN** Tutorial on new games is Off
- **WHEN** the player chooses New game
- **THEN** no guide card is shown

### Requirement: Nine steps in order

The first-lift tutorial SHALL have these steps, in this order, each completed by the named action and highlighting the named control:

| # | Title | Completed by | Highlight | Show me |
|---|---|---|---|---|
| 1 | Look around | the camera is panned, rotated, zoomed or tilted by any input | the on-screen camera controls | no |
| 2 | Open the build menu | the build row is opened | the Build button | no |
| 3 | Choose a lift | a lift type is chosen and its build tool starts | the Lifts option, then the Button lift card | no |
| 4 | Place the base station | the base station of a lift is confirmed | the tool's Confirm button | base station spot |
| 5 | Place the top station | a lift is built | the tool's Confirm button | top station spot |
| 6 | Draw a slope | a slope is built | the Slopes option | slope start and end |
| 7 | Build an apartment | an apartment, hotel or parking lot is built (what makes the resort ready) | the Accommodation option | apartment spot |
| 8 | Open the resort | the resort is set open to public | the Resort pill, then the Open to public switch | no |
| 9 | Start the clock | the game speed is set to anything but paused | the Play button | no |

Any lift type MUST count for steps 3 to 5. A lift built without a separate base station confirmation (a build tool with another flow) MUST complete step 4 and step 5 together. Camera movement by keyboard, mouse, touch or on-screen controls MUST all count for step 1.

#### Scenario: Whole run
- **WHEN** the player moves the camera, opens the build menu, builds a Button lift, a slope from its top to its base and an apartment, opens the resort and presses Play
- **THEN** the run passes steps 1 to 9 in order and shows the closing card

#### Scenario: Chairlift counts
- **WHEN** at step 3 the player builds a Double chairlift instead of a tow lift
- **THEN** steps 3, 4 and 5 complete and step 6 becomes current

#### Scenario: Cancelled lift does not count
- **WHEN** at step 5 the player cancels the lift tool after confirming the base station
- **THEN** step 5 stays current

### Requirement: Step texts

Each step SHALL have a short title and an instruction of one or two sentences that names the control by the label the player sees and says what to do with it, for example step 4: "Tap the ground at the foot of the slope to place the base station, then choose Confirm." Texts MUST NOT mention a mouse button, hover or keyboard key as the only way to act.

#### Scenario: Touch-safe wording
- **WHEN** any step's instruction is shown
- **THEN** it names an action that works by tap or click and does not require hover, right-click or a key

### Requirement: Suggested beginner spot

The tutorial SHALL use one fixed suggested spot on the committed base map near the start village: a base station spot, a top station spot that together form a valid Button lift line, a slope corridor from the top spot back to the base spot that gives a green or blue slope, and a valid apartment spot near the village. These spots are advice for Show me only.

#### Scenario: Spot is valid on a new game
- **GIVEN** a new game on the base map
- **WHEN** a Button lift is built from the suggested base spot to the suggested top spot
- **THEN** the lift line is valid and the build completes

### Requirement: Closing card

After step 9 the tutorial SHALL show a closing card titled "Your first guests are on their way", with short pointers to setting lift pass prices (Resort menu, Lift passes) and to research (Resort menu, Research), and a **Finish** button at least 44×44 reference pixels. The closing card waits for nothing but Finish, and it has no Skip tutorial button.

#### Scenario: Closing card
- **WHEN** step 9 completes
- **THEN** the card shows the closing title, the two pointers and Finish

#### Scenario: Finish ends the tutorial
- **WHEN** the player chooses Finish
- **THEN** the guide card is removed and the tutorial is over
