using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Saving;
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
    /// game-play-cable-car task 8.1 as a play-mode scenario in the Game scene on the real base map, with enough money.
    /// A Cable car 100 runs from the valley to the summit band, a slope runs from its top exit back down to its entrance, and a Panorama
    /// restaurant stands next to the top station. Expert guests stay in a small hotel by the base, the resort opens and
    /// the game runs a January day. The test checks:
    /// <list type="bullet">
    /// <item>the line is valid with 0–3 towers;</item>
    /// <item>visitors queue, board in cabin loads, ride up and ski the slope;</item>
    /// <item>the summit query reports the lift and the first-summit-lift event fires once;</item>
    /// <item>the restaurant shows "Summit view", and the lift panel "Summit station";</item>
    /// <item>saving and loading mid-trip resumes the cabins and riders.</item>
    /// </list>
    /// </summary>
    public sealed class CableCarScenarioPlayTests : HudFixture
    {
        private const int Guests = 30;

        /// <summary>The summit line the cable car sandbox found on the base map (CableCarSandboxBuilder); searched for when it no longer passes.</summary>
        private static readonly (float2 Base, float2 Top) KnownSummitLine = (new float2(775f, 751.92f), new float2(2275f, 3350f));

        private static GameSession Session => SimulationRunner.Current.Session;

        [UnityTest]
        public IEnumerator CableCar100ToTheSummit_WithASlopeAndAPanoramaRestaurant_RunsADay()
        {
            yield return NewGame();
            var runner = SimulationRunner.Current;
            var session = Session;
            runner.GameSpeed = 0f; // the test advances the session itself
            session.InPlayArea = _ => true;
            session.Ledger.Set(500_000_000);
            session.Maintenance.BreakdownScale = 0;
            session.DebugInvent(CableCarCatalogue.ResearchId);
            var type = CableCarCatalogue.CableCar100;
            var log = new System.Text.StringBuilder("[CableCarScenario] ");

            // The line: valley to the summit band, valid with 0–3 towers.
            var plan = session.PlanCableCarLine(type, KnownSummitLine.Base, KnownSummitLine.Top, null);
            if (!plan.IsValid || !plan.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base))
            {
                var found = CableCarSites.Find(session, type, summit: true, maxPlans: 2000);
                plan = found.Plan;
            }

            Assert.IsTrue(plan.IsValid, "the line is valid: " + string.Join(", ", plan.Issues.Select(i => i.Kind)));
            Assert.IsTrue(plan.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base), "its top station is in the summit band");
            Assert.That(plan.Towers.Count, Is.InRange(0, 3), "0–3 towers");

            var events = new List<int>();
            session.FirstSummitLiftBuilt += events.Add;
            var quote = session.QuoteCableCarLine(plan);
            var balance = session.Ledger.BalanceTaler;
            var built = new BuildCableCarCommand(type.Id, plan.Base, plan.Top, plan.Towers, quote).Execute(session);
            Assert.IsTrue(built.Built, "the cable car is built");
            var car = built.CableCar;
            Assert.AreEqual(balance - quote.TotalTaler, session.Ledger.BalanceTaler, "the price is charged");
            log.AppendFormat(CultureInfo.InvariantCulture, "Cable car 100 ({0:F0}, {1:F0}) at {2:F0} m to ({3:F0}, {4:F0}) at {5:F0} m, {6:F0} m, {7} towers, Tl {8:N0}. ",
                car.Line.Base.x, car.Line.Base.y, session.Field.AltitudeAt(car.Line.Base.x, car.Line.Base.y), car.Line.Top.x, car.Line.Top.y,
                car.Path.TopGroundAltitude, car.Length, car.Line.Towers.Count, quote.TotalTaler);

            // The summit query and the event, once.
            Assert.IsTrue(session.IsSummitLift(car.Id), "the summit query reports the lift");
            CollectionAssert.AreEqual(new[] { car.Id }, events, "the first-summit-lift event fires once");

            // A slope from the top exit back down.
            var exit = car.Line.Exit;
            var request = FindSlope(session, exit, car.Line.Entrance, log);
            Debug.Log(log.ToString());
            if (request == null)
            {
                Debug.Log(log.ToString());
                Assert.Fail("no slope down from the cable car's top exit");
            }

            var slope = session.BuildSlope(request);
            Assert.IsTrue(slope.Built, "the slope is built: " + string.Join(", ", slope.Estimate.Plan.Issues.Select(i => i.Kind)));
            Assert.IsTrue(session.SlopeNetwork.FindZone(slope.Slope.StartZoneId).Contains(exit), "the slope starts at the top exit");
            log.AppendFormat(CultureInfo.InvariantCulture, "Slope {0}, {1:F0} m. ", slope.Slope.Colour, math.distance(request.StartCentre, request.EndCentre));

            // A Panorama restaurant next to the top station; built after the lift, the second event stays away.
            var frame = car.Line.Frame;
            var restaurant = session.AddVenue(SummitStations.PanoramaRestaurantId, exit + frame.Right * 60f);
            Assert.IsTrue(session.HasSummitView(restaurant.Id), "the restaurant has a summit view");
            Assert.AreEqual(1, events.Count);

            // A small hotel by the base and expert guests arriving the evening before Tuesday 12 January 2027; open.
            var hotelAt = car.Line.Entrance - frame.Forward * 120f;
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 40, hotelAt);
            var day = DayIndexOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            session.SetOpenToPublic(true);
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            var guests = new List<Visitor>();
            for (var i = 0; i < Guests / 2; i++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
                foreach (var id in group.Members)
                {
                    var v = session.Visitors.Registry.Find(id);
                    v.Skill = VisitorSkill.Expert;
                    guests.Add(v);
                }
            }

            session.Step(); // the network refreshes on a step
            var net = world.Network;
            Assert.IsTrue(net.LiftAllowed(car.Id, VisitorSkill.Expert), $"the cable car is in the network (lift {net.Lifts.ContainsKey(car.Id)}, zones {net.Zone(slope.Slope.StartZoneId)}/{net.Zone(slope.Slope.EndZoneId)}, valley base {InValley(session, car.Line.Entrance)} end {InValley(session, request.EndCentre)})");

            // The day: who queues, how the cabins load, who rides and skis.
            var queued = new HashSet<int>();
            var rode = new HashSet<int>();
            var skied = new HashSet<int>();
            var loads = new List<int>();
            var boardedWhileMoving = false;
            var last = new int[2];
            var saved = false;
            void Watch()
            {
                foreach (var v in guests)
                {
                    if (v.State == VisitorState.Riding && v.LiftId == car.Id)
                    {
                        rode.Add(v.Id);
                    }

                    if (v.State == VisitorState.Skiing && rode.Contains(v.Id) && world.Network.Edge(v.Edge)?.RefId == slope.Slope.Id)
                    {
                        skied.Add(v.Id);
                    }
                }

                if (session.Visitors.Queues.TryGetValue(car.Id, out var queue))
                {
                    queued.UnionWith(queue);
                }

                for (var c = 0; c < 2; c++)
                {
                    var riders = car.RidersOn(c);
                    if (riders > last[c])
                    {
                        loads.Add(riders - last[c]);
                        boardedWhileMoving |= !car.AtBaseWithDoorsOpen(c);
                    }

                    last[c] = riders;
                }
            }

            yield return StepUntil(session, VisitorSystem.At(day + 1, 7.0), () =>
            {
                Watch();
                if (!saved && car.State.Phase == CableCarPhase.Travel && (car.RidersOn(0) + car.RidersOn(1)) > 0
                    && car.CabinDistance(car.CabinAUp ? 0 : 1) > car.Length * 0.3)
                {
                    saved = true;
                    SaveAndLoadMidTrip(session, car, log);
                }
            });

            log.AppendFormat(CultureInfo.InvariantCulture, "Day: {0} of {1} queued, cabin loads [{2}], {3} rode, {4} skied the slope. ",
                queued.Count, guests.Count, string.Join(",", loads), rode.Count, skied.Count);
            Debug.Log(log.ToString());
            Assert.Greater(queued.Count, 0, "visitors queue");
            Assert.IsNotEmpty(loads, "the cabins take riders");
            Assert.IsFalse(boardedWhileMoving, "riders board only at the base platform with the doors open");
            Assert.Greater(loads.Max(), 1, "they board in cabin loads, not one by one");
            Assert.GreaterOrEqual(loads.Sum(), queued.Count, "everyone who queued boarded");
            Assert.Greater(rode.Count, 0, "visitors ride up");
            Assert.Greater(skied.Count, 0, "and ski the slope from the top exit");
            Assert.IsTrue(saved, "a mid-trip save and load ran");

            // The panels: "Summit station" on the lift and "Summit view" on the restaurant.
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, car.Id)));
            yield return Frames(2);
            var lift = (LiftDetailsContent)GameUi.Details.Content;
            Assert.IsTrue(lift.ShowsSummitStation, "the lift panel shows Summit station");
            Assert.IsNotNull(lift.CableCar, "the cable car rows");
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Venue, restaurant.Id)));
            yield return Frames(2);
            var venue = (FoodAndDrinkDetailsContent)GameUi.Details.Content;
            Assert.IsTrue(venue.ShowsSummitView, "the restaurant shows Summit view");
            Assert.AreEqual(1, events.Count, "still one event");
        }

        /// <summary>
        /// Saves the game while a cabin with riders is travelling, loads it into a new session on the base map and checks
        /// the cabins, riders and their visitors come back and run on like the original.
        /// </summary>
        private static void SaveAndLoadMidTrip(GameSession session, CableCar car, System.Text.StringBuilder log)
        {
            var map = Object.FindAnyObjectByType<BaseMapLoader>().Map;
            var json = SaveFormat.ToJson(session.Capture());
            var loaded = GameSession.FromMap(map.LoadHeightField(), map.BuildCover());
            loaded.VisitorTuning = session.VisitorTuning;
            loaded.ResortValueTuning = session.ResortValueTuning;
            loaded.Regions = session.Regions;
            loaded.InPlayArea = session.InPlayArea;
            var events = 0;
            loaded.FirstSummitLiftBuilt += _ => events++;
            loaded.RestoreFrom(SaveFormat.FromJson(json));
            Assert.AreEqual(0, events, "loading raises no second summit event");

            var back = loaded.Lifts.FindCableCar(car.Id);
            Assert.IsNotNull(back, "the cable car is loaded");
            Assert.IsTrue(loaded.IsSummitLift(back.Id));
            Assert.AreEqual(CableCarPhase.Travel, back.State.Phase);
            Assert.AreEqual(car.CabinDistance(0), back.CabinDistance(0), 1e-6, "the cabins resume where they were");
            Assert.AreEqual(car.CabinAUp, back.CabinAUp);
            List<int> Riders(GameSession s, int liftId) => s.Visitors.Registry.All.Where(v => v.State == VisitorState.Riding && v.LiftId == liftId)
                .Select(v => v.Id * 2 + v.Carrier).OrderBy(i => i).ToList();
            var riders = Riders(session, car.Id);
            for (var c = 0; c < 2; c++)
            {
                Assert.AreEqual(car.RidersOn(c), back.RidersOn(c), $"riders in cabin {c}");
            }

            CollectionAssert.AreEqual(riders, Riders(loaded, back.Id), "the same visitors ride in the same cabins");
            log.AppendFormat(CultureInfo.InvariantCulture, "Saved {0:F0} m into the trip with {1} riders; ", car.CabinDistance(car.CabinAUp ? 0 : 1), riders.Count);

            // Both run on alike for 1,800 steps.
            for (var i = 0; i < 60 * 30 && car.State.Phase == CableCarPhase.Travel; i++)
            {
                session.Step();
                loaded.Step();
            }

            Assert.AreEqual(car.CabinDistance(0), back.CabinDistance(0), 1e-3, "and run on the same");
            CollectionAssert.AreEqual(Riders(session, car.Id), Riders(loaded, back.Id), "with the same riders");
            log.AppendFormat(CultureInfo.InvariantCulture, "loaded, both at {0:F0} m 1,800 steps later. ", car.CabinDistance(car.CabinAUp ? 0 : 1));
        }

        private const float ZoneDiameter = 160f;

        /// <summary>
        /// A slope from the top exit back down to the base: the shortest way over a 10 m grid that only goes down and
        /// never steeper than <see cref="WayDownDegrees"/> per step (Dijkstra from the exit), to within 50 m of
        /// <paramref name="target"/> (the lift entrance, so the end zone leads back onto the lift); a bend point at every cell along the way.
        /// </summary>
        private static SlopeRequest FindSlope(GameSession session, float2 exit, float2 target, System.Text.StringBuilder log)
        {
            var field = session.Field;
            const float cell = 10f;
            var nx = (int)(field.WidthMetres / cell);
            var nz = (int)(field.DepthMetres / cell);
            var altitude = new float[nx * nz];
            for (var z = 0; z < nz; z++)
            {
                for (var x = 0; x < nx; x++)
                {
                    altitude[z * nx + x] = field.AltitudeAt(x * cell, z * cell);
                }
            }

            // Past the start zone and its end section the way keeps the slope's middle section clear of the lift's stations and
            // towers (game-play-piste-lift-connections): no centre cell within half the width, the clearance and a cell of one.
            var parts = new SessionSlopeObstacles(session).AerialLiftParts();
            var margin = SlopeLimits.WidthDefault * 0.5f + SlopeLimits.AerialClearance + cell;
            var nearStart = ZoneDiameter * 0.5f + SlopeLimits.EndSectionLength - cell;
            var blocked = new bool[nx * nz];
            for (var i = 0; i < blocked.Length; i++)
            {
                var p = new float2(i % nx * cell, i / nx * cell);
                blocked[i] = math.distance(p, exit) > nearStart && parts.Any(part => part.Overlaps(p, margin));
            }

            var distance = new float[nx * nz];
            var from = new int[nx * nz];
            for (var i = 0; i < distance.Length; i++)
            {
                distance[i] = float.MaxValue;
                from[i] = -1;
            }

            var start = (int)math.round(exit.y / cell) * nx + (int)math.round(exit.x / cell);
            distance[start] = 0f;
            var open = new SortedSet<(float D, int I)> { (0f, start) };
            var maxGrade = math.tan(math.radians(WayDownDegrees));
            var reached = -1;
            var seen = 0;
            while (open.Count > 0)
            {
                var (d, i) = open.Min;
                open.Remove(open.Min);
                seen++;
                var px = i % nx;
                var pz = i / nx;
                var p = new float2(px * cell, pz * cell);
                if (math.distance(p, target) < 50f)
                {
                    reached = i;
                    break;
                }

                for (var dz = -1; dz <= 1; dz++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var qx = px + dx;
                        var qz = pz + dz;
                        if ((dx == 0 && dz == 0) || qx < 10 || qz < 10 || qx >= nx - 10 || qz >= nz - 10)
                        {
                            continue;
                        }

                        var q = qz * nx + qx;
                        if (blocked[q])
                        {
                            continue;
                        }

                        var step = cell * math.sqrt(dx * dx + dz * dz);
                        var drop = altitude[i] - altitude[q];
                        if (drop <= 0.01f || drop > step * maxGrade)
                        {
                            continue;
                        }

                        var nd = d + step;
                        if (nd < distance[q])
                        {
                            if (distance[q] < float.MaxValue)
                            {
                                open.Remove((distance[q], q));
                            }

                            distance[q] = nd;
                            from[q] = i;
                            open.Add((nd, q));
                        }
                    }
                }
            }

            if (reached < 0)
            {
                log.AppendFormat(CultureInfo.InvariantCulture, "Slope search: no way down to the base ({0} cells). ", seen);
                return null;
            }

            var path = new List<float2>();
            for (var i = reached; i >= 0; i = from[i])
            {
                path.Add(new float2(i % nx * cell, i / nx * cell));
            }

            path.Reverse();
            path[0] = exit;
            var bends = new List<float2>();
            for (var i = 1; i < path.Count - 1; i++)
            {
                bends.Add(path[i]);
            }

            var request = new SlopeRequest(path[0], ZoneDiameter, path[path.Count - 1], ZoneDiameter, bends);
            var plan = session.EstimateSlope(request).Plan;
            log.AppendFormat(CultureInfo.InvariantCulture, "Slope search: {0} cells, way down {1:F0} m to {2:F0} m altitude{3}. ", seen, distance[reached],
                altitude[reached], plan.IsValid ? string.Empty : ", fails: " + string.Join(", ", plan.Issues.Select(x => x.Kind + " at " + x.Along.ToString("F0", CultureInfo.InvariantCulture) + " m")) + " of " + plan.Length.ToString("F0", CultureInfo.InvariantCulture));
            return request;
        }

        private const float WayDownDegrees = 27f;

        /// <summary>Whether <paramref name="p"/> is in the valley, where slope ends walk to lift bases and homes.</summary>
        private static bool InValley(GameSession session, float2 p) =>
            session.Regions == null || session.Regions.Classify(p.x, p.y) == Mogul.Simulation.Terrain.Generation.MapRegion.Valley;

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
