# Design

## Context

What exists on `development` today:

- `slope-network` (`Mogul.Simulation.Slopes`): built slopes with a start zone, an end zone, a centre line (`SlopeCentreLine`), an outline (`SlopeOutline`), a width of 15–80 m and a profile (`SlopeProfile`) with segment steepness and the colour from the steepest 30 m stretch.
- `visitor-movement` and `VisitorSystem.Agents`: at a zone, `ChooseOnMountain` picks a slope edge by skill and colour; on a slope the visitor follows the centre line with a lateral offset spread over the width.
- `visitor-arrivals` (`VisitorSystem.Generator`): sport is drawn as 75 % ski, 25 % snowboard. There are no preferences and no per-visitor satisfaction.
- `resort-value` (`Mogul.Simulation.Economy.ResortValue`): eight factors, 21 segments (skill × budget, plus freeriders), weights renormalised over available factors.
- `running-costs` books whole-Taler amounts per game hour into the `Ledger`; `build-costs` prices builds through `DefaultPrices` and charges on Confirm.
- `slope-creator` and `service-build-tool` set the patterns for a build-row option with steps, a preview, Smaller / Larger and Confirm / Cancel; `object-details-panel` and `structure-details` set the details panel pattern.
- There is no grooming system and no slope removal tool yet.

## Goals / Non-Goals

**Goals:**
- A park lives on an existing slope and changes nothing in the slope network, so routing, loop rules and network checks stay untouched.
- Park behaviour is deterministic in simulated time and saved.
- The effect on the resort is small and targeted: one factor for one profile, and the snowboard share.

**Non-Goals:** research unlock, groomer vehicles, falls and injuries, a separate park slope type, trick variety beyond the listed poses, crowding inside the park.

## Decisions

### 1. A park is a lane on a stretch of a slope, not a slope of its own

The park is stored as `(slopeId, side, fromDistance, toDistance, width)` along the slope's centre line. The lane polygon is computed from the centre line and the slope's half-width: the lane runs from the slope edge on its side inwards by `width`. Validity checks reuse `SlopeProfile` steepness over the stretch.

*Alternative:* a park as a new slope kind with its own start and end zone. Rejected for now: it needs changes to the network, routing, loop rules and network validation, and the issue asks for a park zone drawn on a slope. It stays an open question for large stand-alone parks.

### 2. Riding the park is a lateral offset plus feature events

When a visitor starts down a slope, the agent draws once whether it rides the park (spec: 70 % novice-and-up snowboarders, 25 % intermediate-and-up skiers). Over the park stretch, a park rider's lateral offset is clamped to the lane centre; everyone else's offset is clamped to the free part of the slope. Feature use is an event at the feature's distance along the centre line: the agent switches to the matching animation state for the feature's duration and follows a fixed flight or slide path. Speed along the slope is unchanged, so lift and slope timings stay as they are. The park counts feature uses and park runs per day for shape decay and the details panel.

*Alternative:* a preference weight per visitor ("snow park" from `docs/visitors.md`). Rejected for now: visitors have no preferences in code yet; the sport and level rule gives the same picture with less data. It can be replaced by preferences later without changing the specs' outcome shares much.

### 3. Shape and shaping without the grooming system

Shape is a number per park; it drops 8 per day and 1 per 25 feature uses. Shaping happens at 02:00 for parks due on their plan and books `2,000 + 10 × lane metres` Taler once through running costs (as its own line so the finance panel of #46 can later categorise it). When grooming lands, shaping can move to the groomer garage behind the same plan setting.

*Alternative:* tie shaping to the planned groomer garage. Rejected: it would block the park on a system that does not exist yet.

### 4. Rating and valuation

The rating formula is in the `terrain-park` spec. The resort-value factor is the best open park's rating, not a sum, so many small parks do not beat one good one. A new freestyle profile (6 %, taken from intermediate 3 %, advanced 2 %, expert 1 %) weighs it at 0.25 with the other default weights scaled by 0.75; no other segment weighs it. This keeps the effect of the park visible but bounded, and leaves the existing worked examples for other segments unchanged except for the shares. `docs/resort-value.md` §2 to §5 and §9 are updated with the new shares and the factor.

If `game-visitor-park-evaluation` lands first, the terrain park becomes a feature in its feature-availability catalogue (available from the start) and the factor follows its "not available yet" rule; if this change lands first, that change picks the park up.

*Alternative:* let every snowboarder segment weigh the park. Rejected: segments are skill × budget, not sport; adding a sport axis would double the segment table.

### 5. Snowboard share

The generator's fixed 25 % becomes `0.25 + 0.10 × factor / 100`, reading the Terrain park factor when the day's arrivals are drawn. This makes a good park visible in who arrives without a new arrival formula.

### 6. Build tool and placement

The tool has three steps (slope, lane, features) built on the slope-creator and service-build-tool patterns. Handles move along the centre line only (projected from the pointer or touch point), so the lane can never leave the slope. Features snap to the lane's centre line and point downhill; on touch the preview follows the lane point nearest the screen centre and can be dragged. Lane and feature prices come from `DefaultPrices`.

### 7. Look and animation

Feature models and lane markers follow the low-poly design system. Freestyle clips (air, slide, land, halfpipe hit) are added to the shared visitor rig, so all 20 characters get them; they go through the existing GPU animation path so the drawing budget of `visitor-character-animation` still holds.

### 8. Saving

A new park section in the snapshot: per park the slope id, side, stretch, width, open state, shape, plan, the every-other-night flag and the features (kind, distance along the lane). `SaveFormat.Current` goes up by one (the next free version when this is implemented, as several open changes also bump it); the migration adds an empty park list.

## Risks / Trade-offs

- [Slopes can't be edited or removed yet] → The park follows its slope's id; the "parks follow their slope" requirement is implemented now and tested with a direct removal call, so it holds when slope removal arrives.
- [Halfpipe needs 12°–20° over 120 m, which may be rare on generated terrain] → Values are tunable; the reason text tells the player what is wrong.
- [Segment shares change, so existing worked examples and tests of resort value shift slightly] → Update `docs/resort-value.md` §9 and the affected tests in the same task.
- [Several open changes bump `SaveFormat.Current`] → Take the next free version at implementation time.
- [Many visitors animating jumps at once] → The freestyle clips use the same instanced animation path and frame budget; park riders are a small share of visitors.

## Open Questions

- Should a later version add a stand-alone park slope with its own zones for large parks?
- Should park riders fall and get hurt more often once injuries (#54) exist?
- Should shaping move to the groomer garage and vehicles when grooming lands, and should the research node `research.snow.terrain-park` then lock the park tool?
