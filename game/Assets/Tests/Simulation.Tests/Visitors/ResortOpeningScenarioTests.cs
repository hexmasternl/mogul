using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The November scenario on the real session (game-play-open-to-public 5.1): a new game on 1 November 2026, a T-bar,
    /// a slope loop that connects it and an apartment, run to 11:00 with the resort closed (nobody comes), then opened by
    /// the player and run to the next evening. The resort opens that day with one notification, guests arrive the same day, go out skiing the next morning, and accommodation and pass
    /// income come in. Like the visitor day scenario (game-play-visitor-spawning 8.1) it steps the session itself, so it
    /// needs no scene.
    /// </summary>
    public sealed class ResortOpeningScenarioTests
    {
        [Test]
        public void ANewGame_StaysClosedUntilThePlayerOpensIt_ThenGuestsArriveTheSameDay()
        {
            var session = GameSession.FromMap(SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            var start = session.Calendar.GameSeconds;
            var nov1 = VisitorSystem.DayOf(start);
            Assert.AreEqual(VisitorSim.DayOf(2026, 11, 1), nov1, "a new game starts on 1 November 2026");
            Assert.Less(VisitorSystem.HourOf(start), 12.0, "before noon");

            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(1800f, 300f), new float2(1800f, 600f)).Execute(session);
            Assert.IsTrue(tow.Built, "the T-bar is built: " + string.Join(", ", tow.Plan.Issues));
            SlopeSaveTests.AddTwoSlopes(session);
            var apartment = BuildApartmentNear(session, new float2(1700f, 240f));
            var apartmentRef = new StructureRef(StructureKind.Apartment, apartment.Id);
            session.SetNightlyPrice(apartmentRef, (int)(session.NightlyValueOf(apartmentRef) * 0.6)); // every group accepts
            Assert.IsTrue(session.VisitorWorld.Network.HasSkiLoop, "the T-bar and its slope make a loop");

            var raised = new List<Notification>();
            session.Visitors.Raised += raised.Add;
            var balance = session.BalanceTaler;

            var outNextMorning = new HashSet<int>();
            var skiedNextMorning = new HashSet<int>();
            var elevenAm = VisitorSystem.At(nov1, 11.0);
            while (session.Calendar.GameSeconds < elevenAm)
            {
                session.Step();
            }

            Assert.IsFalse(session.OpenToPublic, "a new game starts closed");
            Assert.AreEqual(0, session.Visitors.Registry.GroupCount, "no guests before opening");
            Assert.IsFalse(session.Visitors.Opening.Open, "a ready resort does not open by itself");
            session.SetOpenToPublic(true);

            var reopened = false;
            var groupsBeforeReopen = -1;
            var nextEvening = VisitorSystem.At(nov1 + 1, 18.0);
            while (session.Calendar.GameSeconds < nextEvening)
            {
                session.Step();
                var t = session.Calendar.GameSeconds;
                if (!reopened && VisitorSystem.DayOf(t) == nov1 && VisitorSystem.HourOf(t) >= 14.0)
                {
                    groupsBeforeReopen = session.Visitors.Registry.GroupCount;
                    session.SetOpenToPublic(false);
                    session.Step();
                    session.SetOpenToPublic(true);
                    session.Step();
                    reopened = true;
                    Assert.AreEqual(groupsBeforeReopen, session.Visitors.Registry.GroupCount, "closing and reopening the same afternoon adds no arrivals");
                }

                if (VisitorSystem.DayOf(t) == nov1 + 1 && VisitorSystem.HourOf(t) < 13.0)
                {
                    foreach (var v in session.Visitors.Registry.All)
                    {
                        if (v.IsOutside)
                        {
                            outNextMorning.Add(v.Id);
                        }

                        if (v.State == VisitorState.Riding || v.State == VisitorState.Skiing)
                        {
                            skiedNextMorning.Add(v.Id);
                        }
                    }
                }
            }

            var opening = session.Visitors.Opening;
            Assert.IsTrue(opening.Open, "the resort is open");
            Assert.AreEqual(nov1, opening.OpeningDay, "it opened on 1 November, when the player opened it");

            var info = raised.Where(n => n.Severity == NotificationSeverity.Info).ToList();
            Assert.AreEqual(1, info.Count, "one opening notification");
            Assert.AreEqual(apartment.Centre, info[0].WorldFocus, "Show me centres the apartment");

            var firstDay = session.Visitors.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest && g.StayStartDay == nov1).ToList();
            Assert.Greater(firstDay.Count, 0, "guests arrived on the opening day");
            Assert.IsTrue(firstDay.All(g => g.HasArrived), "they are in");
            Assert.Greater(outNextMorning.Count, 0, "guests go out the next morning");
            Assert.Greater(skiedNextMorning.Count, 0, "and ride or ski");

            var income = session.Visitors.Income;
            var expected = session.Visitors.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest && g.HasArrived)
                .Sum(g => (long)g.NightlyPriceTaler * g.Members.Count * g.StayDays);
            Assert.Greater(income.AccommodationSeason, 0, "accommodation income");
            Assert.AreEqual(expected, income.AccommodationSeason, "price × guests × nights");
            Assert.Greater(income.LiftPassSeason, 0, "pass income");
            Assert.Greater(session.BalanceTaler + (long)System.Math.Ceiling(session.RunningCostPerHourTaler() * 34.0) + 1, balance,
                "the balance took the visitor income (less the running costs)");
        }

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
