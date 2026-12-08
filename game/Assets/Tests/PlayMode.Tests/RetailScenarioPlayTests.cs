using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// game-play-ski-rental-and-shop task 8.2 as a play-mode scenario in the Game scene on the real base map: a T-bar
    /// with a slope back to its base, a small hotel beside it, a ski garden and a ski school with an instructor, a
    /// rental beside them and a Slope-side shop near the lift's base; 500 stay guests (every fourth a beginner who
    /// rents) arrive the evening before a January Tuesday and the game runs two days. Checks the morning rental, the
    /// shoppers after skiing, the income categories, the night's Services for beginners against the same resort
    /// without the rental, and the frame time with the visitors out on the mountain (written to the log).
    /// </summary>
    public sealed class RetailScenarioPlayTests : SaveFixture
    {
        private const int VisitorCount = 500;

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        [UnityTest]
        public IEnumerator SchoolGardenRentalAndShop_500Visitors_TwoDays()
        {
            yield return NewGame();
            var runner = SimulationRunner.Current;
            var session = Game;
            runner.GameSpeed = 0f; // the test advances the session itself
            session.InPlayArea = _ => true;
            session.BalanceTaler = 100_000_000;

            var rig = CameraRig.Current;
            var near = rig != null ? rig.Settings.StartView.Focus : new float2(session.Field.WidthMetres, session.Field.DepthMetres) * 0.5f;
            if (!BuildLoop(session, near, out var lift))
            {
                Assert.Inconclusive("no T-bar loop could be built on this map");
            }

            // Ski garden and ski school near the lift's base, an instructor, the rental beside them, the shop at the lift.
            var garden = Ring(lift.Base, 80f, 900f, p => session.CheckSkiGarden(p, 0f).IsValid);
            Assert.IsNotNull(garden, "a ski garden spot near the lift");
            Assert.IsTrue(new BuildSkiGardenCommand(garden.Value, 0f).Execute(session).Built);
            var schoolAt = Ring(garden.Value, 40f, 400f, p => session.CheckSkiSchool(p, 0f).IsValid);
            Assert.IsNotNull(schoolAt, "a ski school spot near the garden");
            var school = new BuildSkiSchoolCommand(schoolAt.Value, 0f).Execute(session);
            Assert.IsTrue(school.Built);
            Assert.IsTrue(new HireInstructorCommand(school.School.Id).Execute(session), "an instructor is hired");

            var rentalDesign = RetailCatalogue.Get(RetailCatalogue.SkiRentalId);
            var rentalAt = Ring(schoolAt.Value, 20f, 280f, p => session.CheckRetail(rentalDesign, p, 0f).IsValid);
            if (rentalAt == null)
            {
                rentalDesign = RetailCatalogue.Get(RetailCatalogue.SlopeSideRentalId); // the school is not in the valley
                rentalAt = Ring(schoolAt.Value, 20f, 280f, p => session.CheckRetail(rentalDesign, p, 0f).IsValid);
            }

            Assert.IsNotNull(rentalAt, "a rental spot within 300 m of the ski school");
            var rental = new BuildRetailCommand(rentalDesign.Id, rentalAt.Value, 0f).Execute(session);
            Assert.IsTrue(rental.Built);
            var shopDesign = RetailCatalogue.Get(RetailCatalogue.SlopeSideShopId);
            var shopAt = Ring(lift.Entrance, 15f, 200f, p => session.CheckRetail(shopDesign, p, 0f).IsValid);
            Assert.IsNotNull(shopAt, "a Slope-side shop spot near the lift's base");
            var shop = new BuildRetailCommand(shopDesign.Id, shopAt.Value, 0f).Execute(session);
            Assert.IsTrue(shop.Built);
            var presenter = Object.FindAnyObjectByType<Mogul.Presentation.Buildings.Services.RetailPresenter>();
            Assert.IsNotNull(presenter.ViewOf(rental.Building.Id), "the rental stands in the world");
            Assert.IsNotNull(presenter.ViewOf(shop.Building.Id), "and so does the shop");

            // 500 stay guests arrive the evening before Tuesday 12 January 2027; every fourth is a beginner who rents.
            var day = DayIndexOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            for (var spawned = 0; spawned < VisitorCount; spawned += 4)
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, home, math.min(4, VisitorCount - spawned), 7, session.Calendar.GameSeconds);
            }

            var renters = 0;
            var i = 0;
            foreach (var v in session.Visitors.Registry.All)
            {
                var renter = i++ % 4 == 0;
                v.Skill = renter ? VisitorSkill.Beginner : VisitorSkill.Expert;
                v.Rental = renter;
                renters += renter ? 1 : 0;
            }

            Assert.GreaterOrEqual(session.Visitors.Registry.Count, VisitorCount);
            var log = new System.Text.StringBuilder("[RetailScenario] ");
            log.AppendFormat(CultureInfo.InvariantCulture, "{0} at ({1:F0}, {2:F0}), shop at ({3:F0}, {4:F0}), lift base ({5:F0}, {6:F0}); {7} visitors, {8} renters. ",
                rentalDesign.Name, rentalAt.Value.x, rentalAt.Value.y, shopAt.Value.x, shopAt.Value.y, lift.Base.x, lift.Base.y,
                session.Visitors.Registry.Count, renters);

            // Day 1 morning: rental visitors line up and rent.
            var maxLine = 0;
            yield return StepUntil(session, VisitorSystem.At(day, 12.0), () =>
            {
                maxLine = math.max(maxLine, session.Visitors.RentalLines.TryGetValue(rental.Building.Id, out var line) ? line.Visitors.Count : 0);
            });
            session.Visitors.RentalServedToday.TryGetValue(rental.Building.Id, out var servedMorning);
            log.AppendFormat(CultureInfo.InvariantCulture, "Morning: longest line {0}, served by 12:00 {1}. ", maxLine, servedMorning);
            Assert.Greater(maxLine, 1, "rental visitors line up at the rental");
            Assert.Greater(servedMorning, 0, "and rent in the morning");

            // Frame time with the visitors on the mountain, the camera on the lift.
            if (rig != null)
            {
                var mid = (lift.Base + lift.Top) * 0.5f;
                var heading = math.degrees(math.atan2(lift.Top.x - lift.Base.x, lift.Top.y - lift.Base.y)) + 90f;
                rig.SetView(new Mogul.Simulation.Viewing.CameraView(mid, heading, 35f, 260f));
            }

            var frames = new List<double>();
            for (var f = -30; f < 300; f++)
            {
                session.Advance(Time.deltaTime);
                yield return null;
                if (f >= 0)
                {
                    frames.Add(Time.unscaledDeltaTime * 1000.0);
                }
            }

            frames.Sort();
            var median = frames[frames.Count / 2];
            var p95 = frames[(int)(frames.Count * 0.95)];
            log.AppendFormat(CultureInfo.InvariantCulture, "Frame time with {0} visitors at 12:00, 1x: median {1:F2} ms, p95 {2:F2} ms, max {3:F2} ms ({4}x{5}, {6}). ",
                session.Visitors.Registry.Count, median, p95, frames[frames.Count - 1], Screen.width, Screen.height, SystemInfo.graphicsDeviceType);

            // Day 1 afternoon and evening: shoppers after skiing, then the income categories.
            var shoppersBefore16 = 0;
            yield return StepUntil(session, VisitorSystem.At(day, 15.9), () =>
                shoppersBefore16 = math.max(shoppersBefore16, session.Visitors.ShoppersIn(shop.Building.Id)));
            var shoppersAfter16 = 0;
            yield return StepUntil(session, VisitorSystem.At(day, 20.0), () =>
                shoppersAfter16 = math.max(shoppersAfter16, session.Visitors.ShoppersIn(shop.Building.Id)));
            session.Visitors.ShopSalesToday.TryGetValue(shop.Building.Id, out var sales);
            var categories = new IncomeCategories(session.Visitors.Income);
            var rentalIncome = categories.Get(IncomeCategories.Rental);
            var shopIncome = categories.Get(IncomeCategories.Shops);
            log.AppendFormat(CultureInfo.InvariantCulture, "Shoppers before 16:00 {0}, after {1}; sales {2}; rental income Tl {3}, shops Tl {4}, lift passes Tl {5}. ",
                shoppersBefore16, shoppersAfter16, sales, rentalIncome.Today, shopIncome.Today, categories.Get(IncomeCategories.LiftPasses).Today);
            Assert.Greater(shoppersAfter16, 0, "shoppers visit the shop after 16:00");
            Assert.Greater(rentalIncome.Today, 0, "rental income in its category");
            Assert.Greater(shopIncome.Today, 0, "shop income in its category");

            // The night, then day 2.
            yield return StepUntil(session, VisitorSystem.At(day + 1, 20.0), null);
            var after = categories.Get(IncomeCategories.Rental);
            log.AppendFormat(CultureInfo.InvariantCulture, "Day 2: rental today Tl {0}, season Tl {1}; shops season Tl {2}. ",
                after.Today, after.Season, categories.Get(IncomeCategories.Shops).Season);
            Assert.GreaterOrEqual(after.Season, rentalIncome.Today);

            // The night's Services for beginners against the same resort without the rental.
            var value = session.ResortValue;
            var result = value.Result;
            var beginner = value.Calculator.Segments.Segments.First(s => s.Skill == SkillProfile.Beginner && s.Budget == VisitorBudget.Standard);
            var withRental = result.Score(ResortFactor.Services, beginner.Index);
            var without = new ServicesProvider(new SessionServiceSource(session.SkiSchools, session.ServiceBuildings, session.SkiGardens));
            without.Prepare(new FactorContext(value.Tuning, result.PeakDemand));
            var withoutRental = without.Score(beginner);
            log.AppendFormat(CultureInfo.InvariantCulture, "Services for beginners: {0:F1} with the rental, {1:F1} without.", withRental, withoutRental);
            Debug.Log(log.ToString());
            Assert.Greater(withRental, withoutRental, "the rental raises Services for beginners");
            Assert.Less(median, 1000.0 / 60.0, "the 60 fps target holds with 500 visitors (median frame)");
        }

        private readonly struct Lift
        {
            public Lift(float2 @base, float2 top, float2 entrance)
            {
                Base = @base;
                Top = top;
                Entrance = entrance;
            }

            public float2 Base { get; }

            public float2 Top { get; }

            public float2 Entrance { get; }
        }

        /// <summary>Steps the session to <paramref name="until"/>, calling <paramref name="each"/> every 20 steps.</summary>
        private static IEnumerator StepUntil(GameSession session, long until, System.Action each)
        {
            var steps = 0;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                steps++;
                if (steps % 20 == 0)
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

        /// <summary>The first spot on rings around <paramref name="centre"/> (inner to outer) where <paramref name="ok"/> holds.</summary>
        private static float2? Ring(float2 centre, float from, float to, System.Func<float2, bool> ok)
        {
            for (var r = from; r <= to; r += 10f)
            {
                for (var a = 0f; a < 360f; a += 15f)
                {
                    var p = centre + r * new float2(math.sin(math.radians(a)), math.cos(math.radians(a)));
                    if (ok(p))
                    {
                        return p;
                    }
                }
            }

            return null;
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

        /// <summary>A T-bar of 330–400 m up the fall line near <paramref name="near"/>, a slope back to its base and a small hotel beside it.</summary>
        private static bool BuildLoop(GameSession session, float2 near, out Lift lift)
        {
            var field = session.Field;
            var candidates = new List<(float Distance, float2 At)>();
            for (var z = 80f; z < field.DepthMetres - 80f; z += 40f)
            {
                for (var x = 80f; x < field.WidthMetres - 80f; x += 40f)
                {
                    var d = math.distance(new float2(x, z), near);
                    if (d < 1500f)
                    {
                        candidates.Add((d, new float2(x, z)));
                    }
                }
            }

            var tried = 0;
            foreach (var (_, at) in candidates.OrderBy(c => c.Distance))
            {
                if (tried > 400)
                {
                    break;
                }

                var steep = field.SteepnessAt(at.x, at.y);
                var fall = field.FallDirectionAt(at.x, at.y);
                if (steep < 5f || steep > 30f || math.lengthsq(fall) < 1e-6f)
                {
                    continue;
                }

                tried++;
                var up = -math.normalize(fall);
                var side = new float2(up.y, -up.x);
                foreach (var length in new[] { 400f, 330f })
                {
                    var top = at + up * length;
                    session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId);
                    var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, at, top).Execute(session);
                    if (!tow.Built)
                    {
                        continue;
                    }

                    var ends = session.LiftEnds().First(e => e.LiftId == tow.Lift.Id);
                    var built = false;
                    foreach (var s in new[] { 1f, -1f })
                    {
                        if (session.BuildSlope(new SlopeRequest(ends.Exit + s * side * 40f + up * 30f, 120f, ends.Entrance + s * side * 40f - up * 30f, 120f)).Built)
                        {
                            built = true;
                            break;
                        }
                    }

                    if (!built)
                    {
                        break;
                    }

                    session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, ends.Entrance - side * 80f - up * 20f);
                    lift = new Lift(at, top, ends.Entrance);
                    return true;
                }
            }

            lift = default;
            return false;
        }
    }
}
