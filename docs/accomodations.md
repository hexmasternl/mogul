# Accommodation

> Where visitors stay: the types of accommodation, the services each can offer, what services cost and earn, and how the game rates every accommodation and shows it as 1 to 5 stars.
> Builds on [financial.md](financial.md) (costs, prices, value for money), [visitors.md](visitors.md) (stay guests and bookings), [simulator.md](simulator.md) (spending decisions, price monitor) and [seasons.md](seasons.md) (season periods).

## 1. Overview

Stay guests ([visitors.md](visitors.md) §5) need somewhere to sleep. The player builds **accommodation** in the villages, and later some on the mountain. Every accommodation is defined by:

| Property | Meaning |
| --- | --- |
| **Type** | Hotel, apartments, chalet, guesthouse, hostel and so on (§2) |
| **Size** | Number of rooms, apartments or beds |
| **Room standard** | How well the rooms are finished: basic to luxury (§3) |
| **Services** | Pool, sauna, restaurant, bar, ski room and many more (§4). The player turns them on or off. |
| **Location** | Distance to lifts and pistes, view, noise. Set by where it is built. |
| **Condition** | Kept up by maintenance ([financial.md](financial.md) §4) |
| **Staff** | Reception, housekeeping, kitchen, spa. Hired with the services. |
| **Prices** | Per room type and per season period, set by the player |

From all of this, the game calculates a **quality score** behind the scenes. The player sees it as a **star rating from 1 to 5 stars**, like real hotels and holiday homes (§5). Stars decide which visitors look at the accommodation and how much they are willing to pay.

The trade-off for the player:

- **More services and a better standard** cost more to build and more to run.
- In return, they raise the quality score and the stars. Visitors value the accommodation higher and accept higher prices, and richer visitors start booking.

## 2. Types of accommodation

| Type | Units | Sleeps per unit | Size range | Where | Typical guests | Character |
| --- | --- | --- | --- | --- | --- | --- |
| **Winter campsite** | Pitches for camper vans | 2–4 | 10–60 pitches | Village edge | Friends, couples, young budget visitors | Cheapest beds in the resort. Needs a heated sanitary block. |
| **Hostel** | Dormitory beds and a few private rooms | 1 per bed | 20–120 beds | Village | Friends, solo, young visitors, school groups | Cheap, social, shared bathrooms. Bar and common room matter. |
| **Mountain hut** | Dormitory beds and small rooms | 1 per bed | 10–40 beds | On the mountain, at a lift top or piste | Experts, adventurous couples, friends | Unique: sleep at altitude, first tracks in the morning. Always has a restaurant. Hard to supply. |
| **Guesthouse (B&B)** | Rooms | 1–4 | 5–15 rooms | Village | Couples, families, older visitors | Small, family-run feeling. Breakfast included. Cheap to run. |
| **Apartment building** | Apartments with a kitchen | 2–6 | 4–60 apartments | Village, near pistes | Families, friends | Self-catering. Guests cook, so they spend more in shops and less in the building. Low staff needs. |
| **Holiday apartments** | One standalone holiday home (two for the Double) | 6–18 | 1 building | Valley and mountain, on poles where the ground is uneven | Families, friends | 4 sizes × Regular/Luxurious with fixed services; see *Holiday apartments* below. |
| **Aparthotel** | Apartments with hotel services | 2–6 | 20–100 apartments | Village | Families, couples | Apartments plus reception, restaurant and wellness. In between apartments and a hotel. |
| **Chalet** | A whole house | 6–12 | 1 house | Village edge, on the piste | Large families, friends, wealthy groups | Private. Can range from a simple wooden house to a luxury chalet with a chef and hot tub. |
| **Hotel** | Rooms and suites | 1–4 per room | 15–250 rooms | Village, ski-in sites | Everyone, depending on stars | The most flexible type: every service is possible. The buildable hotels reach 18–1,330 rooms; see *Hotel assets* below. |

Types unlock through research and progression (game plan §8, §11). The guesthouse and apartment building come first; the luxury chalet and large hotels later.

### Holiday apartments

Standalone holiday homes, the first accommodation the player can build. Unlike the *Apartment building*, their services are fixed by the variant and cannot be switched on or off. Specs: [apartment-catalogue](../openspec/changes/assets-apartment-assets/specs/apartment-catalogue/spec.md), [apartment-models](../openspec/changes/assets-apartment-assets/specs/apartment-models/spec.md), [apartment-placement](../openspec/changes/assets-apartment-assets/specs/apartment-placement/spec.md).

| Size | Footprint | Living levels | Units × guests | Max guests |
| --- | --- | --- | --- | --- |
| Small | 9 × 8 m | 1 | 1 × 6 | 6 |
| Medium | 12 × 9 m | 1 | 1 × 8 | 8 |
| Double | 12 × 9 m | 2 | 2 × 8 | 16 |
| Large | 15 × 11 m | 3 | 1 × 18 | 18 |

| Variant | Outside | Included services |
| --- | --- | --- |
| Regular | Living levels only | Sauna, extra bathroom, breakfast |
| Luxurious | Same living levels on a stone garage level | Regular's plus whirlpool, private indoor pool and butler |

