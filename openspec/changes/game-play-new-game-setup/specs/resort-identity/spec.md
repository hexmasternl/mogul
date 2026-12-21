# Spec Delta

## MODIFIED Requirements

### Requirement: Every game has a resort identity

Every running game SHALL have a resort identity made of a **name** and a **slug**. A new game started from the New game screen MUST start with the name in its resort name field. That field's suggested name MUST be "New Resort" when no saved resort uses the slug `new-resort`, and otherwise "New Resort 2", "New Resort 3", … , the first whose slug no saved resort uses, so the suggested name can always be started. The slug MUST be the one derived from the name.

#### Scenario: New game, no saves
- **WHEN** the player starts a new game with the suggested name and no saved resorts exist
- **THEN** the resort is named "New Resort" with slug `new-resort`

#### Scenario: New game, name in use
- **WHEN** the player starts a new game with the suggested name and a saved resort already uses `new-resort`
- **THEN** the resort is named "New Resort 2" with slug `new-resort-2`
