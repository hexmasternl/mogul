using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The seeded smoke run of game-play-food-drink-catalogue-expansion task 8.3 on the real session: a starter resort
    /// (a T-bar, two slopes to the valley and an apartment) plus a Pizzeria and a Village Pub by the apartment and a Mountain
    /// Party Alm beside the slope, opened to the public and run for a week. Food &amp; drink income reaches the finance
    /// records, and every partygoer has left the Party Alm by 19:00. The party chance is raised to 1 so a small resort
    /// is sure to have partygoers to check.
    /// </summary>
    public sealed class FoodAndDrinkSeasonSmokeTests
    {
        private sealed class ValleyBelow : IMapRegions
        {
            public MapRegion Classify(float x, float z) => z < 350f ? MapRegion.Valley : MapRegion.Mountain;
        }

        [Test]
        public void AStarterResortWithVenues_EarnsFoodAndDrink_AndPartygoersAreDownBy1900()
        {
            var session = GameSession.FromMap(SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            session.Regions = new ValleyBelow();
            var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(1800f, 300f), new float2(1800f, 600f)).Execute(session);
            Assert.IsTrue(tow.Built, string.Join(", ", tow.Plan.Issues));
            SlopeSaveTests.AddTwoSlopes(session);
            var apartment = BuildApartmentNear(session, new float2(1700f, 240f));
            var apartmentRef = new StructureRef(StructureKind.Apartment, apartment.Id);
            session.SetNightlyPrice(apartmentRef, (int)(session.NightlyValueOf(apartmentRef) * 0.6));

            var pizzeria = session.AddVenue(VenueCatalogue.PizzeriaId, new float2(1640f, 200f));
            var pub = session.AddVenue(VenueCatalogue.VillagePubId, new float2(1700f, 150f));
            // 10 m west of slope 1 (30 m wide along x = 1840); in this test-only resort its deck overlaps the T-bar line.
            var alm = session.AddVenue(VenueCatalogue.PartyAlmId, new float2(1795f, 460f));
            var why = string.Join("; ", session.SlopeNetwork.Slopes.Select(s =>
                $"slope {s.Id} {s.ControlPoints[0]}→{s.ControlPoints[s.ControlPoints.Count - 1]} w{s.Width} valley {Mogul.Simulation.Slopes.SlopeValleyConnection.ReachesValley(session.SlopeNetwork, session.Regions, s)}"));
            Assert.IsTrue(session.PartySlopes.IsConnected(alm), "the Party Alm stands beside a slope to the valley: " + why);
            // The session hands its own VisitorTuning to the visitor system on every step, so the chance is raised there.
            session.VisitorTuning.PartyChance = 1f;
            session.SetOpenToPublic(true);

            var start = VisitorSystem.DayOf(session.Calendar.GameSeconds);
            var end = VisitorSystem.At(start + 7, 22.0);
            var partygoers = new HashSet<int>();
            var lateAtTheAlm = new List<string>();
            while (session.Calendar.GameSeconds < end)
            {
                session.Step();
                var t = session.Calendar.GameSeconds;
                var hour = VisitorSystem.HourOf(t);
                foreach (var v in session.Visitors.Registry.All)
                {
                    if (v.State != VisitorState.InVenue || v.VenueId != alm.Id)
                    {
                        continue;
                    }

                    if (v.VenueStop == VisitorSystem.StopParty)
                    {
                        partygoers.Add(v.Id);
                    }

                    if (hour >= 19.0 + 1.0 / 60.0 || hour < 8.0)
                    {
                        lateAtTheAlm.Add($"visitor {v.Id} at {hour:0.00} on day {VisitorSystem.DayOf(t) - start}");
                    }
                }
            }

            var season = session.Finance.Totals(FinancePeriod.Season);
            Assert.Greater(season.Of(FinanceCategory.FoodAndDrink), 0, "Food & drink income in the finance records");
            Assert.AreEqual(session.Visitors.Income.FoodAndDrinkSeason, season.Of(FinanceCategory.FoodAndDrink), "the income line matches the visits");
            Assert.Greater(partygoers.Count, 0, "skiers partied at the Party Alm");
            Assert.IsEmpty(lateAtTheAlm, "everyone is down by 19:00");
            TestContext.WriteLine($"Food & drink: Tl {season.Of(FinanceCategory.FoodAndDrink)} in a week; pizzeria Tl "
                                  + Revenue(session, pizzeria.Id) + ", pub Tl " + Revenue(session, pub.Id) + ", Party Alm Tl " + Revenue(session, alm.Id)
                                  + $"; {partygoers.Count} partygoers");
        }

        private static long Revenue(GameSession session, int venueId) =>
            session.Visitors.Income.ByVenueSeason.TryGetValue(new StructureRef(StructureKind.Venue, venueId), out var t) ? t : 0;

        private static BuiltApartment BuildApartmentNear(GameSession session, float2 near)
        {
            var design = ApartmentCatalogue.All.First();
            for (var r = 0f; r <= 200f; r += 20f)
            {
                for (var a = 0f; a < 360f; a += 30f)
                {
                    var at = near + r * new float2(math.sin(math.radians(a)), math.cos(math.radians(a)));
                    var built = new BuildApartmentCommand(design.Id, at, 15f).Execute(session);
                    if (built.Built)
                    {
                        return built.Apartment;
                    }
                }
            }

            Assert.Fail("no spot for an apartment near the T-bar");
            return null;
        }
    }
}
