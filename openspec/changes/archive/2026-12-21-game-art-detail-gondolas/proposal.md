# Proposal

> GitHub issue: [#166 3D detail: gondolas (Gondola 8 and 10)](https://github.com/hexmasternl/mogul/issues/166)

## Why

The gondola is the resort's flagship lift: it links villages, carries pedestrians both ways and is the lift players zoom in on and follow. Today its stations are flat glazed boxes of about 3,100 triangles (budget 14,000), its towers reuse plain chair-lift parts and its cabins are 376-triangle octagons. The approved look-and-feel standard ([docs/look-and-feel.md](../../../docs/look-and-feel.md) §7.2, recipe §8, budgets §5, review set §8.10) asks for honest lift engineering: a big glazed hall with a steel roof, the rail loop inside, a turnstile line and a mezzanine; a lighter open mid-station; towers like the chair lifts' sized for the gondola; cabins with rounded corners, framed windows, sliding doors with a seam, a hanger arm, a roof cap and ski racks. This is one sub-issue of the look-and-feel pass (#151).

## What Changes

- **Stations rebuilt with the shared detail kit** (`game-art-detail-foundation`, #152) for Gondola 8 and 10: base (drive) and top (return) stations with a glazed hall on a concrete plinth with steps, a steel roof with bevelled frame, panel seams and the Heavy snow lip, recessed hall glazing with mullions, the rail loop and conveyor tyres visible inside, a turnstile line at the entrance, a mezzanine over the drive (control room and machine room at the base, tensioning carriage housed at the top), the operator cabin with windows, a door and a lamp fitting, maze barriers with posts and the lift sign with its number, using the shared station parts from `game-art-detail-chair-lifts` (#164). The base station keeps its parking rail with spare cabins.
- **Mid-station** as a lighter, open version: the same roof and steel language on open or partly glazed sides, two through rails, platforms on both sides, line sheaves where the cable leaves and rejoins the line, no bullwheel; still told apart from base, top and a detachable chair-lift terminal.
- **Towers** use the shared tower parts of #164 (foundation, ladder, work platform, sheave trains with individual outer wheels) and the wide mast segment of `game-art-detail-detachable-lifts` (#165), with the gondola's own head sized for its gauge, support and compression variants, 8–40 m.
- **Cabins** for both types: rounded corners, a frame around large windows, sliding doors with a visible seam in the open and closed poses, the hanger arm to the grip, a roof cap that carries snow, ski racks on the outside, riders visible through the windows. The six cabin colours keep working through the palette offset on the body, with one mesh and no extra material.
- **Cables** follow the shared lift cable look (round, 8 sides close and 4 far, slight sag, galvanised with a darker core line).
- **Budgets** (`gondola-models` spec): station 24,000, mid-station 20,000, 40 m tower 2,400, cabin 1,400 triangles at LOD0, LOD1 within 30 %; the 5,000 m Gondola 10 with a mid-station re-measured, budget raised from 200,000 to 340,000.
- **Unity**: re-exported FBX on the foundation's detail material; `ModelImport`, `GondolaLiftView` (station and merged tower meshes) and `GondolaCabinDrawer` (instanced cabins, colour offset, door poses) carry the detail UV and AO colour, keep the material count and instancing.
- **Night**: stations, towers and cabins stay dark (look-and-feel §6.1); lamp fittings are modelled unlit; previews and thumbnails stay unlit.
- **Review set** (§8.10) and triangle report from `build_gondola.py`, and a line frame-time check.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `gondola-models`: base, top and mid-station, towers, cabins and cable at the look-and-feel level; shared detail materials; new LOD0 budgets and a re-measured whole-line budget; stations dark at night.

## Assumptions & open questions

- **Assumption:** the mid-station budget is 20,000 triangles (§5 gives one station figure; the mid-station is lighter but has two platforms and two through rails).
- **Assumption:** the 5,000 m Gondola 10 line budget becomes 340,000 triangles at full detail (about 140 cabins at 1,400, about 25 towers at up to 2,400, two stations at 24,000 and a mid-station at 20,000); the measured figure is written into the spec if it lands lower.
- **Assumption:** the cabin body keeps its colour through the palette UV offset on UV0; the detail atlas on UV1 and the AO colour are untouched by the offset, so no per-colour mesh or material is needed.
- **Assumption:** the turnstile line is a static row of gate posts with arms and a reader at the hall entrance; it does not change the simulation.
- **Assumption:** lift stations stay dark at night as look-and-feel §6.1 says, including the lamp over the operator door; cabins carry no interior light.
- **Assumption:** tower parts (foundation, ladder, platform, sheave wheels) and shared station parts (operator hut, ramps, maze barriers, lift sign) come from #164 and the wide mast segment from #165; this change only re-specifies what is gondola-specific.
- **Open:** gondolas keep running for the last descent after the uphill queue closes; should their halls or cabins light up in the evening? §6.1 says no today; a change belongs to #156 (`game-art-detail-night-look`).
- **Open:** whether the instanced cabins' LOD0 switch (150 m) or the towers' (400 m) must move closer to hold the frame budget with the heavier models; decided by the line frame-time check.

## Impact

- Blender: `art/blender/lifts/gondola/gondola_kit.py`, `build_gondola.py` on `art/blender/detail_kit.py` and the chair / detachable kits; re-exported models in `game/Assets/Mogul/Content/Models/Lifts/Gondola/`.
- Unity: `Editor/Import/ModelImport.cs` (gondola remaps), `Presentation/Lifts/Gondola/GondolaLiftView.cs`, `GondolaCabinDrawer.cs`, `GondolaLiftModelInfo.cs`, `Editor/Lifts/GondolaLiftPrefabBuilder.cs`, build thumbnails; gondola model tests and a line frame-time test.
- Spec: `gondola-models`.
- No simulation, save format, price or balance changes. Outside MVP scope (§15) as an art pass; part of the approved look-and-feel programme (#151).
- Depends on `game-art-detail-foundation` (#152), `game-art-detail-chair-lifts` (#164) and `game-art-detail-detachable-lifts` (#165); night parts follow `game-art-detail-night-look` (#156).
