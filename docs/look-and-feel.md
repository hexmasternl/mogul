# Look and feel

> How every 3D element in Mogul looks and how much detail it carries: the style, the techniques that add detail without costing frame rate, and a description per element type (visitors, lifts, apartments, hotels, restaurants and so on).
> Builds on the art direction in the [design system](../design-system/mogul-design.md), the [game plan](game-plan.md) and the per-type design documents ([lifts.md](lifts.md), [accomodations.md](accomodations.md), [food-and-drink.md](food-and-drink.md), [emergency-services.md](emergency-services.md), [visitors.md](visitors.md)). The design system's "Art direction" chapter summarises this document; where they disagree, this document wins.
>
> **Status:** approved on 2026-12-18 after two pilots, the Medium Regular apartment and the 20 visitor designs with the staff uniforms (§9). §8 is the recipe: it holds every measure, material and bake setting needed to rebuild the pilots and to bring the rest of the catalogue to the same level. Reference pictures of the approved pilots are in [look-and-feel/](look-and-feel/).

## 1. Why this document

The first round of models proved the game works: right sizes, right proportions, readable from the default camera. They are built from plain boxes and prisms, each face filled with one flat colour from the 256 × 256 palette atlas, with no surface texture, no bevelled edges and no baked shading. Up close they look like a prototype. Visitors in particular read as blocky figures, cars and buses are coloured boxes, and buildings look like cardboard models with painted-on windows.

The goal of this pass is **more believable detail**: a resort that looks like a real place someone runs, seen through a slightly idealised lens. Mogul stays a management simulation, not a realistic simulator, and performance on a laptop (and later a tablet) still comes first.

## 2. The style: grounded realism with a soft edge

**In one line:** real things, at real sizes, made of real materials, simplified and slightly tidied up. It looks like a good architectural model or a well-made miniature village, not a cartoon and not a photograph.

### What it is

