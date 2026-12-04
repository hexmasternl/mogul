## REMOVED Requirements

### Requirement: Flattening is free for now

**Reason**: Terrain edits now cost money (build-costs "Terrain edit price follows its size"): Confirm charges the flatten's price, shown with its earthworks and clearing parts in the step bar, and is disabled when the balance cannot pay it (build-costs "Cannot build without the money").

**Migration**: None for players or saves. Code that applies a flatten goes through `GameSession.Flatten(plan, quote)`, which charges the quote in the same call.
