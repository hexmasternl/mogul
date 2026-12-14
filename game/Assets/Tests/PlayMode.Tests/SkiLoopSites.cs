using System.Collections;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests
{
    /// <summary>
    /// A T-bar with a slope beside it and a hotel at its base on the base map, with expert guests who ski the loop
    /// (the same site search as SlopeEditorToolTests' connections test), for play-mode tests that need visitors
    /// arriving and skiing in a running game (game-ui-hud-updates 1.3).
    /// </summary>
    internal static class SkiLoopSites
    {
        private static string _lastIssues = string.Empty;

        /// <summary>
        /// Builds the loop and a hotel on <paramref name="session"/>, opens the resort and spawns
        /// <paramref name="groups"/> expert couples who arrive the evening before <paramref name="day"/> (a local day
        /// index); the calendar is set to 19:00 of the day before.
        /// </summary>
        public static void BuildLoopWithGuests(GameSession session, long day, int groups = 6)
        {
            session.InPlayArea = _ => true;
            session.Ledger.Set(500_000_000);
            session.Maintenance.BreakdownScale = 0;
            var (top, bottom, _) = BuildTBar(session);
            Assert.IsTrue(TrySlopeBeside(session, top, bottom, out var request), "a slope fits beside the T-bar");
            Assert.IsTrue(session.BuildSlope(request).Built, "the slope is built");

            var along = math.normalize(top - bottom);
            session.AddHotel(Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.IdOf(
                Mogul.Simulation.Accommodation.Hotels.HotelSize.Small, Mogul.Simulation.Accommodation.Hotels.HotelVariant.Regular), 40, bottom - along * 60f);
            session.SetOpenToPublic(true);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            for (var i = 0; i < groups; i++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
                foreach (var id in group.Members)
                {
                    session.Visitors.Registry.Find(id).Skill = VisitorSkill.Expert;
                }
            }
        }

        /// <summary>Steps <paramref name="session"/> to <paramref name="until"/> (game seconds), a frame every 2000 steps.</summary>
        public static IEnumerator StepUntil(GameSession session, long until)
        {
            var steps = 0;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                if (++steps % 2000 == 0)
                {
                    yield return null;
                }
            }
        }

        /// <summary>The local day index of a calendar date (as VisitorSystem.DayOf counts days).</summary>
        public static long DayIndexOf(int year, int month, int dayOfMonth)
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

        private static (float2 Top, float2 Bottom, int LiftId) BuildTBar(GameSession session)
        {
            var field = session.Field;
            for (var z = 300f; z < field.DepthMetres - 400f; z += 150f)
            {
                for (var x = 300f; x < field.WidthMetres - 300f; x += 150f)
                {
                    var p = new float2(x, z);
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    var top = p + math.normalize(uphill) * 400f;
                    var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, p, top).Execute(session);
                    if (!result.Built)
                    {
                        _lastIssues = "tow: " + string.Join(",", result.Plan?.Issues.Select(i => i.ToString()) ?? new string[0]);
                        continue;
                    }

                    var ends = session.LiftEnds().Last();
                    if (TrySlopeBeside(session, ends.Exit, ends.Entrance, out _))
                    {
                        return (ends.Exit, ends.Entrance, ends.LiftId);
                    }
                }
            }

            Assert.Inconclusive("no T-bar with room for a slope beside it on the base map: " + _lastIssues);
            return default;
        }

        private static bool TrySlopeBeside(GameSession session, float2 top, float2 bottom, out SlopeRequest request)
        {
            var along = math.normalize(top - bottom);
            var right = new float2(along.y, -along.x);
            const float diameter = 100f;
            foreach (var sign in new[] { 1f, -1f })
            {
                foreach (var offset in new[] { 40f, 45f })
                {
                    foreach (var bulge in new[] { 60f, 80f, 100f })
                    {
                        var start = top + right * sign * offset;
                        var end = bottom + right * sign * offset;
                        var bend = (start + end) * 0.5f + right * sign * bulge;
                        request = new SlopeRequest(start, diameter, end, diameter, new[] { bend });
                        var plan = session.PlanSlope(request);
                        if (plan.IsValid && session.CanAfford(session.EstimateSlope(request).Quote).IsOk)
                        {
                            return true;
                        }

                        _lastIssues = plan.IsValid ? "afford" : string.Join(", ", plan.Issues.Select(i => i.Kind + "@" + i.Along.ToString("0")));
                    }
                }
            }

            request = null;
            return false;
        }
    }
}