**Placement on poles:** an apartment can stand in the valley or on the mountain where the ground under its footprint is no steeper than 15° and drops no more than 3 m. Its bottom sits level at the highest terrain point under it; timber poles reach down to the ground everywhere else.

### Chalets, guesthouses and hostels

Three more types the player builds with the same **Accommodation** tool as holiday apartments: the picker groups its cards under Apartments, Chalets, Guesthouses and Hostels. Each is a build card with the design's picture, guests, levels and footprint, the included services and the build price (see [engine.md §8, Build cards and their thumbnails](engine.md#build-cards-and-their-thumbnails)). Each type attracts its own visitors. Specs: [lodging-catalogue](../openspec/changes/game-play-chalets-guesthouses-hostels/specs/lodging-catalogue/spec.md), [lodging-placement](../openspec/changes/game-play-chalets-guesthouses-hostels/specs/lodging-placement/spec.md), [lodging-models](../openspec/changes/game-play-chalets-guesthouses-hostels/specs/lodging-models/spec.md), [lodging-guests](../openspec/changes/game-play-chalets-guesthouses-hostels/specs/lodging-guests/spec.md), [accommodation-options](../openspec/changes/game-play-chalets-guesthouses-hostels/specs/accommodation-options/spec.md).

| Design | Units | Guests | Footprint | Levels | Build cost | Running cost / hour |
| --- | --- | --- | --- | --- | --- | --- |
| Chalet Small / Medium / Large | 1 house | 6 / 8 / 12 | 10 × 8 / 12 × 9 / 14 × 11 m | 2 / 2 / 3 | Tl 700,000 / 1,000,000 / 1,600,000 | Tl 30 / 45 / 70 |
| Guesthouse Small / Medium / Large | 6 / 10 / 15 rooms | 12 / 20 / 30 | 12 × 10 / 14 × 11 / 18 × 12 m | 2 / 3 / 3 | Tl 500,000 / 800,000 / 1,200,000 | Tl 20 / 35 / 50 |
| Hostel Small / Medium / Large | 24 / 48 / 80 beds | 24 / 48 / 80 | 14 × 10 / 18 × 12 / 24 × 12 m | 2 / 3 / 4 | Tl 600,000 / 1,100,000 / 1,800,000 | Tl 25 / 45 / 70 |

| Type | Where | Included services | Options | Stars | Visitor budgets |
| --- | --- | --- | --- | --- | --- |
| Chalet | Valley and mountain | Private kitchen, fireplace | Sauna, hot tub, private chef, grocery delivery | 2–5 | 50 % premium, 50 % luxury |
| Guesthouse | Valley only | Breakfast | Half board, sauna, ski room, pet-friendly | 1–4 | 40 % economy, 60 % standard |
| Hostel | Valley only | Shared kitchen, common room | Bar, après-ski bar, ski room, laundry | 1–3 | 100 % economy |

- **Placement** follows the apartment rules: no steeper than 15° and no more than 3 m drop under the footprint, the floor level at the highest point on poles, trees under the footprint removed for a fee. A guesthouse or hostel whose footprint leaves the valley is refused with "Outside the valley.". Every building's footprint blocks every other: an apartment on a chalet is "Space taken by another building." and the other way round.
- **Guests** book lodging like apartments and hotels: its guests count as beds, groups check the nightly price against the nightly value, pay price × guests × nights and refuse too-high prices (the price Warning). Several groups can share a chalet (it is let per bed for now).
- **Budgets:** each stay group gets a budget (economy, standard, premium or luxury) from its accommodation's mix when it books. Regular apartments and hotels attract 50 % economy and 50 % standard, Luxurious ones 50 % premium and 50 % luxury. The details panel shows the budgets a building suits ("Suits: economy, standard"). For the resort value, hostel and guesthouse beds count as regular beds, chalet beds as luxurious beds.
- **Nightly value per guest** from the §6 table in `balance.json`: chalets by size (Small Tl 40 at 2 stars to Tl 80 at 5, Medium Tl 55 to Tl 130, Large Tl 75 to Tl 200), a guesthouse Tl 35 to Tl 110, a hostel Tl 35, 45, 60.
- **Models** (game-art-detail-lodging): the 9 designs are built at the look-and-feel detail level by `art/blender/buildings/lodging/build_lodging.py` on the shared building parts (`building_parts.py`) plus a few lodging parts (`lodging_kit.py`): chalets are Luxurious (cut-stone plinth, glazed front gable, larger side windows without shutters, carved balcony and terrace, stone chimney, copper gutters, a hot tub on Large), guesthouses have a plastered ground floor with painted surrounds, green louvre shutters, flower boxes, a hanging sign and a bench, hostels plaster with painted panels, rows of small windows, steel balconies each with a glazed door, timber gables and corner boards, a wide entrance under an orange canopy, bike and ski racks, a noticeboard and bins. Budgets at LOD0 with Heavy snow are 10,000 / 14,000 / 20,000 triangles for Small / Medium / Large (measured 8,976–19,670), LOD1 within 30 % (measured 12–29 % of LOD0). Every entrance has a night lantern with a light pool; window warmth leans warm on chalets and neutral on hostels. The roof reaches at most 1.16 m past the footprint with the Heavy lip (limit 1.2 m). `report.txt` lists the checks per design; `LodgingPrefabBuilder` builds the prefabs.

