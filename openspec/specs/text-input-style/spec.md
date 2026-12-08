# text-input-style Specification

## Purpose

Defines how every single-line text input in the game UI looks: its hit-target height, the alignment of typed and placeholder text, and its focus state, applied to all text inputs without per-panel styling.

## Requirements

### Requirement: Text input text is left-aligned and vertically centred

Every single-line text input in the game UI SHALL show its text left-aligned horizontally and centred vertically within the input box. This SHALL hold for typed text and for placeholder text, both while the input is idle and while it has keyboard focus.

#### Scenario: Resort name text is centred

- **WHEN** the player opens Resort settings and the resort name field shows a name
- **THEN** the name starts at the left of the field, after its padding
- **AND** the vertical centre of the text lies within 1 reference pixel of the vertical centre of the field's input box

#### Scenario: Price fields follow the same alignment

- **WHEN** the player opens the Lift passes panel or the details panel of an accommodation building
- **THEN** the text in each price field is left-aligned and vertically centred in its input box

#### Scenario: Placeholder text is centred

- **WHEN** a text input is empty and shows placeholder text
- **THEN** the placeholder text is left-aligned and vertically centred in the input box

### Requirement: Text inputs keep their size and alignment when focused

A text input SHALL be at least 44 reference pixels tall, idle and focused. When it gains keyboard focus it SHALL show a 3 px `brand` border instead of its 1 px idle border, and its text SHALL NOT move: the input box keeps its outer size and the text keeps its position.

#### Scenario: Focus does not move the text

- **WHEN** the player clicks or taps the resort name field so that it gains focus
- **THEN** the field shows a 3 px border in the `brand` colour
- **AND** the field's outer size is the same as before it gained focus
- **AND** the text's position differs by no more than 1 reference pixel from its position before focus

#### Scenario: Inputs meet the hit target

- **WHEN** any text input in the game UI is shown
- **THEN** its input box is at least 44 reference pixels tall

### Requirement: New text inputs get the shared style automatically

The shared text input look (height, padding, border, colours, focus state and alignment) SHALL apply to every single-line text input in the game UI, without styling specific to a panel. A panel MAY set an input's width and margins only.

#### Scenario: A text input without panel styling

- **WHEN** a text input is added to any game UI panel without a panel-specific style
- **THEN** it shows the shared look: at least 44 reference pixels tall, left-aligned and vertically centred text, and the 3 px `brand` border on focus