- **Real proportions and real construction.** A chalet has a stone or plastered plinth, timber upper floors, a roof with rafters under the overhang and balconies with railings. A chairlift tower has a foundation, a mast, a ladder and a sheave assembly. If it exists on a real resort building, its shape is recognisable.
- **Real materials, read at a glance.** Timber looks like planks, slate like slates, plaster like plaster, steel like painted or galvanised steel, glass like glass. Materials come from subtle surface texture and shading, not from noisy high-resolution photos.
- **Soft, clean finish.** Edges are slightly rounded (bevelled), surfaces are clean, wear is light and only where it makes sense (the foot of a wall, under a roof edge, a groomer's tracks). Colours are natural and a little warmer and cleaner than reality.
- **A clear silhouette first.** Every object is recognisable from its outline at the default camera distance. Detail is added inside a strong shape, never instead of it.

### What it is not

| Too cartoonish (avoid) | Our target | Too realistic (avoid) |
| --- | --- | --- |
| Big heads, short legs, oversized hands | Adult proportions, about 7.5 heads tall | Anatomical detail, faces with modelled features |
| Bent, wobbly, "squashy" buildings | Straight, plumb walls; real roof pitches | Sagging, damaged, dirty buildings |
| Black outlines, cel or toon shading | Standard lit shading with soft shadows and ambient occlusion | Ray-traced reflections, real-time GI, film grain |
| Saturated candy colours, pure primaries everywhere | Natural, slightly cleaned-up colours; bright colours only on clothing, signs, lift paint and vehicles, as in real resorts | Desaturated, grimy, "documentary" colours |
| Exaggerated, simplified shapes (blob trees, cube cars) | Simplified but correct shapes (a car has a bonnet, wheel arches, windows) | Photogrammetry, scanned assets, unique 4K textures |
| Painted-on details (windows as flat colour patches) | Modelled depth where it reads (recessed windows, sills, frames, railings) | Modelled screws, cables, wood grain, stitching |

A useful test: **a screenshot should be mistakable for a tidy real resort at thumbnail size, and obviously a game at full size.**

## 3. Where detail shows: the camera

Detail only matters if the player can see it. The game camera has a 60° vertical field of view and a distance between 40 m and 1,800 m.

| Distance | When | A 1.75 m visitor | A 10 m tall building | Level of detail |
| --- | --- | --- | --- | --- |
| 40–80 m | Closest zoom, inspecting, placing | 40–20 px | 230–115 px | LOD0 |
| 150–350 m | Normal play | 10–5 px | 60–25 px | LOD1 for people, LOD0–1 for buildings |
| 600 m and more | Overview | 3 px or less | 15 px or less | LOD2 / impostor |

Pixel heights are for a 1080p screen; double them at 4K. Build thumbnails (512 × 512) and the review renders show LOD0 even closer.

What follows from this:

1. **Silhouette, edges and materials carry the look**, because they show at every distance. A bevelled roof edge, a recessed window and a timber texture are visible at 150 m; a door handle is not.
2. **Visitors are never more than about 40 px tall** (80 px at 4K). They need a believable silhouette (head, neck, shoulders, hands, boots, gear), clear clothing parts and correct poses. Modelled faces, fingers and zips are wasted triangles.
3. **Buildings are the objects the player looks at up close**, so they get most of the extra budget.
4. **Large numbers stay cheap.** Visitors, chairs, cabins, towers, trees and cars are drawn by the hundred or thousand, so their gains come mainly from shading and shape, not triangle count.

Open question: allowing a closer zoom (for example 20 m) for inspecting a building or a visitor would show off LOD0 better. See §10.

## 4. Techniques: how detail is added

Detail comes from five sources, cheapest first. Use the cheaper one whenever it is enough.

### 4.1 Shape and bevels

- **Bevel every visible hard edge**: 2–5 cm on buildings and vehicles, 1–2 cm on lift parts and furniture, so edges catch the light. A bevel is one or two extra segments with weighted normals, not a round-over.
- **Give things real thickness**: walls show their depth at windows and doors (12–25 cm reveals), roofs have a visible edge thickness (20–35 cm including snow) and fascia boards, balcony slabs and stairs have real steps.
- **Break straight lines where real buildings do**: overhangs, plinths, cornices, window sills, corner boards, chimney caps, gutters and downpipes.

### 4.2 Material detail: palette plus detail atlas

The single palette atlas stays as the source of **colour**. It gets one partner: a shared **detail atlas** (2048 × 2048, one set for the whole game) holding tileable, mostly greyscale surfaces:

| Detail texture | Used on |
| --- | --- |
| Horizontal and vertical planks, log ends | Timber cladding, balconies, decks, fences |
| Plaster, roughcast | Plinths, village buildings, hotels |
| Rubble stone, cut stone | Plinths, chimneys, walls of mountain huts |
| Slate and timber shingles, standing-seam metal | Roofs |
| Brushed and painted metal, galvanised lattice | Lift towers, stations, railings |
| Concrete, asphalt, gravel | Foundations, roads, parking lots |
| Fabric (soft-shell and down jacket), knit | Visitor clothing |
| Window and door trim strip | Frames, shutters, doors (a trim sheet) |

- The detail texture is multiplied with the palette colour, so one texture serves every colour of a material and recolouring stays a palette change.
- One shared normal map and a smoothness map go with the detail atlas, so planks, slates and seams catch the low sun. These maps stay subtle: they suggest relief, they do not fake geometry.
- Faces get a second UV set mapped to the detail atlas at real-world scale (1 m of wall = 1 m of texture), so planks and slates have the same size on every building.
- No unique texture per object. Signs and logos (the restaurant name boards, the lift numbers) use a small shared **sign atlas**.

### 4.3 Baked shading

- **Ambient occlusion baked into vertex colour** on every model: dark in corners, under overhangs and balconies, where a wall meets the ground and between chair slats. This is the single cheapest step from "toy" to "built".
- **Light weathering in vertex colour**: a little darkening at the foot of walls and under roof edges, slightly lighter, sun-bleached timber on south faces. Never dirt streaks, rust or damage.

### 4.4 Snow that sits on things

The shared snow shader already lays snow on roofs, trees and rocks. Modelled snow adds:

- Roof snow with a **rounded, overhanging lip** at the eaves and a soft edge at the ridge, not a flat white slab.
- Snow on **window sills, balcony rails, fence tops, steps and the tops of lift stations** where it would settle.
- On Heavy snow, **icicles** under the eaves of buildings (instanced, a few per side) and **snow banks** pushed against the walls.

### 4.5 Life and small props

A building on its own looks like a model; the same building with skis leaning against the wall looks lived in. Each building design gets a small set of **props from a shared kit**: ski racks with skis, benches, firewood stacks, flower boxes (empty in winter, with fir sprigs), lanterns, signs, rubbish bins, sledges, parasols on terraces, pallets and gas bottles at the back. Props are part of LOD0 only and count towards its budget.

### 4.6 What stays out

- Real-time lights per building (lit windows stay emissive, as today).
- Physically based reflections and transparency on every window: glazing is an opaque, slightly reflective dark-blue surface with an emissive night mask, as now.
- Per-instance materials. Every model keeps sharing a handful of materials so it batches and instances.

## 5. Levels of detail and budgets

Every model keeps its LODs; LOD0 gets a larger budget and a closer switch distance, so the extra detail costs triangles only near the camera.

| Level | Used | Contains |
| --- | --- | --- |
| LOD0 | Close (up to about 120 m for buildings, 60 m for people) | Everything in this document: bevels, props, modelled snow lip, icicles |
| LOD1 | Normal play | The silhouette, recessed windows as geometry, roof and balcony shapes, no props, no bevels below 5 cm |
| LOD2 / impostor | Overview | Box and roof with baked facade, or a card |

Budgets (triangles at LOD0, including snow; LOD1 stays within 30 % of LOD0 unless noted):

| Element | Today | New target |
| --- | --- | --- |
| Visitor with gear | 1,500 / 500 / 150 | 3,000 / 900 / 250 / card |
| Ski instructor with gear | 1,500 | 3,000 |
| Apartment Small / Medium / Double / Large | 4,000 / 4,000 / 6,000 / 8,000 | 10,000 / 12,000 / 16,000 / 22,000 |
| Chalet, guesthouse, hostel (S / M / L) | 4,000 / 6,000 / 8,000 | 10,000 / 14,000 / 20,000 |
| Hotel, widest Large (all modules) | 120,000 | 200,000 (LOD1 within 25 %) |
| Bar / valley restaurant / mountain / slopeside venue | 12,000 / 20,000 / 30,000 / 36,000 | 20,000 / 32,000 / 45,000 / 55,000 |
| Retail village / slope-side | 4,000 / 2,500 | 10,000 / 6,000 |
| Amenities (pass office, lockers, toilets) | 2,500 | 6,000 |
| Service buildings (garage, medical / rescue) | 6,000 / 4,000 | 14,000 / 10,000 |
| Ski school building / ski garden | 6,000 / 12,000 | 14,000 / 20,000 |
| Tow lift station / pole / carrier | 4,000 / 600 / 150 | 8,000 / 900 / 200 |
| Chair lift station / tower / chair | 6,000 / 900 / 220–300 | 12,000 / 1,400 / 450–600 |
| Detachable terminal / tower / chair | 10,000 / 1,200 / 320–680 | 18,000 / 1,800 / 600–1,000 |
| Gondola station / tower / cabin | 14,000 / 1,600 / 700 | 24,000 / 2,400 / 1,400 |
| Cable car station / tower / cabin | 12,000 / 3,000 / 1,500 | 24,000 / 4,500 / 3,500 |
| Piste groomer (winch) / snowmobile / rescue sled | 3,000 (3,500) / 1,000 / 1,500 | 8,000 (9,000) / 2,500 / 3,500 |
| Car / bus | box, about 50 | 2,500 / 4,000 |
| Tree (spruce, pine / larch) | 1,500 / 1,200 | 2,500 / 2,000, impostor unchanged |
| Rock (boulder / outcrop) | 400 / 1,500 | 800 / 2,500 (LOD1 240 / 750) |
| Small cover (shrub / log) | — | 300 / 400 (LOD1 90 / 120), no impostor |

Whole-line totals (a 2,000 m Quad, a 5,000 m Gondola 10 and so on) grow in proportion and must be re-measured. The frame budgets in the specs do not change: 3,000 visitors in view still draw within 1.5 ms CPU and 1.5 ms GPU on the Medium tier. If a budget above breaks a frame budget, the LOD0 switch distance moves closer before the model gets simpler.

## 6. Shared look rules

- **Scale**: 1 unit = 1 m, real sizes, as today. Doors 2.1 m high, storeys 2.8–3.2 m, railings 1.0–1.1 m, steps 17–18 cm.
- **Colours**: the palette stays the only colour source. Natural materials (timber, stone, slate, plaster) are slightly warm; man-made colours (lift paint, signs, vehicles, clothing) are clean and fairly saturated, but never neon except on night venues' signs and light strips.
- **Timber** is the signature material of the valley: warm brown larch and spruce, darker on old buildings and Luxurious designs, lighter on new and Regular ones.
- **Regular versus Luxurious**: the same detail level, different spending. Luxurious adds stone and copper, larger glazing, carved balcony boards, more props, lanterns and a name board. Regular is plainer, with simple railings, fewer props and painted metal.
- **Night**: see §6.1.

### 6.1 Night: interior lights and the evening look

The night lights already in the game stay the base ([building-night-lights](../openspec/specs/building-night-lights/spec.md), [engine.md](engine.md) "Night lights"): lit glazing glows `gold` through the shared `Mogul/Palette` shader, windows switch on one by one as the sun sets, accommodation lights at most 70 % of its windows until 23:00 and 20 % after, venues go dark at their closing time, impostors glow by lit share, and there is no real-time light, no extra draw call and no per-building work per frame. Lift stations, service buildings, shops and amenities stay dark. The detailed models add depth and life to that light without breaking any of those rules:

- **The glass sits in a real opening.** Glazing is recessed 11 cm behind the frame (§8.6), so a lit window shows a glowing pane inside a dark frame, mullion and transom, with the reveal and the sill catching a little of the glow. That alone makes a lit facade read as rooms rather than as yellow stickers.
- **An interior behind the glass.** Lit glazing does not glow as one flat colour. A small shared **interior atlas** (one 512 × 512 sheet, a few cells: curtains half drawn, a ceiling lamp, a back wall with a picture, a shelf) is sampled per window from its window seed, and its brightness falls off from a warm centre to the edges of the pane. It is a texture lookup in the same shader, not geometry, and it only shows while the window is lit; by day the glass keeps its daytime look.
- **Warm, varied light.** Each lit window gets its own warmth between candle-warm and neutral warm white (about 2,700–3,500 K, all near `gold`) and its own brightness of 80–100 %, from the window seed, so a lit hotel does not look like one big light box. Luxurious designs and venues lean warmer; hostels and work buildings lean neutral.
- **Entrance and facade lights.** The lantern by every entrance, lamps under canopies, the light over a hotel's porte-cochère and the venues' name boards, menu stands and string lights are emissive parts of the model with their own seed. They come on with the building's first windows and go off at its closing time (accommodation entrance lights stay on all night).
- **A light pool on the snow.** Under each entrance lantern and canopy lamp, the model carries a flat, soft, warm disc on the snow (part of the LOD0 mesh, emissive, faded by the same switch as the lantern). It fakes the light falling on the ground without lighting anything; terrain and other models stay unlit. Windows do not get pools, so the cost stays a few triangles per building.
- **Venues at night.** Bars, restaurants and dancings show their terrace string lights and heaters glowing, their name board lit, and (night venues only) their neon strips; this is the only place neon colours are allowed (§6). Interiors there use the busy cells of the interior atlas (a bar counter, people's silhouettes).
- **Snow at night.** The modelled snow (roof caps, rolls, banks, icicles) uses the snow shader's night tint like the terrain, so it reads cold blue-grey around the warm windows; icicles get a faint warm highlight on the side towards a lit window only through the lighting the scene already has (no extra light).
- **People and vehicles at night.** Visitors and staff do not light up. The reflective bands of the workers' suits stay silver (no glow, there is no light to reflect). Groomers and snowmobiles keep their emissive head, tail and work lights (§7.11).
- **Previews stay dark** as today: build cards, placement previews and the model gallery never show lit windows, lanterns or light pools.

Reference: §8.10 lists what a night review render must show; the night pass of each element type is part of its conversion, not a separate pass.

## 7. Element types

Each type below lists its look, the details it must have at LOD0 and what survives to LOD1. "Must have" means the pilot review will look for it.

### 7.1 Visitors and instructors

**Look.** Adult skiers and snowboarders in modern winter clothing, realistic proportions (about 7.5 heads tall), slightly slimmed and tidied up. They are small on screen, so their appeal comes from a good silhouette, clothing that reads as clothing and believable poses, not from faces.

**Must have at LOD0:**
- A head with a rounded skull, a neck and a jaw line. No modelled facial features; the face is skin colour with a darker goggle band or sunglasses where worn, and a soft shading hint for eyes and nose in the texture.
- Headwear with thickness: a helmet with a visible shell edge and goggles on the front or the helmet, a beanie with a turn-up, a cap with a peak, or a hood.
- A jacket that is wider than the body, with a collar, a hem, cuffs and a visible two-tone panel or stripe (the accent colour). The fabric detail texture shows down quilting or soft-shell seams.
- Trousers that are looser than the legs and gather over the boots; one-piece suits and baggy cuts differ in shape, not only colour.
- Mittens or gloves with a thumb, not paddle shapes.
- Ski boots with a shell, a cuff and a hint of buckles in the texture; snowboard boots softer and lower.
- Gear in real proportions: skis with a raised tip, a tail and bindings; poles with grips and baskets; a snowboard with rounded nose and tail and two bindings. Optional backpack.

**LOD1** keeps head, headwear, jacket, trousers, boots and gear as separate coloured shapes. **LOD2** keeps the colour regions of jacket, trousers and headwear. **Card** (very far) is a coloured shape with the jacket colour.

**Twenty designs, endless looks.** There are 10 women's and 10 men's designs (per sex 7 skiers and 3 snowboarders, the catalogue in [visitors.md](visitors.md) §2). A design fixes the cut (two-piece, quilted down two-piece, one-piece, baggy), the headwear (helmet, beanie, cap, hood), the hair, and extras such as a beard, sunglasses, goggles or a backpack. The colours are not part of the design: every visitor draws their own jacket, trousers, headwear, accent and equipment colours, skin tone, hair colour and a height of 0.94–1.06, so a crowd of the same 20 designs looks like 20 different people per 20 visitors. Recipe: §8.8.

**Staff** use the same figure and rig, but their suits have fixed colours so the player spots them in any crowd. Only skin and hair vary.

| Staff | Suit | Marks | Headwear and gear |
| --- | --- | --- | --- |
| Ski instructor | Bright orange (`instructor-orange`) two-piece, jacket and trousers the same colour | White waist stripe all round; white panel across the upper back for the ski school's name | White helmet with goggles, black mittens, white skis |
| Mechanic and other workers | Bright red (`signal-red`) one-piece work suit | Reflective silver bands round the chest, both upper arms and both shins; black belt with a tool pouch; black collar | Black beanie, sunglasses, black mittens, grey boots |
| Medical staff (ski patrol, rescuers, medical centre) | White (`snow`) two-piece ski suit, no coloured yoke | A large red (`signal-red`) cross on the back of the jacket | Red helmet with goggles, red mittens, red skis |

Orange is reserved for instructors and red for workers, so the two never get mixed up; visitors can wear either colour, but never the full uniform (a visitor's trousers are never their jacket colour, see [visitors.md](visitors.md) §2).

### 7.2 Lifts

**Look.** Modern Alpine lift engineering: painted or galvanised steel, concrete foundations, glass and clean cladding on the newer types, simple steel and timber on the older drag lifts. The structure is honest: you can see what holds the cable up and how the carriers hang.

**Stations, all types, must have:** a concrete base with a visible plinth and steps; the steel frame or housing with bevelled edges and panel seams; the bullwheel visible or clearly housed; an operator hut with windows, a door and a light above it; loading and unloading ramps with railings; maze barriers with posts at the entrance; a lift sign with the lift's number; snow lip on every roof.

- **Tow lifts (Button, T-bar):** simple valley stations: a steel bullwheel frame on a concrete block, a small timber or metal operator hut, a coiled rope tension weight at the top or bottom, a wooden start ramp. **Poles** are tubular steel with a foundation flange, a ladder rungs strip in the texture, a crossarm with two sheave trains and a small number plate. **Carriers:** the spring box on the cable, the telescopic rod, and the disc or T-bar with a rubber edge.
- **Fixed-grip chair lifts (Double, Triple, Quad):** **Towers** are a tapered tubular mast on a concrete foundation, with a ladder, a work platform under the crossarm and sheave trains with individual wheels (at least the outer wheels as cylinders; inner wheels may be a texture). **Chairs:** a hanger arm, a grip on the cable, seat slats or a padded seat, a backrest, armrests and a restraint bar with a footrest.
- **Detachable chair lifts (Quad, Six, Eight):** **Terminals** are large clad structures with a curved roof, glazed operator cabin, the deceleration and acceleration rail visible underneath and a garage door for the chairs. **Chairs:** upholstered seats and backrests, a padded bar, and the bubble cover as smoked glass with a visible frame.
- **Gondolas (8, 10):** **Stations** have a big glazed hall with a steel roof, the rail loop inside, a turnstile line and an upper floor or mezzanine; the mid-station is a lighter, open version. **Cabins** have rounded corners, a frame around large windows, sliding doors with a visible seam, a hanger arm to the grip, a roof cap and ski racks on the outside.
- **Cable cars (80, 100, 150):** **Stations** are heavy concrete and steel buildings with a cantilevered platform where the cabin docks, a large window front and the rope anchoring visible as massive drums. **Towers** are lattice steel with a rope saddle on top and a service ladder. **Cabins** are large rounded boxes with a dark window band, an external roof platform with a railing, the hanger to the carriage and the carriage wheels running on the track ropes.
- **Cables and ropes:** round, 8 sides close up, 4 sides further away, a slight sag between towers, galvanised colour with a darker core line.

**LOD1** keeps station shells, towers as mast plus crossarm, chairs as seat plus hanger, cabins as their shape with the window band. Towers and carriers keep their silhouette at LOD1 because a lift line is the one structure seen whole from far away.

### 7.3 Apartments

**Look.** The village's holiday apartment buildings: Alpine chalet style, two to four storeys, a stone or plastered ground floor and timber floors above, wide gable roofs with deep overhangs, balconies running along the long sides.

**Must have at LOD0:**
- A plinth (stone or plaster texture) with real depth against the timber above.
- Timber cladding with the plank detail texture at real scale; corner boards.
- Recessed windows (15 cm) with frames, a sill, and wooden shutters on Regular designs, larger glazing on Luxurious ones.
- Balconies with a slab edge, brackets, and railings of vertical boards (Regular) or carved boards (Luxurious); a door to every balcony.
- A roof with visible rafter ends under the overhang, a fascia board, a chimney with a cap, gutters and downpipes, and the snow lip.
- An entrance with a canopy, a step, a door with a frame, a lamp beside it and a house number.
- Props: ski rack with skis, bench, firewood stack, bins; on the garage base, garage doors with panels.

**LOD1** keeps plinth, cladding, recessed windows, balconies as slabs with flat railings and the roof with its overhang.

### 7.4 Chalets, guesthouses and hostels

**Look.** Smaller and more individual than apartments.

- **Chalets** are family houses: steep roof, deep overhang, a big gable window front, a stone chimney, a small terrace, a hot tub on Large.
- **Guesthouses** (Gasthof) are traditional and a little old-fashioned: white plaster ground floor with painted window surrounds, timber above, flower boxes, a hanging sign and a bench by the door.
- **Hostels** are plain and practical: plaster and painted panels, a simple metal balcony, bike-and-ski racks, a noticeboard and a larger entrance.

**Must have** the same building details as apartments (§7.3), plus each type's own features listed above. Same LOD1 rule.

### 7.5 Hotels

**Look.** The largest buildings in the valley, made of modules (end caps, sections, entrances). Regular hotels are four- or five-storey Alpine hotels with long balconies and a plaster base; Luxurious hotels add stone, copper roof trim, larger glazing, a glazed wellness wing look on the end caps and a porte-cochère at the entrance.

**Must have at LOD0:**
- Everything listed for apartments, repeated per module so modules line up seamlessly (cladding, balconies and roof lines continue across module joints).
- A clear entrance: canopy over the drive or door, a name board (sign atlas), lanterns, revolving or double glass doors, a luggage trolley or a doorman's desk outside.
- Roof dormers on the top floor of Luxurious hotels.
- Variation along the facade: not every balcony identical, some with chairs, some with a ski bag or towel on the rail.

**LOD1** keeps module shapes, balconies and windows; **LOD2** is one box per module with a baked facade.

As built (game-art-detail-hotels): the widest Large hotel measures 172,700–176,100 triangles at LOD0 with Heavy snow (budget 200,000), LOD1 6 %. The facade variation comes from three `Guest` piece variants that differ only in balcony props; the name board carries brass letter blocks rather than sign-atlas letters (the sign cell's 8 × 8 px glyphs cannot hold a word). LOD2's baked facade is window columns on the shared glass cell, one storey per pattern period, since the detail atlas has no free cell for a facade.

### 7.6 Restaurants and bars

**Look.** Each venue has its own character, but all are built with the same materials and rules as the rest of the village. Their identity comes from shape, signage, terrace and lights.

- **Valley restaurants** (Schnitzel Paradise, regular restaurant, Pizzeria, Steakhouse and so on): village buildings with a large ground-floor window front, a name board, a terrace with tables, chairs, parasols or heaters, and a menu stand by the door. A pizzeria has a wood-fire chimney, a steakhouse dark timber and iron, a noodle bar a lantern row.
- **Bars and pubs** (village pub, Irish pub, lounge bar, après-ski bar): smaller, warmer, with hanging signs, barrels or crates outside, string lights and frosted windows.
- **Night venues** (disco, nightclub, karaoke bar): darker facades with neon light strips and a lit sign, a door with a rope barrier; the only place neon colours are allowed.
- **Mountain venues** (alpine hut, panorama restaurant, mountain lodge, Schnapps hut): heavy stone ground floors and dark, weathered timber, small windows on the hut, a big glazed front with a sun terrace on the panorama restaurant, deck chairs and ski racks outside.
- **Slopeside party venues** (Party Alm, snow lounge, igloo bar, après-ski dancing): a large open terrace with a stage or DJ booth, standing tables, string lights, umbrellas; the igloo bar is built from snow blocks with a visible block pattern and an ice bar.

**Must have at LOD0:** the building details of §7.3, a fully furnished terrace (tables, chairs or benches, parasols or heaters), the name board, lights, and at least three props that say what the place is (a pizza oven, beer barrels, a DJ booth).

**LOD1** keeps the building, terrace deck and parasols as simple shapes; furniture goes.

### 7.7 Shops and rental

**Look.** Ski rentals and sports shops are bright, commercial ground floors in village buildings: wide display windows with skis and jackets visible behind the glass (a texture on a recessed plane), a brand-neutral name board, ski racks and a boot-drying sign outside. The slope-side versions are compact timber cabins with a counter window and racks of rental skis.

**Must have at LOD0:** display windows with depth and a bright interior display behind the glass (daytime only: shops stay dark at night, §6.1), racks with skis and boards outside, a name board, an awning on village shops.

### 7.8 Guest amenities (pass office, lockers, toilets)

**Look.** Small, practical resort buildings: timber or painted panel cabins with a flat or shallow roof.

- **Pass office:** two or three ticket windows with a counter ledge, a price board, queue barriers and a ticket machine.
- **Lockers:** a timber building with a wide entrance and rows of locker doors visible inside; a boot-heater sign.
- **Toilets:** separate entrances with pictogram signs, a small ventilation chimney, a wash basin visible through the door.

**Must have** bevelled panels, a roof with the snow lip, signage from the sign atlas and the props above.

### 7.9 Service buildings

- **Maintenance garage:** a steel-clad hall with large sectional doors (panel lines visible), a fuel pump, a stack of spare parts and drums, floodlights on the wall, a parking area for groomers.
- **Medical centre:** a clean white plaster building with a red cross sign, an ambulance bay with a canopy, large windows.
- **Rescue station:** a timber building with a red-and-white sign, an open garage with the snowmobile visible, rescue sleds on a rack, an antenna mast.

**Must have** the building rules of §7.3 adjusted to the building's materials, plus the props above.

### 7.10 Ski school and ski garden

- **Ski school:** a timber cabin with a large sign, a sheltered meeting point with benches, ski racks and the instructors' board.
- **Ski garden:** orange safety netting on posts with visible sag, a magic carpet with side walls and a canopy, slalom poles, small fun figures (snowman, arches, tunnels) kept realistic in style: painted plywood and plastic, not cartoon characters with faces.

### 7.11 Vehicles

**Look.** Modern working vehicles and everyday cars, slightly simplified.

- **Piste groomer:** a red machine with the shape of a real snow groomer: a tall glazed cab with a roof light bar and work lights, the engine hood behind, the wide front blade with its hydraulic arms, two wide tracks with visible track bars and wheels, and the tiller with its rubber finisher at the back. The winch version adds the cable drum and boom.
- **Snowmobile:** the cowling with a windscreen and headlight, a seat for two, handlebars, the front skis on their suspension, a track under the rear. The rescue sled is an orange stretcher sled with a cover, a tow bar and side rails.
- **Cars:** three recognisable but brand-neutral body types: a hatchback, an estate and a minivan/van for groups. They have a bonnet, wheel arches, a windscreen and side windows, lights, bumpers, mirrors and wheels with rims. Roof boxes or ski racks on some. Paint from the car palette; glass dark and slightly reflective.
- **Shuttle buses:** a white or brand-blue coach-shaped bus with a large windscreen, a row of side windows, doors with a visible seam, a destination board, a ski box at the back and wheel arches.

**Must have at LOD0:** the parts above, bevelled body edges, separate wheels, emissive head and tail lights at night. **LOD1** keeps body shape, window band and wheels.

### 7.12 Nature

- **Conifers (spruce, pine) and larches:** layered branches with a needle detail texture and alpha-tested edges at LOD0 instead of solid cones, so the outline is irregular and the light filters through. Snow sits on the upper side of the branches. The impostor stays.
- **Rocks:** boulders and outcrops with broken, faceted shapes, a rock detail texture with strata, and lichen in patches.
- **Small cover:** shrubs and fallen logs at forest edges, poking through the snow when it is thin.

As built (game-art-detail-nature): trees, shrubs and logs share the alpha-clipped `MogulNatureDetail` material and rocks the `MogulRockDetail` material, both on `Mogul/SnowLitDetail`, one draw per LOD. Needles, long pine needles and larch twigs are three stripes of the `needles` atlas cell (14); bark and rock faces use the `strata` cell (15); lichen is the palette's `lichen` swatch on at most 15 % of rock side faces. Small-cover kinds: dwarf pine, juniper and alpine rose shrubs (sinking into the snow, gone at 30 cm of new snow) and two fallen logs (below 2,000 m). Tree LOD0 hands over at a screen height of 0.2 and only LOD0 casts shadows.

### 7.13 Infrastructure and markings

- **Roads:** asphalt detail texture, snow banks with a rounded shape and dirty lower edge, orange edge posts with a reflector band.
- **Parking lots:** asphalt or packed snow with painted bay lines where cleared, lamp posts, a pay machine and an entrance sign.
- **Bus stops:** a timber or glass shelter with a bench, a sign with the line number and a timetable board.
- **Slope markers and signs:** coloured marker poles (green, blue, red, black) with a round number plate, as on real resorts; direction signs as layered boards on a post.

### 7.14 Snow and terrain

The terrain itself is outside this pass, but the models must fit it: every model has a modelled snow lip on its roofs and ledges (§4.4), and its foundation meets the ground with a short skirt and a darker contact strip so it does not look like it floats.

## 8. The recipe: how to build at this level

Everything needed to rebuild the approved pilots and to bring the rest of the catalogue to the same level. The models stay generated by Python scripts in `art/blender/` that run inside Blender (5.2 LTS); nothing is modelled by hand. All measures are in metres in the model frame: 1 unit = 1 m, Z up, the front of a building (and the face of a visitor) towards −Y, which exports to Unity +Z.

### 8.1 Pipeline, in order

1. **Build the mesh with the shared kit** (§8.2): every face carries a *tag* of two parts, a palette swatch (`mb.SWATCHES`, e.g. `timber-dark`) and a detail kind (§8.3, e.g. `planks_h`).
2. **Finish** the mesh: write UV set 0 `UVMap` (every corner of a face on the centre of its swatch, `mb.swatch_uv`), UV set 1 `Detail` (planar, in metres, projected along the face normal's dominant axis: X–Y for floors and roofs, X–Z for front and back faces, Y–Z for side faces) and a corner colour attribute `AO` (float colour, exported linear so the values arrive in Unity unchanged; R = 1 to start, G = the detail kind index / 255). `mb.finish` does all of this and gives every face a `MogulDetail_<kind>` material (`MogulDetailRoof` on roof faces); on import Unity maps all of them to the one shared `MogulPaletteDetail` material (roofs to `BuildingRoofDetail_<level>`), so the kind travels in the vertex colour and all kinds share one material. Do not rotate or mirror the mesh after finishing: the `Detail` coordinates and the shader's tangent frame are built from the same axes. Blender (x, y, z) arrives in Unity's mesh as (x, z, y).

   **Channel layout in the game** (game-art-detail-foundation; table and measurements in [engine.md](engine.md#detail-material)): UV set 0 palette swatch, UV set 1 `Detail` in metres, UV set 2 and up the night data (`NightLight`, written by `mb.tag_glazing` at export: the window seed; light-part kind and warmth and pane position follow in game-art-detail-night-look), vertex colour `AO` R = baked AO and G = detail kind index. Today's night-light window seed moves from UV set 1 to UV set 2 when a model is converted. The detail atlas reaches the game as a texture array of 16 slices, one per kind (§8.3), colour and normal; the Low quality tier drops the normal and smoothness samples. `art/blender/test/detail_sample.py` (`DetailSample`) is the worked example of the whole pipeline.
3. **Split the snow** into its own object (`<Name>_SnowCap_LODn` for buildings), so snow levels can switch it on and off.
4. **Bake the ambient occlusion** into `AO` (§8.4), the body without the snow cap and the cap with the body under it.
5. **Report** the triangles per object and LOD against §5, and **render the review set** (§8.10).
6. **Export** to FBX in `game/Assets/Mogul/Content/Models/` as today (`mb.export_fbx`), with the UV sets (`NightLight` added on export) and the `AO` colour.

### 8.2 The shared kit

These helpers go into one shared module (`art/blender/detail_kit.py`) used by every building, lift and vehicle script, so all models share one finish. Each writes tagged faces into a bmesh.

| Helper | What it makes | Notes |
| --- | --- | --- |
| `gbox(lo, hi, tag, step)` | Axis box whose faces are a grid of about `step` m | The grid gives the vertex AO enough points; 1.0 m on walls and decks, 0.5 m on chimneys, no grid on LOD1. Per-face tag overrides (`over={"+z": …}`) and skipped faces (`skip=("-z",)`) |
| `cbox(lo, hi, tag, c)` | **Chamfered box**: 6 faces, 12 edge strips, 8 corner triangles | `c` is the bevel: 2–3 cm on posts, beams and boards, 1–1.5 cm on trim and furniture, 0.8 cm on small props. Falls back to `gbox` below 4 mm. No bevels on LOD1 |
| `beam(p0, p1, w, h, tag, up)` | A rectangular beam between two points | Knee braces, rafters, sledge runners, skis carried in a rack |
| `tube(points, r, sides, tag)` | A round tube along a polyline, capped | Gutters (r 6.5 cm, 6 sides), downpipes (4.5 cm), pole shafts, cables (8 sides close, 4 far) |
| `loft(rings, tag)` | Rings of equal length joined in order, ends capped | Snow, roof caps, skis, boards, visitor clothing |
| `wall(side, pos, a0, a1, z0, z1, openings, tag, limit)` | A one-sided wall with **real openings** and their **reveals** | Openings are (centre, width, bottom, top); the reveal faces run 18 cm into the wall. `limit(a)` clips the top under a sloped roof (gables). The wall grid stays about 1 m |
| `window(...)`, `door(...)`, `lantern(...)` | The parts of §8.6 | |
| `snow_roll(p0, p1, width, height)` | Rounded snow along a ledge | §8.5 |
| `roof_cap`, `icicles`, `bank` | The Heavy snow on and around a building | §8.5 |
| `props.*` | Ski rack with skis and poles, bench, sledge, firewood stack, wheelie bins, house number, door mat, flower box with fir sprigs | LOD0 only, §8.7 |

### 8.3 Detail kinds (the detail atlas)

The detail of a surface is a greyscale *tint* (multiplied with the palette colour) plus a *height* for a subtle normal. In the Blender pilot these are procedural shader nodes on the `Detail` UV in metres; for the game they are baked once into the shared detail atlas (§4.2). The look per kind:

| Kind | Pattern | Tint | Relief | Roughness |
| --- | --- | --- | --- | --- |
| `plain` | Soft noise (scale 10) | 0.96 ± 0.08 | none | 0.8 |
| `planks_h` | Horizontal boards 16 cm high, groove 7 % of a board, each board ± 10 % brightness, wood grain along the board | groove 0.55 × | grooves, 0.25 | 0.75 |
| `planks_v` | The same, vertical, boards 20 cm wide | as above | as above | 0.75 |
| `louvre` | Shutter slats 5.5 cm, 30 % gap, no grain | gap 0.55 × | 0.5 | 0.6 |
| `plaster` | Fine noise (scale 22, detail 8), roughcast | 0.92 ± 0.12 | 0.18 | 0.92 |
| `shingle` | Brick pattern 40 × 26 cm, half offset, mortar 1.2 cm; each row a little darker at its lower edge | 0.86–1.04, row shade 0.86–1.02 | 0.45 | 0.7 |
| `logends` | Voronoi cells (scale 7): light cores, dark bark rims | 0.4–1.0 | 0.5 | 0.8 |
| `metal` | Faint noise (scale 8) | 0.96 ± 0.08 | none | 0.45, metallic 0.5 |
| `glass` | Vertical gradient per 1.3 m (sky reflection) | 0.65–1.0 | none | 0.08 |
| `lit` | Plain, emissive | 1.0 | none | 0.3, emission 0.6 |
| `snow` | AO-driven colour: shade blue `#6b99db` (linear 0.42, 0.6, 0.86) in the folds to snow white `#f5f8ff` (0.96, 0.975, 1.0) on top, by AO^1.6; large soft noise (scale 1.2) ± 8 % | — | 0.35 | 0.55 |
| `ice` | Palette `snow-shade`, glossy | — | none | 0.12 |
| fabric (visitors) | Not in the pilot: down quilting and soft-shell seams come from the shape (§8.8); a faint fabric texture is optional | | | |

Colour choices that proved themselves in the pilot: **plinths in grey roughcast** (`concrete` + `plaster`; white plaster disappears against snow), **gutters and downpipes in `steel`** (`galvanised` renders as a white line), **shutters in `motor-green` louvres**, roof in `slate` shingles, cladding in `timber`, trim and structure in `timber-dark`, gables in `timber-light` vertical boards, deck in `deck-timber`.

### 8.4 Ambient occlusion and weathering

- Bake with Cycles, type AO, target vertex colours, 96 samples, **AO distance 1.2 m** (world light settings).
- The body is baked **with the snow cap hidden**, so it looks right on bare days; the cap is baked **with the body under it**.
- Then remap every corner: `ao = 0.3 + 0.7 × ao^0.85` (deep corners keep 30 % light, the rest stays bright).
- **Snow lying on snow** (snow faces below 0.15 m) gets AO 1.0: a dark contact line there reads as a cartoon outline.
- **Weathering**: every non-snow face below 0.6 m is darkened linearly to 84 % at the ground (splash and damp at the foot of walls). Nothing else: no streaks, no rust.
- Expected values on a building: AO 0.25–1.0, mean around 0.55–0.6 before the remap.

### 8.5 Snow on and around a building

| Part | Recipe |
| --- | --- |
| Roof cap (Heavy) | Lofted over the full roof length at 16 stations (1 on LOD1). The cross-section follows the roof `k.CAP_T` = 0.42 m thick, rounds over the ridge 4 cm higher, and ends at each eave in a **drooping lip**: a 6-point nose reaching 31 cm past the eave and 13 cm below it. Inner stations get random jitter of −3…+5 cm out and −5…+3 cm down per point, so the lip is uneven; the end stations shrink to 90 % and drop 10 cm, so the gables are soft |
| Snow rolls | A 7-point rounded profile (3 on LOD1) along every rail top (16 × 15 cm), window sill (16 × 9 cm), flower box (24 × 8 cm), the chimney cap (50 × 12 cm) and the firewood roof (60 × 14 cm). Ends shrink to 75 % |
| Icicles | Under both eaves, a 5-sided cone every 20–40 cm with 60 % chance: radius 2.5–5.5 cm, length 8–50 cm (one in five 1.6 × longer), tag `snow-shade` / `ice` |
| Banks | Lumpy banks where the roof drops its snow, 45 cm beyond the drip line: 2.4 m wide, 45 cm high (75–115 % per station, every 0.8 m), with **wide shallow skirts** so they grow out of the ground snow; gaps in front of doors and steps |

The snow levels themselves (None, Light, Moderate, Heavy) stay as specified per model type; this recipe is the Heavy geometry, and Light and Moderate use the shared snow shader on the roof.

### 8.6 Buildings: the Medium Regular apartment as the worked example

The approved pilot, 12 × 9 m, eaves at 3.0 m, roof pitch 25°, 1.0 m overhang, a 1.5 m deep covered veranda along the front. Every other building uses the same parts at its own size.

| Part | Measures and parts |
| --- | --- |
| Walls | Timber `planks_h` on all four sides, from the plinth (0.9 m) or the veranda deck (0.3 m) up to the eaves; the front wall runs up under the veranda roof. Openings with 18 cm reveals |
| Plinth | Grey roughcast, 0.9 m high, 10 cm proud of the wall plane, with a `timber-dark` drip board on top (7 cm, bevel 1.2 cm) |
| Gables | `timber-light` vertical boards above the eaves, a small window (0.9 × 0.9 m) in each, a floor band (16 cm) between level and gable |
| Corner boards | 18 cm wide, 4 cm proud, `timber-dark`, bevel 1 cm, both faces of each corner |
| Windows | 1.1 × 1.3 m (sides 1.0 × 1.2 m), sill at 1.1 m. **Glass 11 cm behind the wall face.** White frame 7 cm, a mullion and a transom at 68 % of the height, all set 4–12 cm into the opening. `timber-dark` trim 10 cm at the sides and a 13 cm head board with a 6 cm drip; a sill 12 cm wider than the opening on each side, 7 cm thick, 9 cm proud |
| Shutters | `motor-green` louvres, each half the window's width, 3.5 cm thick, 2 cm proud, 10 cm beside the trim; on Regular designs, not on gable windows |
| Flower boxes | Under the front windows: 22 cm high, 22 cm deep, on two brackets, six fir sprigs each (squashed octahedra, 16–22 cm) |
| Door | 1.0 × 2.1 m: 8 cm frame, a `planks_v` leaf 10 cm behind the face with two raised panels and a glazed light above them, a brass handle, a 14 cm head trim |
| Entrance | Lantern beside the door (graphite body, lit glass 16 × 24 cm, 25 cm off the wall at 2.15 m), house number plate, door mat, entrance step 16 cm |
| Roof | `slate` shingles on top, `timber` plank soffit underneath, 22 cm thick, `timber-dark` fascia and barge boards, ridge cap 32 × 8 cm, 13 rafter ends per eave (12 × 16 cm), purlin ends at the gables, `steel` gutters and downpipes |
| Chimney | 60 × 60 cm plaster stack 0.9 m above the ridge, slate cap plate, four stone corner posts and a top plate |
| Veranda | Deck boards (`deck-timber`), posts 18 × 18 cm, a beam, knee braces 0.62 m, railings 0.72 m high with vertical boards every 15 cm and a capping rail |
| Props | Bench under a front window, sledge against the wall, firewood stack with log ends under the gable, ski rack with three pairs of skis and two pairs of poles, two wheelie bins |
| LOD1 | The same outline: walls with recessed windows and a sill, posts and beams without braces, flat railings, the roof slab with fascia; no props, no bevels, no grid. Snow cap as one loft |

Measured: LOD0 11,587 triangles (body 9,510, Heavy cap 2,077), LOD1 1,290; the old model had 2,332 and 372. Within the 12,000 / 3,600 budget. To stay within budget, small trim (window trim, shutters) gets no bevel: at 40 m nobody sees a 0.8 cm bevel on a 3.5 cm board.

**Other building types** apply the same parts. Regular and Luxurious differ in spending, not detail (§6): Luxurious swaps the roughcast plinth for cut stone, louvres for larger glazing, board railings for carved ones, adds lanterns and a name board. Hotels repeat the parts per module, with the cladding, balconies and roof lines continuing across module joints.

### 8.7 Props

Props are LOD0 only, count towards the budget and sit within 1.5 m of the walls so they never block placement. Every building has at least three, chosen to say what it is (§7). Recurring measures: ski rack 1.1 m high with skis 1.65 m; bench seat 0.43 m high, 1.5 m long; firewood stack 1.15 m high under a board roof; wheelie bins 0.6 × 0.7 × 1.0 m; door mat 0.8 × 0.5 m.

### 8.8 Visitors and staff

The figure is built in `visitor_kit` style: tubes of elliptical rings around bone-weighted centres, each vertex carrying its **colour region** (jacket, trousers, headwear, accent, equipment, skin, hair, or fixed with its own palette swatch) and up to 4 / 2 / 1 bone weights at LOD0 / 1 / 2. The rig (24 body bones plus 4 gear bones), the male-space modelling with the female proportions mapped in (`female_map`, 1.80 m and 1.68 m), the gear bones and the animation clips stay as they are, so the new figures play the existing clips. Ring counts: torso 12 sides, legs 9, arms 8, head and headwear 10 at LOD0; 7 / 5 / 5 / 7 at LOD1, which also drops every second ring. Fabric is smooth-shaded; fixed parts and equipment stay flat-shaded with sharp edges. Equipment, helmets and lenses are glossy, fabric is matte.

Measures below are for the male figure in its T-pose (arms along ±X at shoulder height 1.42 m); (a, b) are the half-widths across and front-to-back.

| Part | Recipe |
| --- | --- |
| Legs | Centre x ±0.10 m. Rings (z: a, b): 0.98: 9.4, 9.4 cm · 0.88: 9.2, 9.5 · 0.76: 8.2, 8.8 · 0.64: 7.1, 7.8 · 0.55: 6.7, 7.5 (knee, shifted 1.2 cm forward) · 0.46: 6.4, 7.0 · 0.38: 6.6, 7.2 · 0.31: 7.3, 7.7 · hem 0.25: 7.8, 8.3. Looser by cut: two-piece +0.8 cm, baggy +2.8 cm with the hem at 0.20 (over the boot), one-piece +0. Women's hips 8 % wider above 0.80 m |
| Pelvis | Trousers colour, 0.84–1.0 m, a 17.6 × 11.6 cm ellipse, under every two-piece jacket |
| Jacket | Rings (z: a, b): hem 0.90 (quilted 0.89, one-piece 0.86): 19.2, 13.0 (a flared hem) · 0.98: 18.3, 12.2 · 1.06: 16.8, 11.5 (women's waist × 0.86) · 1.15: 17.2, 11.8 · 1.24: 18.3, 12.5 · 1.32: 19.7, 13.4 (women's chest 14.2, 1.5 cm forward) · 1.38: 20.7, 13.0 (shoulders) · 1.42: 20.5, 11.8 · 1.455: 15.0, 10.0 · 1.475: 9.5, 8.0. Baggy: longer and wider, hem at 0.78 m, 25 × 16.5 cm, +2 cm all round. **Quilted down**: the profile resampled every 7 cm with every second ring 1.4 / 1.2 cm proud, the chambers |
| Jacket details | **Accent shoulder yoke** 1.37–1.445 m, 4 mm proud of the jacket, its vertices at the same angles as the jacket's (otherwise the band cuts through the facets). **Zip** a 12 mm dark strip down the front. **Hip pockets** 9 × 10 cm with an accent flap, on two-piece and quilted jackets. **Stand-up collar** 1.455–1.56 m (lowered from 1.578 m so the jaw shows). A stowed **hood roll** behind the collar when the hood is not worn |
| Arms | Rings along X (x: a, b): 0.13: 7.8, 8.2 · 0.20: 7.2, 7.4 · 0.30: 6.3, 6.4 · 0.40: 5.7, 5.7 · 0.47: 5.3, 5.5 (elbow) · 0.55: 5.0, 5.1 · 0.64: 4.8, 4.7 · cuff 0.695–0.715: 5.3–5.6. Quilted +1 cm on alternate rings, baggy +1.2 cm |
| Mittens | Accent colour, a gauntlet cuff from 0.69 m over the sleeve, a flat hand (4.7 × 3.0 cm) to 0.885 m, and a three-ring **thumb** angled forward |
| Boots | A foot lofted from heel (+7.5 cm) to toe (−19.5 cm), 12–14 cm wide; a cuff to 0.30 m for skiers, 0.24 m for snowboarders; a dark 2.2 cm sole; three steel **buckles** on the outer side of ski boots at 0.12, 0.19 and 0.26 m |
| Head | Neck 1.47–1.585 m (r 5.2 cm). Skull from chin 1.548 to crown 1.802 m, widest 8.5 × 10.0 cm at 1.695 m, jaw from 1.565 m. A small nose wedge and ears; no other facial features. Two small dark eye hints only when no eyewear is worn |
| Hair | A shell over the skull when no helmet or hood is worn, plus a style: long (to 1.44 m at the back), ponytail, bob (to 1.575 m, its top at 1.70 m under a beanie or cap), shaggy; optional beard |
| Helmet | Shell 11.8 × 13.3 cm at the rim, crown at 1.846 m; the rim sits at 1.625 m at the back and the sides and rises 7 cm over the brow; three dark vents. **Goggles**: a curved dark lens (`cab-glass`) across ±72° at 1.638–1.705 m, 1.4 cm thick, an accent frame and an accent strap round the back |
| Beanie | 1.68–1.842 m with a turn-up (1.68–1.725 m, 6 mm proud) and an accent bobble (r 3.5 cm) |
| Cap | Crown to 1.836 m, a 20 cm curved peak, worn forward or backward |
| Hood | An open shell 1.4 cm thick around the back and sides; the face opening is ±36–42° wide up to 1.79 m (±58° at the crown) and edged with an 8 mm proud rim, so it does not read as long hair |
| Eyewear | Sunglasses: a curved dark band across ±62° at 1.64–1.668 m. Goggles without a helmet: as on the helmet, tighter |
| Backpack | Accent colour, 1.03–1.39 m on the back, with two shoulder straps |
| Skis | 1.70 m (1.50–1.85 by person): tip 4.7 cm half-width at 17 cm, waist 3.6 cm, tail 4.3 cm; the tip rises 6.8 cm over its first 17 cm, the tail 1.4 cm; 1.6 cm thick; graphite toe and heel pieces on a steel plate |
| Poles | 1.20 m: a steel shaft tapering from 9.5 to 6 mm, a 16 cm rubber grip, an 8-sided basket (r 4.8 cm) 9 cm above the tip |
| Snowboard | 1.55 × 0.268 m (waist 0.248), nose and tail rising 4.2 cm, 1.4 cm thick; two bindings with a base plate, a 22 cm highback on the heel side and two dark straps |

Measured with gear: LOD0 2,490–3,080 triangles for the 20 designs and 2,660–3,190 for staff, LOD1 770–960. Seven designs and three staff figures were up to 7 % over the 3,000 / 900 budget: trim them by dropping the pocket boxes on quilted designs and one torso ring, before raising the budget. LOD2 keeps today's figure (84–192 triangles).

**The 20 designs** are today's catalogue characters ([visitors.md](visitors.md) §2) with these extras:

| Design | Cut, headwear, hair | Extras |
| --- | --- | --- |
| female.ski.01 | Two-piece, helmet, ponytail | — |
| female.ski.02 | Quilted down, beanie, long | Sunglasses |
| female.ski.03 | One-piece, helmet | — |
| female.ski.04 | One-piece, beanie | Goggles |
| female.ski.05 | Two-piece, cap | Sunglasses, backpack |
| female.ski.06 | Quilted down, hood, bob | Sunglasses |
| female.ski.07 | One-piece, hood | — |
| female.snowboard.01 | Baggy, beanie | Goggles |
| female.snowboard.02 | Baggy, hood | Sunglasses, backpack |
| female.snowboard.03 | Baggy, helmet | — |
| male.ski.01 | Two-piece, helmet | Backpack |
| male.ski.02 | Quilted down, beanie | Sunglasses |
| male.ski.03 | Two-piece, cap | Sunglasses |
| male.ski.04 | Quilted down, hood | — |
| male.ski.05 | One-piece, helmet | — |
| male.ski.06 | One-piece, beanie | Goggles |
| male.ski.07 | Baggy, helmet | Backpack |
| male.snowboard.01 | Baggy, beanie | Goggles |
| male.snowboard.02 | Baggy, cap | Sunglasses |
| male.snowboard.03 | Baggy, hood | Goggles, backpack |

Hair, beards and builds stay as in the current catalogue (`build_visitors.CHARACTERS`).

**Random looks** follow [visitors.md](visitors.md) §2 (the palette per sport, never a white jacket, trousers never the jacket colour, headwear and accent half from the palette and half from neutrals, equipment bright or classic, 6 skin tones, 6 hair colours, height 0.94–1.06). Rental visitors wear `rental-blue` and `slate`.

**Staff marks** are fixed-colour panels laid on the jacket, 4 mm proud and 5 mm thick, following its profile (angles from the front, 180° is the middle of the back):

| Staff | Body colours (region → swatch) | Marks |
| --- | --- | --- |
| Instructor | jacket and trousers `instructor-orange`, headwear `snow`, accent `rubber`, equipment `snow` | `snow` waist stripe 1.03–1.09 m all round; `snow` back panel 1.22–1.35 m across 148–212° |
| Mechanic, worker | one-piece `signal-red`, collar and belt (trousers region) `rubber`, headwear `rubber`, accent `rubber`, equipment `concrete` | `galvanised` bands round the chest (1.20–1.235 m), upper arms (0.26–0.30 m along the arm, above the elbow) and shins (0.33–0.37 m); `rubber` tool belt 0.985–1.03 m and a pouch on the right hip |
| Medical staff | jacket and trousers `snow`, headwear, accent and equipment `signal-red`; no shoulder yoke | `signal-red` cross on the back: upright 1.16–1.38 m across 168–192°, bar 1.24–1.30 m across 150–210° |

### 8.9 Lessons from the pilots

- Bevels pay off on big edges (posts, beams, fascia, plinth), not on 3 cm trim: drop those first when a model is over budget.
- Grid the big flat faces (about 1 m), otherwise the vertex AO has no points to darken.
- On buildings with many windows (lodging: up to 130 on the Large hostel) the windows are the biggest cost: a full kit window with shutters and a flower box costs about 260 triangles. Keep the full window for the show front and use a lean one elsewhere (glass 11 cm in, the frame as one ring of front and inner faces, sill, head trim: about 50 triangles); from the game camera the difference does not show.
- A white or light-grey part against snow (white plaster, galvanised gutters) disappears or turns into a bright line; use a mid grey or a darker metal.
- Never let the snow's AO go dark where it meets other snow.
- A band laid around a tube must use the tube's own vertex angles, or it z-fights with the facets.
- From the default game camera the **roof is about 70 % of what you see of a building**, so roofs, snow and props carry the look in normal play; walls and windows show when the player tilts or zooms in. Heavy snow profits most.
- People are 20–40 px tall at the closest zoom: what reads there is the silhouette, the clothing parts in separate colours (yoke, collar, mittens, boots, headwear) and the gear; faces never.

### 8.10 Review set

Every converted model gets these renders and a report, made by its script:

- **Stage**: EEVEE, 64 samples, view transform **Standard** (AgX washes out the palette); one sun of strength 2.6, warm white (1.0, 0.95, 0.88), 1.5° wide, from front-left above; world colour sky (0.52, 0.68, 0.92) at strength 0.5; a ground plane in snow white (0.96, 0.975, 1.0). A stronger sun clips the Heavy snow to flat white.
- **Game camera**: 60° vertical field of view at 40, 150 and 350 m, pitch 25° at 40 m rising to 55° at 1,800 m (`CameraSettings.asset`), at 1920 × 1080, plus the same frame **cropped to the model at its true pixel size** (enlarged 4 × with nearest-neighbour for review): this is what the player sees.
- **Close views**: old and new side by side, bare and Heavy, front and back, and a 512 × 512 build thumbnail.
- **Visitors**: each design in a pose from the existing clips (the pose solver of `animate_visitors.py`), new next to current with the same colours; one design in eight random looks; a crowd of 36 random visitors from the game camera at 40 m; staff from the front and the back.
- **Night**: the model at 21:00 with its lights on, from the game camera at 150 m and close: lit windows with their interior and warmth variation, lit entrances with their light pools, and nothing lit in the build thumbnail.
- **Report**: triangles per object and LOD against §5 and the frame-time test of the model's spec (for buildings: a village of 200 copies, day and night).

## 9. The pilots (approved 2026-12-18)

Two pilots tested the level before the rest of the catalogue follows. Both were approved as the target look: "realistic, but not hyper-realistic, and no cartoon elements".

**Medium Regular apartment.** Built with §8.2–8.6 next to the current model and compared at 40, 150 and 350 m. Findings: the extra detail shows at 40 m and when tilting; at 150 m the difference is modest but the snow and roof read as real; Heavy snow profits most. 11,587 / 1,290 triangles against 2,332 / 372 before.

**Apartment conversion (measured 2026-12-18).** All 8 apartments are converted (game-art-detail-apartments), built from the shared parts in `art/blender/buildings/building_parts.py`. Triangles LOD0 / LOD1 in the game:

| Design | Regular | Luxurious | Budget LOD0 |
| --- | --- | --- | --- |
| Small | 8,598 / 744 | 9,778 / 938 | 10,000 |
| Medium | 10,284 / 974 | 11,986 / 1,200 | 12,000 |
| Double | 13,870 / 1,476 | 15,792 / 1,770 | 16,000 |
| Large | 21,634 / 2,410 | 21,974 / 2,610 | 22,000 |

Before: 1,672–7,368 / 300–904. The 200-copy village (`NightLightVillageTests`, 1280 × 720, Medium, laptop RTX 1000 Ada) keeps the same draw and set-pass calls (1,287 / 19 at noon, 535 / 15 at night, one shared detail material); CPU render 1.20 → 1.12 ms at noon, GPU 1.70 → 2.16 ms at noon and 1.38 → 1.39 ms at 20:30. Far inside the frame budget, so the LOD0 switch distance is unchanged. (Measured on a quiet machine; repeats with other work running spread up to 2 ms CPU and 8.7 ms GPU, and the night runs, which draw the same impostors as before, rose as much, so that spread is machine load, not the models.)

**Visitors and staff.** The 20 designs rebuilt with §8.8, posed with the game's own clips, each next to the current figure in the same colours, plus random looks, a crowd and the three staff uniforms. Findings: at 40 m the crowd reads as different people in real clothing, the separate yoke, collar, mittens, headwear and gear show at true pixel size, and instructors, workers and medics stand out at a glance.

Reference pictures in [look-and-feel/](look-and-feel/):

| Picture | Shows |
| --- | --- |
| `apartment_compare_close_heavy.png` | Current (left) and new (right) Medium Regular apartment in Heavy snow |
| `apartment_game_camera_40m_heavy.png` | The same pair from the game camera at 40 m, true pixel size |
| `apartment_entrance_close.png` | Windows, shutters, flower boxes, door, lantern and veranda up close |
| `visitors_new.png`, `visitors_current.png` | Five men's designs, new and current, same colours and poses |
| `visitors_variety.png` | One design in eight random looks |
| `visitors_crowd_40m_x4.png` | 36 random visitors from the game camera at 40 m, true pixels enlarged 4 × |
| `staff_front.png`, `staff_back.png` | Instructors, mechanics and medics, front and back |

## 10. Open questions

- **Closer inspection zoom.** Should inspecting a building or a visitor allow the camera to come closer than 40 m (for example 20 m), so LOD0 detail is actually seen? Or should LOD0 budgets drop because the player never gets that close?
- **Detail atlas size on tablets.** 2048 × 2048 with a normal map fits the Medium tier; the Low tier may drop the normal map and keep only the vertex-colour AO.
- **Order of conversion.** Agreed start: the shared kit and the Unity detail material, then apartments and visitors with staff (the pilots). Suggested after that: the other buildings (accommodation, venues, services) → lift stations, towers and carriers → vehicles and cars → nature.
- ~~**Interior atlas content.** Which cells (curtains, lamps, people at a bar) and how many, and whether venues get their own sheet.~~ Decided (game-art-detail-night-look): one shared 512 × 512 sheet of 8 cells in a 4 × 2 grid, generated by `art/blender/interior_atlas.py`. Rooms in the top row (curtains half drawn, a ceiling lamp over a table, a back wall with a picture, a shelf with a lamp) for accommodation; busy cells below (a bar counter, silhouettes, a crowded table, and a dance floor with coloured spots that only dancings use) for venues. No separate venue sheet; warmth and brightness per window add the variation. See `apartment_night_21h_close.png`.
- **Medical staff in the game.** The uniform is ready, but medics and rescuers are not shown as figures yet; they come with injuries and rescues ([emergency-services.md](emergency-services.md)).