### Hotel assets

The hotels the player can build, each a modular building whose width is chosen when placing it. Specs: [hotel-catalogue](../openspec/changes/assets-hotel-assets/specs/hotel-catalogue/spec.md), [hotel-layout](../openspec/changes/assets-hotel-assets/specs/hotel-layout/spec.md), [hotel-models](../openspec/changes/assets-hotel-assets/specs/hotel-models/spec.md), [hotel-placement](../openspec/changes/assets-hotel-assets/specs/hotel-placement/spec.md).

A hotel is, from left to right: an end cap, the left wing's sections, a central entrance block, the right wing's sections and an end cap. While placing it, the player adds or removes identical sections on each wing independently; once built, the layout and the number of stories never change. Every module is 16 m deep: end caps and sections are 8 m wide, the entrance block 12 m.

| Size | Stories | Guest floors | Sections per wing | Rooms (no sections – full width) | Guests (2 per room) |
| --- | --- | --- | --- | --- | --- |
| Small | 4 | 3 | 0–4 | 18–114 | 36–228 |
| Medium | 8 | 7 | 0–6 | 42–378 | 84–756 |
| Large | 20 | 19 | 0–8 | 114–1,330 | 228–2,660 |

Rooms per guest floor: 2 per end cap, 2 in the entrance block and 4 per section. The real range, 18 to 1,330 rooms, goes well beyond the 15–250 in the table above; balancing the large hotels (price, staff, demand) is a later change.

| Shape | Layout |
| --- | --- |
| Straight | All modules on one line, every front facing the same way. |
| Angled | One 30° bend at the entrance block: each wing turns 15° toward the front, so the front is on the inside of the bend. |

