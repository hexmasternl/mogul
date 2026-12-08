# Proposal

> GitHub issue: [#51 [Game] - Chalets, guesthouses and hostels: accommodation for every budget](https://github.com/hexmasternl/mogul/issues/51)

## Why

The resort can only offer apartments today (hotels exist as assets but have no build tool). `docs/accomodations.md` §2 and game plan §8 call for chalets, guesthouses and hostels, and §6 says visitors book by budget: an economy visitor wants a cheap hostel bed, a luxury group a private chalet. Without them the player cannot serve the cheap end of the market or offer a premium private house, and the resort value's budget match for accommodation stays one-sided.

## What Changes

- **9 new designs**, 3 per type, each with a stable id, footprint, levels, guest capacity, included services, and a build and running cost in the price list:
  - Chalet Small / Medium / Large: 6 / 8 / 12 guests, valley and mountain.
  - Guesthouse Small / Medium / Large: 6 / 10 / 15 rooms (12 / 20 / 30 guests), breakfast included, valley only.
  - Hostel Small / Medium / Large: 24 / 48 / 80 dormitory beds, valley only.
- **Placement like apartments:** ground up to 15° and 3 m drop under the footprint, floor at the highest point on poles, trees under the footprint removed, no overlap with other buildings. Guesthouses and hostels add "outside the valley".
- **Accommodation picker:** the Accommodation build tool shows its designs grouped by type (Apartments, Chalets, Guesthouses, Hostels) and places any of them with the same preview, rotate, Place, Back and Cancel flow.
- **Options and stars per type:** chalets (sauna, hot tub, private chef, grocery delivery; 2–5★), guesthouses (half board, sauna, ski room, pet-friendly; 1–4★), hostels (bar, après-ski bar, ski room, laundry; 1–3★, the §5 cap).
- **Nightly value per type** from the §6 table: chalet for 8 ÷ 8, hostel bed, and the hotel double room ÷ 2 for guesthouses. Pricing, refusals and stay income work as for apartments and hotels.
- **Visitor budgets per type:** every stay group gets a budget drawn from its accommodation's budget mix (hostel economy; guesthouse economy and standard; chalet premium and luxury; apartments and hotels by variant). The resort value counts lodging beds in the matching budget class.
- **Models** in the alpine style with LODs and the four snow levels.
- **Details panel** shows the new types' accommodation facts and the budgets the building suits.
- **Saving:** new buildings, options, prices and the group budget are saved; the save format goes up one version and older saves load unchanged (groups without a budget get one from their accommodation).

## Capabilities

### New Capabilities

- `lodging-catalogue`: the chalet, guesthouse and hostel designs: ids, capacity, footprint, levels, included services, prices, budget mix and where each may stand.
- `lodging-placement`: where a chalet, guesthouse or hostel can stand and how it sits on the ground.
- `lodging-models`: how the 9 designs look in the world (style, readability, LODs, snow).
- `lodging-guests`: stars, options and nightly value per lodging type, the visitor budget each type attracts, the resort-value bed class, and saving built lodging.

### Modified Capabilities

- `apartment-build-tool`: the design choice becomes an accommodation choice grouped by type and includes the lodging designs; the validity text names any building.
- `accommodation-options`: lodging options per type, and the star rule with a per-type lowest and top star.
- `accommodation-pricing`: nightly price for every accommodation, not only apartments and hotels.
- `visitor-arrivals`: stay guests may stay in any accommodation type, and each stay group has a budget.
- `structure-details`: accommodation facts for every accommodation type, plus the budgets it suits.

## Impact

- **Code:** new `Mogul.Simulation.Accommodation.Lodging` (catalogue, placement, registry, build command) and a `StructureKind.Lodging`; `DefaultPrices`; `AccommodationOptionTable` and `StarRating` (per-type star range); `NightlyValue`; `GameSession.Accommodation` and visitor world accommodation list; `VisitorGroup` budget and the generator; `AccommodationProvider` bed supply; `ApartmentBuildTool` / `ApartmentDesignPicker` generalised to accommodation; `AccommodationDetailsContent`; selection and details registration; save snapshot and `SaveFormat.Current`.
- **Content:** 9 models and prefabs under `game/Assets/Mogul/Content/Models`, with snow variants and LODs.
- **Docs:** `docs/accomodations.md` gets a *Chalets, guesthouses and hostels* section like *Holiday apartments*.
- **Related changes:** `game-research-tree` / `game-play-research-panel` (locks: these types start unlocked here), `game-visitor-park-evaluation` (bed supply and feature availability; whichever lands second adds the lodging beds to the other's bed source).

## Assumptions & open questions

- Sizes, footprints, prices and option costs are first balancing values within the §2 ranges.
- Chalets are let per bed like apartments; several groups may share one. *Open:* should a chalet host only one party at a time?
- The new types have no Regular/Luxurious variants; the type sets the star range.
- Guesthouses use the hotel double room values ÷ 2 for their nightly value (§6 has no guesthouse column).
- All three types are available from the start. *Open:* once research locks exist, should the chalet become a Hospitality research item while guesthouse and hostel join the start set (§2)?
- Out of scope: the full quality score and per-type minimum requirements (§5), room mixes and room standards, staff, renovations, mountain huts, campsites, aparthotels, a hotel build tool.
