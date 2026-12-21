# Spec Delta

## Purpose

Sandbox games: a free building mode with unlimited money, every feature and area open from the start, and no debt or bankruptcy, while the rest of the simulation runs as in a Career game.

## ADDED Requirements

### Requirement: Money is never charged

In a Sandbox game, building, upkeep, wages, research, land and every other expense SHALL never lower the balance, and every build, purchase or hire that needs money MUST be allowed. Income and expenses MUST still be recorded in the finance records so the Finance and Statistics panels show what the resort earns and costs.

#### Scenario: Expensive build
- **WHEN** the player confirms a Cable car in a Sandbox game
- **THEN** it is built, the balance does not change, and the cost appears as a construction expense in the finance records

### Requirement: Money pill reads Unlimited

In a Sandbox game, the HUD money pill SHALL read "Unlimited" instead of a balance, and price labels in build cards and previews MUST still show prices.

#### Scenario: HUD
- **WHEN** a Sandbox game is running
- **THEN** the money pill reads "Unlimited" and a T-bar preview shows its price

### Requirement: Everything available and unlocked

A Sandbox game SHALL start with every feature available, every research project invented and every mountain area unlocked. The Research panel MUST say research is not needed in Sandbox, and the Land panel MUST show every area as owned.

#### Scenario: Build menu
- **WHEN** the player opens the build menu in a new Sandbox game
- **THEN** no item shows a research lock, and the Gondola and Cable car can be built

#### Scenario: Whole map open
- **WHEN** a new Sandbox game starts
- **THEN** no area of the map is locked or fogged

### Requirement: No debt in Sandbox

Debt rules, bank loans and bankruptcy SHALL not apply in a Sandbox game: no overdraft interest, no debt warnings, no rescue loan and no administration. The Bank panel MUST say loans are not needed in Sandbox.

#### Scenario: No warnings
- **WHEN** a Sandbox game runs a whole season
- **THEN** no debt, bankruptcy or administration notification appears

### Requirement: The rest of the game runs normally

Apart from money, availability and debt, a Sandbox game SHALL simulate as a Career game on Normal difficulty: visitors, reputation, weather, lift wear and breakdowns, staff and milestones. Milestone Taler rewards are recorded as income without changing the balance.

#### Scenario: Visitors still judge the resort
- **WHEN** a Sandbox resort sets a lift pass price far above what visitors accept
- **THEN** visitors refuse it as in a Career game

### Requirement: No first-lift tutorial in Sandbox

The first-lift tutorial SHALL NOT start in a Sandbox game.

#### Scenario: Tutorial skipped
- **WHEN** a new Sandbox game starts
- **THEN** no tutorial step is shown
