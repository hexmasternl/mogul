# Proposal

> GitHub issue: [#97 [Game] - Picture cards for buildable elements in the build pickers](https://github.com/hexmasternl/mogul/issues/97)

## Why

Every build picker shows its buildable elements as text-only cards, and the three pickers (lifts, accommodation, services) each style their cards differently and with different sizes. The player can't see what an element looks like before placing it, and, apart from the retail cards, can't see what it costs until placement has started. Choosing what to build is one of the most frequent actions in the game (game plan §8, MVP build flow §15), so it should be quick to compare options at a glance.

## What Changes

- **One shared build card** used by every build picker: one fixed size for all cards in all pickers, a name header, a square picture of the element, a translucent `dusk` overlay over the bottom of the picture with up to three lines of key facts in white text, and the price below the picture.
- **Facts per category** in the overlay: accommodation shows guests, size (levels and footprint) and features; lifts show riders per carrier, capacity and length range; service buildings, food & drink, retail, ski school and the parking lot show their capacity or offer, footprint and where they may stand. Facts that don't fit end with "+N more".
- **Price on the card** from the build price list: buildings show their build cost (`Tl 120,000`), lifts show the price of their shortest valid line (`from Tl 85,000`). A price the player cannot afford is shown in the `invalid` colour with a "Not enough money" caption; the card can still be chosen.
- **Thumbnails**: an editor step renders a square picture of every buildable element from its existing prefab and stores it as a texture; a card without a thumbnail shows a placeholder, never an empty box.
- **States keep working** on the new card: focused/selected, disabled with its caption (for example "Place a ski garden first"), and research-locked with lock icon, caption and Open Research.
- **Layout**: each picker lays its cards out in a wrapping, scrolling grid; accommodation keeps its section headings.
- The lift type choice drops its text icon for the picture; the apartment card lists its services as far as they fit.

Out of scope: the build row tiles (Slopes, Lifts, Accommodation, Services), the slope and terrain tools, the details panel of placed objects, new elements and price changes. Pickers added by open changes (leisure, terrain park, roads, snowmaking) are expected to use the build card once both have landed; this change does not edit those changes.

## Capabilities

### New Capabilities

- `build-cards`: the shared card every build picker uses for its elements: size, layout, picture, facts overlay, price and affordability, disabled and locked states, and mouse, touch and keyboard use.
- `build-thumbnails`: the square pictures of buildable elements, rendered from their prefabs in the editor, with a placeholder fallback and a check that every catalogue element has one.

### Modified Capabilities

- `tow-lift-build-tool`: the type choice shows each lift type as a build card with its picture and minimum price, instead of an icon.
- `apartment-build-tool`: the accommodation choice shows build cards; the services line lists as many services as fit and ends with "+N more".

## Impact

- **UI code**: a new build card component (UXML, USS, C#) under `game/Assets/Mogul/UI/Build/`; `TowLiftTypePicker`, `ApartmentDesignPicker` and `ServicePicker` (and the cards built by `RetailIssueText`, `ServiceBuildTool` and the ski school mode) switch to it; `Build.uss` card styles for the three pickers are replaced by one set.
- **Economy**: a read-only "card price" helper on top of `PriceList` / `CostCalculator` (build cost for buildings, shortest-line quote for lifts); no prices change.
- **Editor**: a thumbnail baker next to `BuildingImpostorBaker`, writing textures under `Content/UI/` (or `Resources`), plus an edit-mode check for missing thumbnails.
- **Tests**: existing picker tests that look up card labels by name need updating; new edit-mode tests for card layout, price text, states and thumbnail coverage.
- **Overlap**: `game-play-research-panel` also modifies `tow-lift-build-tool` "Start from the build menu" (and defines `research-locks`); whichever lands second must merge the two texts. `game-play-leisure-buildings`, `game-play-terrain-park`, `game-play-parking-roads-shuttle` and `game-play-snowmaking` describe card contents for their pickers that the build card can show.
- **MVP**: fits the build flow (§15), though it goes beyond the minimum MVP look.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** thumbnails are rendered from the existing in-game prefabs (one fixed three-quarter camera angle, sky-gradient background, Day lighting) in the editor and shipped as textures, not drawn by hand and not rendered live at runtime.
- **Assumption:** the overlay "blue" is the design-system `dusk` token at about 85 % opacity with `snow` text; `piste-blue` is not used because it means "easy piste".
- **Assumption:** a lift's minimum price is two stations plus the type's minimum length times its price per metre, with no trees. Buildings show their build cost without clearing and without "from", as the retail cards already do; clearing appears in the placement price.
- **Assumption:** cable car cards keep the capacity "at 2 km" (`tow-lift-build-tool` "Cable car capacity in the type choice").
- **Assumption:** the card updates its affordability when the balance changes while a picker is open.
- **Assumption:** card size is 200 × 280 reference pixels (200 × 200 picture, header and price rows), scaled with the UI scale; the overlay holds at most three lines.
- **Open:** should the build row tiles (Slopes, Lifts, …) also get pictures later?
- **Open:** should the full feature list of a luxurious design be reachable somewhere before placement (for example in the placement step bar), now that the card shows "+N more"?
