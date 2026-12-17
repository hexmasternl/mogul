# Tasks

## 1. Junction zones and colours in the network

- [x] 1.1 Give `SlopeZone` an optional host (`HostSlopeId`, `HostDistance` along the host's run) and expose the host's centre-line point for it; add `SlopeNetwork` queries for the way on from a junction zone (host and distance), the slopes merged into a host, and junction zones on a host. Verify with EditMode tests for `slope-network` *End zone on another slope* and *Way on from a junction*, and `slope-junctions` *Query from a junction*.
- [ ] 1.2 Split slope colour into steepness colour and network colour (design D3): way-on colour from the host's segments below the junction, chained through hosts that end in junction zones, cached and invalidated on `Changed`. Verify with EditMode tests for *Steep pitch above the junction*, *Chained junctions*, *Red into blue*, *Blue into red* and `slope-network` *Merged slope raised*.
- [ ] 1.3 Make the current colour start from the network colour and keep the groomer-kind check on the steepness colour; keep merged slopes and hosts as separate grooming candidates. Verify with EditMode tests for `slope-grooming` *Raised merged slope with moguls*, `slope-junctions` *Two slopes in the grooming run*, and the existing groomer-kind tests.
- [ ] 1.4 Make `SlopeValleyConnection` treat a junction zone as reaching the valley when its host does, and keep the host's lift clearance and sections unchanged by junction zones. Verify with EditMode tests for *Valley reached through a junction* and *Host keeps its clearance*.

## 2. Merging in Draw slope

- [ ] 2.1 In the planner, find the merge candidate after every step-3 change (same end zone, first entry into the host strip above its last end section; design D2) and expose it with the merge point. Verify with EditMode tests for *Same end zone, overlapping on the way*, *Different end zone* and *Overlap only near the bottom*.
- [ ] 2.2 Add the merge edit: cut the line at the merge point, drop lower bend points, create or join the junction zone (host width rounded up to 10 m, 40–160 m), lock it as shared, and record it on the undo stack. Verify with EditMode tests for *Cut at the merge point*, *Second slope merges at the same place* and `slope-creator` *Undo a merge*.
- [ ] 2.3 Exclude ground inside any built slope's outline from the merged slope's tree, rock and smoothing price and work, and suppress the dead-end warning when the way on reaches a lift. Verify with EditMode tests for *Overlap not charged* and *Shortened preview* (price and length drop, no dead-end warning).
- [ ] 2.4 Add the **Merge into Slope N** step-bar button (44×44 px), the merge-point mark on the preview, the "Joins Slope N" text and the raised colour text "Red (joins Slope N)", and the confirmation dialog with Merge and Cancel when the colour would rise. Verify with PlayMode tests for *Button appears*, *No candidate*, *Blue into red, confirmed*, *Blue into red, cancelled* and *Red into blue*, driven by taps only.
- [ ] 2.5 On Confirm, build the merged slope ending in its junction zone, with markers in the network colour. Verify with a PlayMode test that confirms a merged slope, checks the balance dropped by the shown price, and checks the junction zone is drawn as one area of snow with the host.

## 3. Visitors, details, save and demolition

- [ ] 3.1 Hand visitors over at a merged slope's official end point to the host at the junction distance, and apply the skill check to the merged slope's current colour and the host's current colour below the junction. Verify with EditMode tests for *Merged run* and *Beginner kept off*, and that a visitor on the host passes the junction without stopping.
- [ ] 3.2 Show "Joins Slope N", the raised colour with "<colour> on its own", and "Joined by …" in the slope details panel, updating when the network changes. Verify with PlayMode tests for `slope-details` *Merged slope* and *Host slope*.
- [ ] 3.3 Save and load the zone host fields, and add them to the save-coverage checks. Verify with EditMode tests for *Round trip* (`slope-junctions`) and that a save without the fields loads with no junction zones.
- [ ] 3.4 Handle demolition: a demolished host leaves its junction zones as ordinary end zones and its merged slopes recolour; a demolished merged slope removes an unused junction zone; the host's confirmation lists merged slopes that become dead ends. Verify with EditMode tests for *Host demolished* and *Top demolished*, and a PlayMode test of the confirmation list.
- [ ] 3.5 Update `docs/slopes.md` §4 Junctions and §8 Scope, and `docs/simulator.md` §3 junction nodes, to describe merging as built. Verify by reading the updated sections against the `slope-junctions` spec.

## 4. Integration

- [ ] 4.1 Run the full EditMode and PlayMode suites. Verify with a scenario: two lifts' slopes merged into one bottom slope ending at a third lift's queue, a simulated day where visitors of matching skill ski both merged slopes and reach the third lift, and a night where all three slopes are groomed as separate slopes.

## Workflow follow-up

- Archive the change after review; close issue #143 and move it to Done on the board.
- If `game-play-grooming-order` or `game-play-avalanche-control` is archived first, merge their "Slope details panel" bullets with this change's before archiving.
