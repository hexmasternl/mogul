using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// game-play-gondola-lift task 8.2 as a play-mode scenario in the Game scene on the real base map. A Gondola 8 with
    /// a mid-station runs up from the valley. The top's only slope is red, down to the mid-station; a blue slope runs
    /// from the mid-station back to the base, and a small hotel stands by the base. Beginners and intermediates stay
    /// there, and the game runs a January day. The test checks:
    /// <list type="bullet">
    /// <item>the price is charged;</item>
    /// <item>cabins open their doors at all three stations;</item>
    /// <item>intermediates ride to the mid-station and ski the blue slope;</item>
    /// <item>beginners ride up and down again;</item>
    /// <item>beginners at the top at 16:00 ride down and get home;</item>
    /// <item>the lift wears, and its panel recolours the cabins and slows the lift.</item>
    /// </list>
    /// </summary>
    public sealed class GondolaScenarioPlayTests : HudFixture
    {
        private const int Beginners = 12;
        private const int Intermediates = 12;
        private const float Side = 45f; // the slopes run this far beside the line, clear of the towers

        private static GameSession Session => SimulationRunner.Current.Session;

        private sealed class Site
        {
            public float2 Base;

            public float2 Top;

            public float Mid;

            public List<float> Towers;

            public float2 Dir;

            public float2 Offset;

            public SlopeRequest Red;

            public SlopeRequest Blue;
        }

        [UnityTest]
        public IEnumerator Gondola8WithAMidStation_RedTopBlueMid_RunsADay()
        {
            yield return NewGame();
            var runner = SimulationRunner.Current;
            var session = Session;
            runner.GameSpeed = 0f; // the test advances the session itself
            session.InPlayArea = _ => true;
            session.Ledger.Set(500_000_000);
            session.Maintenance.BreakdownScale = 0; // no random breakdown in the one day the test runs
            session.DebugInvent(GondolaLiftCatalogue.ResearchId);
            var type = GondolaLiftCatalogue.Gondola8;
            var log = new System.Text.StringBuilder("[GondolaScenario] ");

            var site = FindSite(session, log);
            if (site == null)
            {
                Debug.Log(log.ToString());
                Assert.Inconclusive("no valley site for a gondola with a red top and a blue mid-station slope on this map");
            }

            // The gondola: the price is charged.
            var plan = session.PlanGondolaLine(type, site.Base, site.Top, site.Mid, site.Towers);
            Assert.IsTrue(plan.IsValid);
            var quote = session.QuoteGondolaLine(plan);
            var balance = session.Ledger.BalanceTaler;
            var built = new BuildGondolaLiftCommand(type.Id, site.Base, site.Top, site.Mid, site.Towers, quote).Execute(session);
            Assert.IsTrue(built.Built, "the gondola is built");
            var lift = built.Lift;
            Assert.IsTrue(lift.HasMidStation);
            Assert.AreEqual(balance - quote.TotalTaler, session.Ledger.BalanceTaler, "the price is charged");
            log.AppendFormat(CultureInfo.InvariantCulture, "Gondola 8 ({0:F0}, {1:F0}) at {2:F0} m to ({3:F0}, {4:F0}) at {5:F0} m, mid-station at {6:F0} m, {7} towers, {8} cabins, Tl {9:N0}. ",
                site.Base.x, site.Base.y, session.Field.AltitudeAt(site.Base.x, site.Base.y), site.Top.x, site.Top.y, session.Field.AltitudeAt(site.Top.x, site.Top.y),
                site.Mid, site.Towers.Count, lift.CabinCount, quote.TotalTaler);

            // The slopes, down the ground beside the line: red from the top to the mid-station, blue from there to the base.
            var line = lift.Line;
            var top = GondolaLegs.StationPoint(line, 2);
            var mid = GondolaLegs.StationPoint(line, 1);
            var bottom = GondolaLegs.StationPoint(line, 0);
            var red = session.BuildSlope(site.Red);
            Assert.IsTrue(red.Built, "the red slope is built: " + string.Join(", ", red.Estimate.Plan.Issues.Select(i => i.Kind)));
            var b = site.Blue;
            var blue = session.BuildSlope(new SlopeRequest(b.StartCentre, b.StartDiameter, b.EndCentre, b.EndDiameter, b.BendPoints, b.Width, startZoneId: red.Slope.EndZoneId));
            Assert.IsTrue(blue.Built, "the blue slope is built: " + string.Join(", ", blue.Estimate.Plan.Issues.Select(i => i.Kind)));
            Assert.AreEqual(PisteColour.Red, red.Slope.Colour);
            Assert.AreEqual(PisteColour.Blue, blue.Slope.Colour);
            var topZone = red.Slope.StartZoneId;
            var midZone = red.Slope.EndZoneId;
            var baseZone = blue.Slope.EndZoneId;
            Assert.IsTrue(session.SlopeNetwork.FindZone(topZone).Contains(top), "the red slope starts at the top station");
            Assert.IsTrue(session.SlopeNetwork.FindZone(midZone).Contains(mid), "and ends at the mid-station, where the blue one starts");
            Assert.IsTrue(session.SlopeNetwork.FindZone(baseZone).Contains(bottom), "the blue slope ends at the base station");
            Assert.AreEqual(1, session.SlopeNetwork.Slopes.Count(s => s.StartZoneId == topZone), "the top's only slope is the red one");

            var net = session.VisitorWorld.Network;
            Assert.GreaterOrEqual(net.Zone(topZone), 0);
            Assert.GreaterOrEqual(net.Zone(midZone), 0);
            Assert.GreaterOrEqual(net.Zone(baseZone), 0);
            var upToMid = GondolaLegs.Id(lift.Id, 0, 1);
            Assert.IsTrue(net.Lifts.ContainsKey(upToMid), "the gondola joins the network as legs");
            Assert.IsTrue(net.LiftAllowed(GondolaLegs.Id(lift.Id, 0, 2), VisitorSkill.Beginner), "a beginner may ride to the red-only top: the gondola takes them down");

            // A small hotel by the base; beginners and intermediates arrive the evening before Tuesday 12 January 2027.
            var hotelAt = bottom - site.Dir * 90f - site.Offset;
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 40, hotelAt);
            var day = DayIndexOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            var beginners = new List<Visitor>();
            var intermediates = new List<Visitor>();
            for (var i = 0; i < (Beginners + Intermediates) / 2; i++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
                var skill = i < Beginners / 2 ? VisitorSkill.Beginner : VisitorSkill.Intermediate;
                foreach (var id in group.Members)
                {
                    var v = session.Visitors.Registry.Find(id);
                    v.Skill = skill;
                    (skill == VisitorSkill.Beginner ? beginners : intermediates).Add(v);
                }
            }

            // The day: cabins through every station, who rides where.
            var stationsVisited = new HashSet<int>();
            var cabinDoorsOpen = new bool[3];
            var beginnerUp = new HashSet<int>();
            var beginnerDown = new HashSet<int>();
            var intermediateToMid = new HashSet<int>();
            var intermediateOnBlue = new HashSet<int>();
            var onRed = new HashSet<int>();
            void Watch()
            {
                for (var s = 0; s < 3; s++)
                {
                    var x = lift.CabinX(0);
                    foreach (var up in new[] { true, false })
                    {
                        if (s == 0 && up == false || s == 2 && up)
                        {
                            continue; // the end stations have one side each
                        }

                        if (math.abs(x - lift.UnloadX(s, up)) < 25.0 && lift.DoorsOf(0) == GondolaDoorPose.Open)
                        {
                            cabinDoorsOpen[s] = true;
                        }
                    }
                }

                foreach (var v in beginners)
                {
                    if (v.State == VisitorState.Riding && GondolaLegs.TryDecode(v.LiftId, out var liftId, out var from, out var to) && liftId == lift.Id)
                    {
                        (to > from ? beginnerUp : beginnerDown).Add(v.Id);
                    }
                }

                foreach (var v in intermediates)
                {
                    if (v.State == VisitorState.Riding && GondolaLegs.TryDecode(v.LiftId, out var liftId, out _, out var to) && liftId == lift.Id && to == 1)
                    {
                        intermediateToMid.Add(v.Id);
                    }

                    var edge = v.State == VisitorState.Skiing ? world.Network.Edge(v.Edge) : null;
                    if (edge != null && edge.RefId == blue.Slope.Id)
                    {
                        intermediateOnBlue.Add(v.Id);
                    }

                    if (edge != null && edge.RefId == red.Slope.Id)
                    {
                        onRed.Add(v.Id);
                    }
                }
            }

            // Motion runs in real time while the calendar runs 15 times faster by day, so one cabin passes a
            // station every 3 calendar minutes and a ride takes calendar hours; the test watches until the evening.
            var stuckMax = 0;
            void WatchAll()
            {
                Watch();
                stuckMax = math.max(stuckMax, session.Visitors.StuckToday);
            }

            yield return StepUntil(session, VisitorSystem.At(day, 15.95), WatchAll);
            for (var s = 0; s < 3; s++)
            {
                if (cabinDoorsOpen[s])
                {
                    stationsVisited.Add(s);
                }
            }

            var roundTripsBy16 = beginnerUp.Intersect(beginnerDown).Count();
            log.AppendFormat(CultureInfo.InvariantCulture, "By 16:00: cabin 0 opened at stations [{0}]; beginners up {1}, down {2}, both {3} of {4}; intermediates to the mid-station {5}, on blue {6}, on red {7} of {8}. ",
                string.Join(",", stationsVisited), beginnerUp.Count, beginnerDown.Count, roundTripsBy16, beginners.Count, intermediateToMid.Count, intermediateOnBlue.Count,
                onRed.Count, intermediates.Count);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, stationsVisited, "cabins run through all three stations and open there");
            Assert.Greater(intermediateToMid.Count, 0, "intermediates get off at the mid-station");
            Assert.Greater(intermediateOnBlue.Count, 0, "and ski the blue slope from there");
            Assert.IsEmpty(beginners.Where(v => v.State == VisitorState.Skiing && world.Network.Edge(v.Edge)?.RefId == red.Slope.Id), "no beginner on the red slope");

            // 16:00: two more beginner guests stand at the top; they ride down and get home. They are put there on the hour:
            // a 0.1 s step is only 1.5 calendar seconds now, so put there at 15:57 they glide to the station before 16:00 and,
            // having no pass, walk down the mountain to buy one.
            Debug.Log(log.ToString());
            // Lift opening hours (game-play-lift-opening-hours): queues close at 17:30, so the two are put there at 17:00
            // with a pass for the day; a beginner on the red-only top rides down to the mid-station before closing.
            yield return StepUntil(session, VisitorSystem.At(day, 17.0), WatchAll);
            var latecomers = session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
            var atTop = latecomers.Members.Select(id => session.Visitors.Registry.Find(id)).ToList();
            foreach (var v in atTop)
            {
                v.Skill = VisitorSkill.Beginner;
                v.PassUntilDay = day;
                session.Visitors.DropAt(world, v.Id, world.Network.Zone(topZone), VisitorSystem.At(day, 17.0));
            }

            var topIds = new HashSet<int>(atTop.Select(v => v.Id));
            var rodeDownFromTop = new HashSet<int>();
            yield return StepUntil(session, VisitorSystem.At(day, 20.9), () =>
            {
                WatchAll();
                foreach (var v in atTop)
                {
                    if (v.State == VisitorState.Riding && GondolaLegs.TryDecode(v.LiftId, out var liftId, out var from, out var to) && liftId == lift.Id && from == 2 && to < from)
                    {
                        rodeDownFromTop.Add(v.Id);
                    }
                }
            });

            var roundTrips = beginnerUp.Intersect(beginnerDown).Count(id => !topIds.Contains(id));
            var condition = session.Maintenance.ConditionOf(lift.Id).Percent;
            log.AppendFormat(CultureInfo.InvariantCulture, "By 21:00: beginners up and down {0}; {1} of {2} put at the top rode down; stuck at most {3}; condition {4:F1} %. ",
                roundTrips, rodeDownFromTop.Count, atTop.Count, stuckMax, condition);
            Debug.Log(log.ToString());
            Assert.Greater(roundTrips, 0, "beginners ride up and down again");
            Assert.AreEqual(atTop.Count, rodeDownFromTop.Count, "visitors at the top ride down before closing");
            Assert.AreEqual(0, stuckMax, "nobody is stuck");

            yield return StepUntil(session, VisitorSystem.At(day + 1, 7.0), null);
            log.AppendFormat(CultureInfo.InvariantCulture, "Next morning: {0} of them home. ", atTop.Count(v => v.State == VisitorState.InAccommodation));
            Assert.IsTrue(atTop.All(v => v.State == VisitorState.InAccommodation), "and get home");

            // Wear, and the panel: a colour swatch recolours the cabins, − slows the lift.
            Assert.Less(condition, 100.0, "the lift wears");

            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, lift.Id)));
            var details = GameUi.Details;
            Assert.IsTrue(details.IsOpen, "the gondola's panel opens");
            var content = (LiftDetailsContent)details.Content;
            yield return Frames(2);
            Assert.IsNotNull(content.Gondola, "the gondola rows");
            details.Body.ScrollTo(content.Gondola.Swatches[3]); // the swatches sit below the panel's fold, as the player scrolls to them
            yield return Frames(2);
            Click(content.Gondola.Swatches[3], touch: true);
            yield return null;
            Assert.AreEqual(3, lift.CabinColour, "the swatch recolours the cabins");
            yield return Frames(2); // the view draws its cabins every frame
            var view = Object.FindAnyObjectByType<GondolaLiftPresenter>().Views.First(w => w.Lift == lift);
            Assert.AreEqual(3, view.Cabins.DrawnColour, "the cabins are drawn in the new colour");

            var speed = lift.State.TargetSpeed;
            Assert.IsNotNull(content.SlowerButton, "a gondola has speed buttons");
            details.Body.ScrollTo(content.SlowerButton);
            yield return Frames(2);
            Click(content.SlowerButton, touch: true);
            yield return null;
            log.AppendFormat(CultureInfo.InvariantCulture, "Panel: colour {0}, speed {1:F1} -> {2:F1} m/s ({3}).", lift.CabinColour, speed, lift.State.TargetSpeed, content.SpeedLabel.text);
            Debug.Log(log.ToString());
            Assert.Less(lift.State.TargetSpeed, speed, "− slows the lift");
        }

        /// <summary>
        /// A gondola site found along a steepest-descent path down the mountain, so the slopes never climb. On the path
        /// a top point, a mid point and a valley point are chosen where the path is nearly straight, the upper section
        /// is red and the lower one blue. The gondola runs parallel to the path, 45 m to one side, so its stations fall
        /// inside the slopes' zones and its towers stay clear of the slopes.
        /// </summary>
        private static Site FindSite(GameSession session, System.Text.StringBuilder log)
        {
            var type = GondolaLiftCatalogue.Gondola8;
            var field = session.Field;
            var terrain = session.TowTerrain;
            var gondolaSite = session.GondolaSite();
            var tally = new Dictionary<string, int>();
            var paths = 0;
            for (var z = 200f; z < field.DepthMetres - 200f; z += 100f)
            {
                for (var x = 200f; x < field.WidthMetres - 200f; x += 100f)
                {
                    if (field.AltitudeAt(x, z) < Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor + 250f)
                    {
                        continue;
                    }

                    var path = Descend(field, new float2(x, z));
                    if (path.Count < 200)
                    {
                        continue;
                    }

                    paths++;
                    var site = SiteOn(session, type, terrain, gondolaSite, path, tally);
                    if (site != null)
                    {
                        log.AppendFormat(CultureInfo.InvariantCulture, "Search: {0} paths; {1}. ", paths, Tally(tally));
                        return site;
                    }
                }
            }

            log.AppendFormat(CultureInfo.InvariantCulture, "Search: {0} paths; {1}. ", paths, Tally(tally));
            return null;
        }

        private const float PathStep = 5f;

        /// <summary>The steepest way down from <paramref name="start"/> in 5 m steps, until the ground is flat or climbs.</summary>
        private static List<float2> Descend(HeightField field, float2 start)
        {
            var path = new List<float2> { start };
            var p = start;
            var altitude = field.AltitudeAt(p.x, p.y);
            for (var i = 0; i < 800; i++)
            {
                var fall = field.FallDirectionAt(p.x, p.y);
                if (math.lengthsq(fall) < 1e-8f)
                {
                    break;
                }

                var next = p + math.normalize(fall) * PathStep;
                var a = field.AltitudeAt(next.x, next.y);
                if (a >= altitude - 0.01f || next.x < 100f || next.y < 100f || next.x > field.WidthMetres - 100f || next.y > field.DepthMetres - 100f)
                {
                    break;
                }

                path.Add(next);
                p = next;
                altitude = a;
            }

            return path;
        }

        /// <summary>The steepest 30 m window (degrees) of the path between two indices.</summary>
        private static float Steepest(HeightField field, List<float2> path, int from, int to)
        {
            var window = (int)(SlopeLimits.SteepnessWindow / PathStep);
            var steepest = 0f;
            for (var i = from; i + window <= to; i++)
            {
                var drop = field.AltitudeAt(path[i].x, path[i].y) - field.AltitudeAt(path[i + window].x, path[i + window].y);
                steepest = math.max(steepest, math.degrees(math.atan2(drop, SlopeLimits.SteepnessWindow)));
            }

            return steepest;
        }

        private static Site SiteOn(GameSession session, GondolaLiftType type, ITowTerrain terrain, GondolaSite gondolaSite, List<float2> path, Dictionary<string, int> tally)
        {
            var field = session.Field;
            const int stride = 10; // 50 m
            for (var c = path.Count - 1; c >= 0; c -= stride)
            {
                var valley = path[c];
                if (field.AltitudeAt(valley.x, valley.y) > Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor + 250f)
                {
                    break; // the base stays in the valley
                }

                for (var a = c - stride; a >= 0; a -= stride) // the shortest line first: rides take calendar hours
                {
                    var length = math.distance(path[a], valley);
                    if (length < GondolaLiftCatalogue.MinLength + 20f || length > 2600f)
                    {
                        continue;
                    }

                    var dir = (path[a] - valley) / length; // uphill
                    var normal = new float2(dir.y, -dir.x);
                    for (var b = c - stride; b > a; b -= stride) // the lowest mid-station first
                    {
                        var midAlong = math.dot(path[b] - valley, dir);
                        if (midAlong < 400f || length - midAlong < 400f)
                        {
                            continue;
                        }

                        var upper = Steepest(field, path, a, b);
                        var lower = Steepest(field, path, b, c);
                        if (upper <= SlopeLimits.BlueMax + 1f || upper > SlopeLimits.RedMax - 1f || lower <= SlopeLimits.GreenMax + 1f || lower > SlopeLimits.BlueMax - 1f)
                        {
                            Count(tally, "colours");
                            continue;
                        }

                        foreach (var side in new[] { 1f, -1f })
                        {
                            var offset = normal * side * Side;
                            var b0 = valley + offset;
                            var t0 = path[a] + offset;
                            var towers = GondolaLineChecker.FillInTowers(type, b0, t0, midAlong, new List<float>(), terrain, gondolaSite);
                            if (towers == null || !session.PlanGondolaLine(type, b0, t0, midAlong, towers).IsValid)
                            {
                                Count(tally, "gondola");
                                continue;
                            }

                            if (!ClearOfTheLift(path, a, c, b0, dir, midAlong, length, towers))
                            {
                                Count(tally, "in the way");
                                continue;
                            }

                            var red = Request(path, a, b);
                            var blue = Request(path, b, c);
                            var redPlan = session.EstimateSlope(red).Plan;
                            var bluePlan = session.EstimateSlope(blue).Plan;
                            if (!redPlan.IsValid || !bluePlan.IsValid || redPlan.Profile.Colour != PisteColour.Red || bluePlan.Profile.Colour != PisteColour.Blue)
                            {
                                Count(tally, "slopes " + (redPlan.IsValid ? redPlan.Profile.Colour.ToString() : redPlan.Issues[0].Kind.ToString()) + "/"
                                             + (bluePlan.IsValid ? bluePlan.Profile.Colour.ToString() : bluePlan.Issues[0].Kind.ToString()));
                                continue;
                            }

                            var line = new GondolaLiftLine(type.Id, b0, t0, System.Array.Empty<Mogul.Simulation.Lifts.Chair.ChairTower>(), midAlong);
                            if (math.distance(GondolaLegs.StationPoint(line, 2), red.StartCentre) > ZoneDiameter * 0.5f - 5f
                                || math.distance(GondolaLegs.StationPoint(line, 1), red.EndCentre) > ZoneDiameter * 0.5f - 5f
                                || math.distance(GondolaLegs.StationPoint(line, 0), blue.EndCentre) > ZoneDiameter * 0.5f - 5f)
                            {
                                Count(tally, "zones");
                                continue;
                            }

                            return new Site { Base = b0, Top = t0, Mid = midAlong, Towers = towers, Dir = dir, Offset = offset, Red = red, Blue = blue };
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Whether the path keeps 25 m from every planned tower and 40 m from every station (both well beyond the
        /// slope's half width), so the slopes can be built once the gondola stands.
        /// </summary>
        private static bool ClearOfTheLift(List<float2> path, int from, int to, float2 basePoint, float2 dir, float midAlong, float length, List<float> towers)
        {
            for (var i = from; i <= to; i++)
            {
                var p = path[i];
                foreach (var along in towers)
                {
                    if (math.distance(p, basePoint + dir * along) < 25f)
                    {
                        return false;
                    }
                }

                foreach (var along in new[] { 0f, midAlong, length })
                {
                    if (math.distance(p, basePoint + dir * along) < 40f)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private const float ZoneDiameter = 160f;

        /// <summary>A slope along the path from index <paramref name="from"/> to <paramref name="to"/>, with a bend point every 40 m.</summary>
        private static SlopeRequest Request(List<float2> path, int from, int to)
        {
            var bends = new List<float2>();
            for (var i = from + 8; i < to - 4; i += 8)
            {
                bends.Add(path[i]);
            }

            return new SlopeRequest(path[from], ZoneDiameter, path[to], ZoneDiameter, bends);
        }

        private static void Count(Dictionary<string, int> tally, string key) => tally[key] = tally.TryGetValue(key, out var n) ? n + 1 : 1;

        private static string Tally(Dictionary<string, int> tally) => string.Join(" ", tally.OrderByDescending(k => k.Value).Select(k => k.Key + "=" + k.Value));

        /// <summary>Steps the session to <paramref name="until"/>, calling <paramref name="each"/> every 10 steps.</summary>
        private static IEnumerator StepUntil(GameSession session, long until, System.Action each)
        {
            var steps = 0;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                steps++;
                if (steps % 10 == 0)
                {
                    each?.Invoke();
                }

                if (steps % 2000 == 0)
                {
                    yield return null;
                }
            }

            each?.Invoke();
        }

        /// <summary>The local day index of a calendar date (as <see cref="VisitorSystem.DayOf"/> counts days).</summary>
        private static long DayIndexOf(int year, int month, int dayOfMonth)
        {
            var target = new System.DateTime(year, month, dayOfMonth);
            for (long d = 0; d < 4000; d++)
            {
                if (Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(VisitorSystem.At(d, 12.0)).Date == target)
                {
                    return d;
                }
            }

            Assert.Fail("no such date");
            return 0;
        }
    }
}
