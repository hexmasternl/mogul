# Proposal

> GitHub issue: [#54 [Game] - Injuries and ski patrol rescues](https://github.com/hexmasternl/mogul/issues/54)

## Why

The Rescue station and the Medical centre can be built, but they do nothing: their details panel only lists vehicles. `docs/emergency-services.md` §2 makes injuries, mountain rescue and medical care a service the player has to plan: where rescue stations stand and how many patrollers work there decides how fast injured visitors are helped, and slow rescues cost reputation. This change gives both buildings their gameplay, following the pattern the maintenance mechanics already set (hire at a building, daily wage, snowmobile ride, claimed jobs, saving).

## What Changes

- **Injuries:** on every slope run a visitor has a small chance to be injured at a random point along it. The base chance is multiplied by: the slope's colour against the visitor's skill (at their hardest colour ×2.5, one colour below ×1, two or more below ×0.6), beginners ×1.5, heavy snowfall (≥ 2 cm/h) ×1.3, an exposed slope with effective avalanche danger 3 or more ×1.5 (only once `game-play-avalanche-control` is in, 1.0 until then), and a per-slope surface factor that is 1.0 until a snow-surface model (ice, moguls) exists. Tuned to about 2 injuries per 1,000 skier days in a typical resort.
- **Severity:** 60% minor, 40% moderate. A minor injury: the visitor finishes the run at half speed, stops skiing for the day and goes home, walking via a built medical centre for treatment. A moderate injury: the visitor lies where they fell until rescued; the rest of their group stops skiing for the day.
- **Ski patrol:** the player hires patrollers at a rescue station (at most 2 per station, Tl 200 per game day each) and dismisses them with Confirm / Cancel. On an alarm the nearest free patroller rides their snowmobile with rescue sled straight over the terrain at 30 km/h to the injured visitor, treats and loads them (10 game minutes), rides to the nearest built medical centre (or, without one, back to their own station, where a valley ambulance takes over), hands the patient over (5 game minutes), and then takes the next waiting rescue nearest to them or rides back.
- **No patrol:** an injury that happens while no patroller is employed is handled by a valley rescue team that reaches the visitor after 60 game minutes and takes them away.
- **Medical centre:** treats moderate patients for 2 game hours and minor walk-ins for 30 game minutes and books an insurance fee per patient (Tl 400 moderate, Tl 80 minor). After treatment the visitor goes home; a moderately injured stay guest ends their stay the next morning, a day visitor leaves.
- **Response time:** the time from alarm until a patroller (or the valley team) reaches the injured visitor. Each night, reputation is lowered by 0.5 per rescue of 20–40 minutes, 1.5 per rescue over 40 minutes and 2 per valley rescue, at most 5 per night.
- **Notifications:** Info "Skier injured on <slope>" with Show me per moderate injury; Warning instead when no patroller is employed; one Warning per rescue when the injured visitor has waited 20 minutes with no patroller on the way.
- **Details panels:** the rescue station panel lists its patrollers with their activity, the wage, Hire patroller and Dismiss, waiting rescues and today's injuries, rescues and average response time. The medical centre panel shows patients in treatment, patients treated today and fees earned today.
- **Visuals:** patrollers wear the medical uniform (a white ski suit with a red cross on the back, red helmet; look-and-feel §7.1, staff-figures from game-art-detail-staff-uniforms) and ride a snowmobile with rescue sled; the injured visitor lies in the snow and is carried on the sled.
- **Development control:** debug builds offer "Injure a visitor" to force a moderate injury on a skiing visitor.
- **Saving:** injured visitors, rescues, patrollers, patients in treatment, today's statistics and the pending reputation loss are saved; older saves load with none.

Out of scope: serious injuries, surgery and the rescue helicopter; lift accidents, collisions and illness; terrain park and off-piste injuries (#56); a snow-surface model (ice, moguls); patrol closing sweeps and helping stuck visitors; patrol doing avalanche control (#44); per-visitor mood; medical centre capacity and queues; patrollers riding lifts or following pistes; a staff overview screen. Injuries and ski patrol are **outside the MVP scope** (game plan §15); this is specced because it was asked for.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** the docs' "first-aid post" is the existing Rescue station, and "hospital" is the existing Medical centre.
- **Assumption:** severities are minor (60%) and moderate (40%); serious injuries are folded into moderate until the hospital upgrade and helicopter exist.
- **Assumption:** injuries are rolled once per slope run; lift accidents, collisions and illness are left out.
- **Assumption:** ice and moguls have no model yet, so they enter through a per-slope surface factor of 1.0; visibility uses the snowfall rate (heavy snowfall ≥ 2 cm/h) until the weather service offers visibility.
- **Assumption:** avalanche danger raises the chance only once `game-play-avalanche-control` (#44) is in; until then the factor is 1.0.
- **Assumption:** visitors have no mood, so slow rescues act directly on reputation at night (−0.5 per rescue at 20–40 min, −1.5 over 40 min, −2 per valley rescue, at most −5 per night), not through visitor satisfaction.
- **Assumption:** a rescue station holds at most 2 patrollers ("1–2 ski patrollers with a rescue sled"); each rides a snowmobile with rescue sled from one of the station's two parking spots, straight over the terrain at 30 km/h like mechanics.
- **Assumption:** the medical centre has no capacity limit for now; fees are Tl 400 per moderate patient and Tl 80 per minor walk-in.
- **Assumption:** the rest of a moderately injured visitor's group stops skiing for the day; a moderately injured stay guest ends their stay the next morning.
- **Open question:** should patrollers ride along pistes and use lifts (as `docs/emergency-services.md` describes) instead of the straight snowmobile line used by mechanics?
- **Open question:** should the rescue station's catalogue change to two snowmobiles with rescue sled, instead of one sled and one plain snowmobile?
- **Open question:** should avalanche control (#44) become a ski patrol job later?
- **Open question:** should a fast rescue also improve reputation, or only limit the damage?

## Capabilities

### New Capabilities

- `visitor-injuries`: when and where a skiing visitor is injured, the factors that change the chance, severity, what a minor and a moderate injury do to the visitor and their group, injury notifications, the debug control and saving.
- `ski-patrol`: hiring and dismissing patrollers at a rescue station, their wage, rescues (alarm, claiming, travel, treatment, transport, hand-over), the valley rescue fallback, response time and its nightly reputation loss, the waiting notification and saving.
- `medical-treatment`: patients at the medical centre, treatment times, the insurance fee and what visitors do after treatment.
- `ski-patrol-visuals`: how patrollers, their sleds and injured visitors look and move in the world.

### Modified Capabilities

- `object-details-panel`: the "Other service buildings" requirement now includes rescue station and medical centre details; new requirements add the patrol controls, rescue statistics, dismissal confirmation and medical centre figures.

## Impact

- Simulation: a new `Simulation/Rescue` area (patrollers, rescues, response statistics, saving), `Simulation/Visitors` (injury roll on slope runs, Injured and InTreatment states, minor-injury route via the medical centre, group stops, stay ending), `Simulation/Economy/ResortValue/Reputation` (nightly rescue penalty), money bookings for wages and fees, the notifications feed.
- Presentation/UI: patroller figure and sled snowmobile presenter, an injured lying pose and a carried-on-sled pose for visitors, `UI/Details` rescue station and medical centre contents, a debug control.
- Save format: version bump.
- Docs: `docs/emergency-services.md` §2 gets a "what is built" note with the numbers chosen here.
- Related: #44 avalanche danger (input to the chance), #56 terrain park, #59 map overlays, #60 inspect a visitor.
