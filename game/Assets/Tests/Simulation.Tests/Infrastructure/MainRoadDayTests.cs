using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// game-play-main-road-cars task 6.2: a busy season morning on the base map with one 40 × 25 m lot joined to the main
    /// road (the save world's T-bar and slope loop, so day visitors come). Cars come from both ends in several models and
    /// colours and keep their colour, the lot fills, later cars drive through, one "Parking full" warning is raised with
    /// Show me at the lot, and saving and loading mid-morning keeps every car where it was.
    /// </summary>
    public sealed class MainRoadDayTests
    {
        [Test]
        public void ABusyMorning_FillsTheLot_ThenCarsDriveThrough_WithOneParkingFullWarning_AndASaveKeepsTheCars()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            var lot = VisitorSaveTests.BuildALot(session);
            Assert.IsNotNull(lot);
            Assert.AreEqual(ParkingLotDesign.FootprintM, lot.SizeM, "a 40 × 25 m lot");
            Assert.IsTrue(session.IsLotConnected(lot), "joined to the main road");
            session.Visitors.Tuning.Catchment = 1500f; // a busy day: more visitors than the lot takes
            var day = VisitorSim.DayOf(2027, 1, 16); // a Saturday in the high season
            session.Calendar.Set(VisitorSystem.At(day, 5.0));
            var raised = new List<Notification>();
            session.Visitors.Raised += raised.Add;

            var ends = new HashSet<int>();
            var models = new HashSet<CarModel>();
            var colours = new Dictionary<int, int>();
            var throughSeen = 0;
            var maxParked = 0;
            var peakCars = 0; // cars on the map at once (game-play-car-road-speed 3.1)
            while (session.Calendar.GameSeconds < VisitorSystem.At(day, 10.5))
            {
                session.Advance(10.0);
                foreach (var car in session.Cars.Cars)
                {
                    ends.Add(car.EntryEnd);
                    models.Add(car.Model);
                    if (colours.TryGetValue(car.GroupId, out var colour))
                    {
                        Assert.AreEqual(colour, car.Colour, "a car keeps its colour");
                    }

                    colours[car.GroupId] = car.Colour;
                    if (car.State == CarState.DrivingThrough)
                    {
                        throughSeen++;
                    }
                }

                maxParked = math.max(maxParked, session.Cars.Cars.Count(c => c.LotId == lot.Id && c.State != CarState.DrivingThrough));
                peakCars = math.max(peakCars, session.Cars.Cars.Count);
            }

            TestContext.WriteLine($"ends {string.Join(",", ends)}, models {string.Join(",", models)}, colours {colours.Values.Distinct().Count()}, " +
                                  $"most at the lot {maxParked} of {lot.Spaces}, turned away {session.Visitors.TurnedAwayToday}, through samples {throughSeen}, peak cars on the map {peakCars}");
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, ends, "cars come from both ends");
            Assert.GreaterOrEqual(models.Count, 2, "several models");
            Assert.GreaterOrEqual(colours.Values.Distinct().Count(), 4, "several colours");
            var full = session.Visitors.Registry.Groups.Where(g => g.HomeId == lot.Id && g.StayStartDay == day).Sum(g => g.Members.Count)
                       >= lot.Capacity - 7 || maxParked >= lot.Spaces;
            Assert.IsTrue(full, "the lot fills (its bays or its visitor capacity)");
            Assert.Greater(throughSeen, 0, "later cars drive through");
            Assert.Greater(session.Visitors.TurnedAwayToday, 0, "their visitors are turned away");
            var warnings = raised.Where(n => n.Title == ParkingWarnings.FullTitle).ToList();
            Assert.AreEqual(1, warnings.Count, "one Parking full warning");
            Assert.AreEqual(lot.Centre, warnings[0].WorldFocus.Value, "Show me goes to the full lot");
            Assert.IsFalse(raised.Any(n => n.Title == ParkingWarnings.NoLotTitle));

            // Saving and loading mid-morning keeps every car in place.
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            Assert.AreEqual(session.Cars.Cars.Count, restored.Cars.Cars.Count);
            foreach (var before in session.Cars.Cars)
            {
                var after = restored.Cars.Cars.Single(c => c.GroupId == before.GroupId && c.State == before.State);
                Assert.AreEqual(before.Model, after.Model);
                Assert.AreEqual(before.Colour, after.Colour);
                Assert.Less(math.distance(before.Position, after.Position), 0.05f, "car of group " + before.GroupId + " in place");
            }

            Assert.AreEqual(session.Visitors.TurnedAwayToday, restored.Visitors.TurnedAwayToday);
        }
    }
}