| Variant | Outside | Add-ons the player can switch on |
| --- | --- | --- |
| Regular | Plastered ground floor on a roughcast plinth, light horizontal timber cladding above with corner boards, recessed windows with green louvre shutters on every window and balcony door, 1.1 m balconies with board balustrades that run as one long balcony along the front (stopping just short of the end caps' outer corners), a flat entrance canopy on two posts over double glass doors, a luggage trolley | Swimming pool, sauna, bar, restaurant |
| Luxurious | Cut-stone ground floor and plinth, plaster above with stone quoins, larger glazing, 1.6 m balconies per room with light timber board balustrades in copper rails, copper roof trim and dormers, a glazed wellness hall on the end caps, a porte-cochère on stone columns over a revolving door, a doorman's desk | Regular's plus spa, massage salon, nightclub and sushi restaurant |

Add-ons do not change how the hotel looks or how many rooms it has.

**Models** ([look-and-feel.md](look-and-feel.md) §7.5, change [game-art-detail-hotels](../openspec/changes/game-art-detail-hotels/design.md)): a kit per variant of five modules (end cap left and right, section, Straight and Angled entrance), each with a `Ground` piece, a `Guest` piece for one guest floor in three variants (`Guest` plain, `GuestB` with chairs and a table, `GuestC` with a graphite ski bag and a bark-red towel over the rail, or a lounger on Luxurious, on one balcony per module), a `Roof`, the Heavy `SnowCap` (lip and icicles) and the Heavy `SnowBank` (banks along the walls, a gap at the entrance, snow rolls on the ground-floor sills). The game assembles a hotel from them and picks the guest variant per module and floor from the hotel's position and layout, so balconies vary along the facade without save data. Budget: the widest Large hotel stays within 200,000 triangles at LOD0 with Heavy snow (measured 158,206–172,914 with the variant mix, 193,514 with the heaviest variant everywhere), LOD1 within 25 % (29,794–34,654, 19–20 %; LOD1 keeps the windows as shallow recesses), LOD2 at most 64 per module (578–586 for 19 modules); built by `art/blender/buildings/hotels/build_hotels.py`, which writes the figures to `report.txt`.

**Valley only:** a hotel can stand only with its whole footprint in the valley, on ground no steeper than 5° that varies by no more than 1.5 m under it. Its ground floor sits level at the highest terrain point under it, and a stone plinth closes the gap down to the ground.

**Staff housing** is a separate, non-visitor building: staff need somewhere to live, especially when the resort grows (see [financial.md](financial.md) §5). It is not described further here.

### Room and unit types

| Type | Unit | Sleeps |
| --- | --- | --- |
| Hotel, guesthouse, aparthotel | Single room | 1 |
| | Double room | 2 |
| | Family room | 3–4 |
| | Suite | 2–4, needs standard Superior or higher |
| Apartments, aparthotel | Studio | 2 |
| | 1-bedroom apartment | 2–4 |
| | 2-bedroom apartment | 4–6 |
| Hostel, mountain hut | Dormitory bed | 1 |
| | Private room | 2 |

The player chooses the mix of units when building, and can change it later in a renovation. Families look for family rooms and apartments; couples for double rooms and suites.

## 3. Room standard

Every accommodation has a **room standard**, which sets how well the rooms are finished and furnished:

| Standard | Rooms are | Build cost | Running cost | Effect on quality |
| --- | --- | --- | --- | --- |
| **Basic** | Simple, small, partly shared bathrooms | × 0.7 | × 0.8 | Low |
| **Standard** | Plain, own bathroom | × 1.0 | × 1.0 | Medium |
| **Comfort** | Bigger, better beds, balcony | × 1.4 | × 1.2 | Good |
| **Superior** | Spacious, quality materials, views | × 2.0 | × 1.5 | High; allows suites |
| **Luxury** | Large, designer interiors, every detail | × 3.0 | × 2.0 | Very high |

The multipliers apply to the building's base cost per unit ([financial.md](financial.md) §4). The standard can be raised later through a **renovation**, which is done in the off-season ([seasons.md](seasons.md) §7) or closes the building during the works.

## 4. Services

Services are what make an accommodation more than a bed. The player turns each service on when building or later in the building's details panel. Each service has:

- A **one-off cost** to build or fit it out.
- A **running cost** per day it is open: staff, energy, supplies.
- An **effect on the quality score** (§5).
- An **appeal** for certain visitors, who value it more and choose accommodation that has it ([visitors.md](visitors.md) §2).
- **Requirements**: some services need a minimum building size, space, or another service.

### Food and drink

| Service | Available for | Build cost | Running cost / day | Quality | Appeals most to | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| **Breakfast** | All except campsite | Tl 30,000 | Tl 8 per guest + staff | Medium | Everyone | Expected from 2 stars in hotels and guesthouses |
| **Half board (dinner)** | Hotel, aparthotel, guesthouse, mountain hut, chalet | Needs a restaurant | Tl 18 per guest + staff | Medium | Families, older visitors | Earns extra income per guest per night ([financial.md](financial.md) §6) |
| **Restaurant** | Hotel, aparthotel, mountain hut, hostel | Tl 250,000+ | Tl 600 + per cover | High | Couples, premium guests | Also serves non-guests, which earns extra income |
| **Bar / lounge** | Hotel, aparthotel, hostel, mountain hut | Tl 80,000 | Tl 250 | Medium | Friends, couples | Expected from 3 stars in hotels |
| **Après-ski bar** | Hotel, hostel, mountain hut (near the piste) | Tl 120,000 | Tl 350 | Medium | Friends, young visitors | Loud: lowers the score for "quiet"-loving guests in the same building |
| **Room service** | Hotel | Tl 20,000 | Tl 300 | Medium | Premium, luxury | Needs a restaurant. Expected at 5 stars. |
| **Private chef** | Chalet | — | Tl 450 when booked | High | Luxury groups | |
| **Grocery delivery** | Apartments, chalet | — | Tl 60 | Low | Families | |

### Wellness

| Service | Available for | Build cost | Running cost / day | Quality | Appeals most to | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| **Sauna** | Hotel, aparthotel, apartments, chalet, guesthouse | Tl 60,000 | Tl 120 | Medium | Couples, older visitors | Cheap wellness; popular after skiing |
| **Steam bath** | Hotel, aparthotel | Tl 70,000 | Tl 140 | Low | Couples | Needs a sauna |
| **Hot tub** | Chalet, hotel, aparthotel | Tl 40,000 | Tl 90 | Medium | Friends, couples | Outdoor hot tub with a mountain view is a strong draw |
| **Indoor pool** | Hotel, aparthotel (40+ units) | Tl 900,000 | Tl 700 (heating, water, lifeguard) | High | Families | The best bad-weather facility. Energy cost rises in cold weather. |
| **Outdoor heated pool** | Hotel (60+ rooms) | Tl 1,200,000 | Tl 1,100 | High | Premium, luxury | Spectacular, very expensive to heat in midwinter |
| **Spa (massage, treatments)** | Hotel, aparthotel | Tl 350,000 | Tl 500 + therapists | High | Couples, premium, luxury | Needs a sauna. Earns extra per treatment, also from non-guests. |
| **Fitness room** | Hotel, aparthotel | Tl 50,000 | Tl 60 | Low | Solo, younger visitors | |

**Hotel add-ons** (from [hotel assets](#hotel-assets), for the later services change): hotels list their optional add-ons as swimming pool, sauna, bar and restaurant for every hotel, and spa, massage salon, nightclub and sushi restaurant for Luxurious hotels only. Spa and massage salon are separate add-ons there, unlike the combined *Spa (massage, treatments)* row above. Nightclub and sushi restaurant are new services that have no row yet. Prices, running costs and effects on guests are not set yet.

### Skiing

| Service | Available for | Build cost | Running cost / day | Quality | Appeals most to | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| **Ski room with boot heaters** | All except campsite | Tl 40,000 | Tl 30 | Medium | Everyone who skis | Expected from 3 stars |
| **Ski rental desk** | Hotel, aparthotel, hostel | Tl 60,000 | Tl 150 + staff | Low | Rental visitors | Earns rental income in the building |
| **Ski pass desk** | Hotel, aparthotel, apartments | Tl 10,000 | Tl 140 (staff) | Low | Families | Guests skip the ticket-office queue. Sells passes directly. |
| **Ski shuttle** | Any (far from lifts) | Tl 120,000 (bus) | Tl 400 | Medium | Everyone in that building | Removes most of the penalty for being far from a lift |
| **Ski-school meeting point** | Hotel, aparthotel | Tl 15,000 | — | Low | Families with children | Needs a ski school in the resort |

### Family and comfort

| Service | Available for | Build cost | Running cost / day | Quality | Appeals most to | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| **Kids club / childcare** | Hotel, aparthotel | Tl 90,000 | Tl 350 | Medium | Families | Parents ski longer, spend more and are happier |
| **Playroom** | Hotel, aparthotel, apartments, hostel | Tl 25,000 | Tl 20 | Low | Families | |
| **24-hour reception** | Hotel, aparthotel | — | Tl 400 (staff) | Medium | Premium, luxury, late arrivals | Expected from 4 stars |
| **Lift (elevator)** | Buildings with 3+ floors | Tl 150,000 | Tl 40 | Low | Older visitors, families | Missing it in a tall building lowers the score |
| **Laundry** | Apartments, hostel, campsite | Tl 20,000 | Tl 30 | Low | Long stays | |
| **Pet-friendly** | Any | — | Tl 20 (cleaning) | Low | Some visitors strongly | Some guests avoid it; it is a choice |

### Getting there

| Service | Available for | Build cost | Running cost / day | Quality | Appeals most to |
| --- | --- | --- | --- | --- | --- |
| **Outdoor parking** | Any | Tl 670 per space | Snow clearing, Tl 0.135 per space per hour | Low | Car arrivals |
| **Underground garage** | Hotel, aparthotel, apartments (20+ units) | Tl 25,000 per space | Tl 80 | Medium | Premium, luxury |
| **EV charging** | Any with parking | Tl 8,000 per charger | Energy, earns per charge | Low | Some visitors |

The costs are starting values for balancing, in Taler ([financial.md](financial.md) §1).

**Roads and parking lots (game-play-parking-roads-shuttle, game-play-main-road-cars).** Day visitors come by car, one car per group: a Hatchback or an Estate for up to 4 people, a Van for up to 8, in one of eight palette colours. Cars come along the **main road**, a free two-way road that every map has: it enters at the left map edge, runs along the foot of the mountain through the start area and leaves at the bottom map edge, and each car enters at either end. On entering, a car takes the connected lot nearest by road from its end that has a free bay and room for the group, and reserves the bay at once. If there is none it drives through to the other end and its visitors are turned away; the player gets one "No parking lot" or "Parking full" warning per day. A car parks in a bay and drives out again when its whole group has left. A lot only gets cars when a road reaches its entrance (within 5 m) and leads to the main road. A lot without one shows "Not connected to a road". The player draws more roads from the Services menu; while the road tool waits for its first point, the roads in the play area pulse and **Show road** moves the camera to the main road. A road must start on an existing road, stay in the valley, be at most 7° steep and keep clear of buildings, lots, stops, lifts and slopes. Roads are drawn as dark asphalt with snow banks and edge posts. They cost Tl 150 per metre to build and Tl 0.02 per metre per hour for snow clearing. Lots are 20 to 100 m per side in 5 m steps, with about 0.06 spaces per m². The default lot is 40 × 25 m with 60 spaces. Each space holds 2.5 visitors. A save from before the main road keeps the old valley road stub only where a player road or lot still uses it.

### Ski shuttle

After the **Shuttle bus** research the player can place **bus stops** (12 × 4 m, beside a road; Tl 15,000 to build, Tl 2 per hour to run) and join two or more of them into a **shuttle line**. A line is a loop along the roads, in the order the stops were picked. Creating a line buys its first bus (Tl 120,000, Tl 30 per hour). A line runs up to four buses, spaced evenly, from 07:30 to 18:30. Buses drive at 30 km/h, stop for 30 s at each stop and have 40 seats. A visitor takes the bus when walk, bus and walk gets them from home to the lifts faster than walking all the way. Stops count when they are within 150 m of a home, lot or lift base. Bus riders walk to a stop, wait, ride hidden inside the bus and walk on. The **Lift access** item of the Services checklist ([resort-value.md](resort-value.md)) rewards homes within 300 m of a lift base, or of a stop on a line that serves one.

### Options in the game today

The first implementation ([game-play-structure-details](../openspec/changes/game-play-structure-details/specs/accommodation-options/spec.md)) keeps services simple: a set of **options** per building, switched in the details panel with Confirm and Cancel.

| Option | Applies to | Price | Running cost / day |
| --- | --- | --- | --- |
| Swimming pool | Hotel | Tl 900,000 | Tl 700 |
| Sauna | Hotel, chalet, guesthouse | Tl 60,000 | Tl 120 |
| Bar | Hotel, hostel | Tl 80,000 | Tl 250 |
| Restaurant | Hotel | Tl 250,000 | Tl 600 |
| Spa | Luxurious hotel | Tl 350,000 | Tl 500 |
| Massage salon | Luxurious hotel | Tl 150,000 | Tl 300 |
| Nightclub | Luxurious hotel | Tl 300,000 | Tl 450 |
| Sushi restaurant | Luxurious hotel | Tl 280,000 | Tl 650 |
| Ski room | Apartment, guesthouse, hostel | Tl 40,000 | Tl 30 |
| Playroom | Apartment | Tl 25,000 | Tl 20 |
| Laundry | Apartment, hostel | Tl 20,000 | Tl 30 |
| Grocery delivery | Apartment, chalet | Tl 10,000 | Tl 60 |
| Ski pass desk | Apartment | Tl 10,000 | Tl 140 |
| Hot tub | Chalet | Tl 40,000 | Tl 90 |
| Private chef | Chalet | Tl 30,000 | Tl 450 |
| Half board | Guesthouse | Tl 50,000 | Tl 200 |
| Pet-friendly | Guesthouse | Tl 5,000 | Tl 20 |
| Après-ski bar | Hostel | Tl 120,000 | Tl 350 |

- A Regular hotel has the first four options, a Luxurious hotel all eight. Every apartment has the five **apartment add-ons**, whatever its size and variant; the services its variant always includes (sauna, extra bathroom, breakfast, ...) are listed as included, without a switch.
- Every chalet, guesthouse and hostel has the four options of its type ([game-play-chalets-guesthouses-hostels](../openspec/changes/game-play-chalets-guesthouses-hostels/specs/accommodation-options/spec.md)); the type's included services are listed without a switch. A guesthouse's sauna and a hotel's sauna are the same option, switched per building.
- Turning an option **on** costs its price, with the same affordability rule as building. Turning it **off** refunds **50 %** of the price paid and removes its running cost, so switching back and forth always loses money.
- Hotel option prices do not scale with hotel size yet (balancing).

### Turning services on and off

- A service can be **closed** to save its running cost, for example the outdoor pool in January's cold or the spa in a quiet week. In the current game closing an option removes it and refunds 50 % of the price paid (see "Options in the game today"); a later version may add closing without removing.
- Guests booked the accommodation as it was listed. Closing a service **during their stay** disappoints them: lower satisfaction and worse reviews, unless the closure is short and explained (maintenance).
- A closed service still counts as **missing** for the quality score and the stars at the next rating update (§5). Closing services for a long time costs stars.
- **Space:** each building has a number of service slots based on its size. A small guesthouse cannot fit a pool; a large hotel can have almost everything. Building an **annex** adds slots (later research).

## 5. Quality score and star rating

### The simple star rule (current game)

Until the full quality score below exists, stars follow only the options ([accommodation-options spec](../openspec/changes/game-play-structure-details/specs/accommodation-options/spec.md)):

```
stars = lowest star + ⌊(top star − lowest star) × enabled options ÷ options of the building⌋
```

| Building | Lowest star | Top star |
| --- | --- | --- |
| Regular apartment or hotel | 1 | 4 |
| Luxurious apartment or hotel | 2 | 5 |
| Chalet | 2 | 5 |
| Guesthouse | 1 | 4 |
| Hostel | 1 | 3 |

A Regular hotel with 0, 2 or 4 of its 4 options has 1, 2 or 4 stars; a Luxurious hotel needs all 8 options for 5 stars; a hostel with 0 to 4 of its 4 options has 1, 1, 2, 2 or 3 stars. The details panel shows how many more options the next star needs, and the nightly value per guest from the §6 table (per type, chalets per size). The rest of this section describes the planned full rating.

### What the player sees

Every accommodation shows a **star rating from 1 to 5 stars** on its label in the world, in its details panel and in the booking lists visitors see. A brand-new building shows its expected stars, marked "provisional", until its first guests have stayed and reviewed it.

| Stars | Meaning for visitors |
| --- | --- |
| ★ | Simple and cheap: a bed and the basics |
| ★★ | Plain but comfortable |
| ★★★ | Good, with the expected services |
| ★★★★ | Very good: high standard and many services |
| ★★★★★ | Luxury: the best rooms, service and facilities |

New and very poorly kept buildings with a score below the 1-star line show **"Unrated"**.

### What the game calculates

Behind the stars is a **quality score from 0 to 100**. It is recalculated once a week, so stars are stable and do not jump day to day. It combines:

| Part | Weight | Comes from |
| --- | --- | --- |
| **Room standard** | 25% | Basic to Luxury (§3), and the unit mix (suites, family rooms) |
| **Services** | 30% | Each service adds points, weighed by how much guests expect it at this level (below) |
| **Condition** | 15% | Maintenance ([financial.md](financial.md) §4). A run-down building loses points fast. |
| **Service quality** | 10% | Enough staff for the services and guests. An understaffed restaurant or a crowded pool scores worse. |
| **Location** | 10% | Distance to the nearest lift and piste, ski-in/ski-out, view, noise (après-ski bars, roads) |
| **Guest reviews** | 10% | The day and visit ratings of guests who stayed in the last weeks ([visitors.md](visitors.md) §8) |

How services add up:

- **Expected services count most.** Each star level comes with services guests take for granted (see the requirements below). Missing an expected service costs more points than adding an extra one earns.
- **Diminishing returns.** The first wellness service adds a lot; the fifth adds little.
- **Fit with the type.** An indoor pool in a hostel adds less than in a family hotel. A private chef only makes sense in a chalet.
- **Capacity matters.** A pool or restaurant too small for the number of guests counts for less, because guests find it crowded.

Reviews make the score respond to how guests actually experience the stay. A beautiful hotel with too few staff, long waits for dinner and a broken lift loses points even though its services look good on paper.

### From score to stars

| Quality score | Stars |
| --- | --- |
| Below 15 | Unrated |
| 15–34 | ★ |
| 35–54 | ★★ |
| 55–71 | ★★★ |
| 72–86 | ★★★★ |
| 87–100 | ★★★★★ |

### Minimum requirements

Like real-world classification, a score alone is not enough. Each star level has **minimum requirements**, per type. If any requirement is missing, the stars are capped below that level, however high the score. Examples for hotels:

| To reach | A hotel needs at least |
| --- | --- |
| ★★ | Own bathrooms (standard Standard), breakfast |
| ★★★ | Standard Comfort, bar, ski room, reception with daytime hours |
| ★★★★ | Standard Superior, restaurant, 24-hour reception, sauna or other wellness, lift in buildings over 2 floors |
| ★★★★★ | Standard Luxury, suites, room service, spa, indoor or outdoor pool, condition above 80% |

Apartments, chalets and guesthouses have their own requirement lists. A 5-star chalet needs a hot tub or sauna, a private chef option and Luxury standard; a 4-star apartment building needs a ski room, parking, a sauna and Superior standard. Hostels, mountain huts and campsites can reach at most 3 stars.

The details panel always shows **what is needed for the next star**: "Add a restaurant to reach ★★★★ (score already 78)."

### Stars drop too

- Low condition, too few staff, closed services and bad reviews lower the score.
- Stars only change at the weekly update, and a drop is announced: "Hotel Alpenrose dropped to ★★★: condition 54%, sauna closed for 3 weeks."

## 6. Stars and visitors

### Who books what

Visitors look at accommodation that fits their **budget** ([visitors.md](visitors.md) §2):

| Budget | Looks at |
| --- | --- |
| Economy | Unrated to ★★ (campsite, hostel, simple guesthouses and apartments) |
| Standard | ★★ to ★★★ |
| Premium | ★★★ to ★★★★ |
| Luxury | ★★★★ to ★★★★★ |

A luxury visitor will not book a 2-star guesthouse at any price, and an economy visitor cannot pay for a 5-star hotel. If the resort has no accommodation at the stars a visitor looks for, that visitor books elsewhere ("missed bookings", [visitors.md](visitors.md) §5). The finance panel shows missed bookings **per budget**, which tells the player what kind of accommodation the resort is missing.

Within their range, visitors also look at services that match their group and preferences:

| Group | Looks for |
| --- | --- |
| Families | Family rooms or apartments, pool, kids club, playroom, half board, ski-school meeting point |
| Couples | Double rooms, suites, spa, sauna, restaurant, view |
| Friends | Cheap beds, bar, après-ski, hot tub, apartments to share |
| Older visitors | Quiet, lift (elevator), half board, wellness, close to the lifts |
| Solo | Hostel, fitness, bar |

### Value: what visitors are willing to pay

The stars set the **base value** of a room or unit: what a typical visitor thinks a night there is worth. Real prices then come from the value-for-money rules in [financial.md](financial.md) §7.

Base value **per guest per night**, standard period, before location, resort attractiveness and season demand. The values live in `balance.json` (`accommodation.nightlyValuePerGuest`), so they can be retuned without code. Hotels and apartments use one table each for both variants (Regular 1–4 stars, Luxurious 2–5); chalets have one table per size:

| Stars | Hotel | Apartment | Guesthouse | Hostel | Small chalet | Medium chalet | Large chalet |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ★ | Tl 35 | Tl 30 | Tl 35 | Tl 35 | — | — | — |
| ★★ | Tl 50 | Tl 40 | Tl 45 | Tl 45 | Tl 40 | Tl 55 | Tl 75 |
| ★★★ | Tl 75 | Tl 55 | Tl 70 | Tl 60 | Tl 50 | Tl 75 | Tl 110 |
| ★★★★ | Tl 125 | Tl 90 | Tl 110 | — | Tl 65 | Tl 100 | Tl 150 |
| ★★★★★ | Tl 180 | Tl 150 | — | — | Tl 80 | Tl 130 | Tl 200 |

A bare Small chalet is worth about Tl 40 per guest, a fully built-out one about double, and a fully built-out Large chalet about Tl 200. The top value of each type keeps the order hostel < guesthouse < apartment < hotel < chalet. A new building's default price is its value, so the player earns these prices without tuning; the details panel shows the price per guest and the income of one full night (price × beds).

Inside a star band, the exact score still counts: a strong 4-star (score 85) is worth a bit more than a weak one (score 73). On top of that, a visitor who particularly wants a service the accommodation has (a family and the pool) values it about 5–15% higher.

The full value is:

```
room value = base value for the stars and unit type   (table above, adjusted by the exact score)
           × location                                  (distance to lifts, ski-in/ski-out, view)
           × resort attractiveness                     (financial.md §7)
           × season demand                             (financial.md §7: Christmas 1.6 … January 0.8)
           × personal fit                              (services this visitor wants)
```

Visitors then compare the price with this value, and refuse when it is too high. Refusals per building and room type feed the price monitor, which tells the player when a price keeps driving guests away ([simulator.md](simulator.md) §12).

## 7. Is a service worth it? An example

A 40-room hotel with standard Comfort, breakfast, bar, ski room and daytime reception. Quality score 66: **★★★**. Double rooms are worth about Tl 150 a night in a standard week.

**Option 1: add a sauna and steam bath.** Build cost Tl 130,000, running cost Tl 260 a day. The score rises to 70, still ★★★. The rooms are worth about Tl 155: with 32 rooms full, that is Tl 160 more a night. It pays for its running costs but takes years to pay back the build cost. Not a strong investment on its own.

**Option 2: go for 4 stars.**

- Add a sauna and a restaurant with half board, renovate to Superior, and switch to 24-hour reception.
- That costs about Tl 2.4 M plus about Tl 2,100 a day more to run, including staff.
- The score rises to 79: **★★★★**.
- Rooms are now worth about Tl 260 a night, before half board.
- Premium visitors start booking, the restaurant earns from non-guests, and the hotel fills better in peak weeks.
- With 32 rooms full, room income rises by about Tl 3,500 a night, plus dinner income.

The step up in stars is what makes the investment pay. This is the decision the game wants the player to think about: **services matter most when they lift the accommodation to the next star level, and when they suit the guests who come**.

## 8. Running accommodation

- **Staff:** reception, housekeeping (1 per about 8 rooms per day), kitchen and service staff for food services, therapists for the spa, lifeguards for pools ([financial.md](financial.md) §5). Too few staff lowers the service-quality part of the score.
- **Change-over day:** most week guests leave and arrive on Saturday ([visitors.md](visitors.md) §5). Housekeeping has the most work that day. Too few staff means rooms are not ready in time and arriving guests start unhappy.
- **Occupancy:** the details panel shows occupancy per night, and booked nights ahead. Empty rooms still cost money: maintenance, insurance and core staff.
- **Bad-weather days:** guests who stay in use the pool, spa, bar and restaurant ([visitors.md](visitors.md) §7). Wellness facilities can get crowded, which lowers satisfaction if they are too small.
- **Energy:** heating, pools and saunas use more energy on cold days ([weather.md](weather.md) §3).
- **Off-season:** buildings close from May to October. Only maintenance, insurance and year-round staff cost money. Renovations and new services are installed then ([seasons.md](seasons.md) §7).
- **Condition:** every building and service ages and needs maintenance hours ([financial.md](financial.md) §4). Pools and spas need more care than rooms.

## 9. Building and managing accommodation

**Building** follows the same pattern as everything else: a preview with **Confirm** and **Cancel**, all by touch.

1. Choose the type and place the building. The preview shows the location rating: distance to the nearest lift and piste, view, noise.
2. Choose the size and the mix of rooms or apartments.
3. Choose the room standard.
4. Choose services. As the player turns services on or off, the panel updates live:
   - Build cost and running cost per day.
   - The **expected stars** and score, and what is missing for the next star.
   - Which visitors it will appeal to.
5. Confirm. The building is built over some weeks of game time.

**The details panel** of an accommodation shows:

- Stars, the quality score and how each part contributes.
- What is needed for the next star.
- Occupancy (tonight, this week, the season), income, running costs and profit.
- Prices per room type and period, with a link to the pricing panel ([financial.md](financial.md) §8).
- Recent guest reviews as short lines, for example "Lovely pool, but dinner took an hour." "Five minutes to the lift, perfect."
- Services, each with an on/off switch, its usage and its cost. Today: the options of "Options in the game today" (§4), each with its price and running cost per hour, a switch that asks for confirmation (price to enable, 50 % refund to disable), plus capacity, occupation, stars with the options needed for the next star and the nightly value ([structure-details spec](../openspec/changes/game-play-structure-details/specs/structure-details/spec.md)).
- Buttons to renovate, expand, add services and demolish.

## 10. Scope

The first playable version has no accommodation ([visitors.md](visitors.md) §12). The suggested order after the MVP:

1. **Guesthouse and apartment building**, with room standard Basic to Comfort, a few services (breakfast, ski room, sauna, parking), the quality score and stars up to ★★★.
2. **Hotels**, the full service list, stars up to ★★★★★, reviews and the minimum requirements.
3. **Hostel, chalet and aparthotel.**
4. **Mountain hut and winter campsite**, annexes, and staff housing.

## 11. Open questions

- Should the player be able to let a third party build and run accommodation (for example a hotel chain), taking a share of its income instead of building it themselves?
- Should star ratings be public "official" classifications, with an inspection visit as an event, or a running rating that updates weekly as described here?
- Should guests be able to book only the room (no lift pass), for example non-skiers who come for the spa?
- Should private second homes exist: owners who come a few weeks a year and pay a yearly fee?
