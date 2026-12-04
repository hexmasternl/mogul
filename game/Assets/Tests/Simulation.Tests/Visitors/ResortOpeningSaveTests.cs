using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Saving;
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
    /// <summary>Saving the season opening in format 11 (game-play-resort-opening 3.1).</summary>
    public sealed class ResortOpeningSaveTests
    {
        private static readonly float2 HotelAt = new float2(1000f, 200f);

        private static long At(long day, double hour) => VisitorSystem.At(day, hour);

        private static (VisitorSystem, FixedVisitorWorld) QuietWorld()
        {
            var world = new FixedVisitorWorld
            {
                Network = VisitorTestWorld.Loop(PisteColour.Blue, VisitorTestWorld.Hotel(1, HotelAt.x, HotelAt.y)),
            };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, HotelAt, 400, 75.0, "Hotel 1"));
            var system = new VisitorSystem();
            system.Tuning.ArrivalShare = 0f; // only the guarantee brings groups
            system.Prices.SetPrice(new StructureRef(StructureKind.Hotel, 1), 50);
            return (system, world);
        }

        private static void Morning(VisitorSystem system, IVisitorWorld world, long day) => system.Step(world, At(day, 5.5), At(day, 6.5));

        [Test]
        public void OpenedOn3November_SavedOn5November_LoadsOpen_WithTheGuaranteeUntil9November()
        {
            var (system, world) = QuietWorld();
            var nov3 = VisitorSim.DayOf(2026, 11, 3);
            system.Step(world, At(nov3, 11.0), At(nov3, 11.0) + 10);
            Morning(system, world, nov3 + 1);
            Morning(system, world, nov3 + 2);

            var snapshot = new SaveSnapshot();
            system.CaptureInto(snapshot);
            var back = SaveFormat.FromJson(SaveFormat.ToJson(snapshot));
            var restored = new VisitorSystem();
            restored.Tuning.ArrivalShare = 0f;
            restored.RestoreFrom(back);

            Assert.IsTrue(restored.Opening.Open);
            Assert.AreEqual(nov3, restored.Opening.OpeningDay);
            Assert.AreEqual(4, restored.Opening.GuaranteeDaysLeft, "6, 7, 8 and 9 November to go");
            Assert.IsTrue(restored.Opening.Announced);

            var raised = new List<Notification>();
            restored.Raised += raised.Add;
            for (var d = nov3 + 3; d <= nov3 + 8; d++)
            {
                Morning(restored, world, d);
            }

            var groups = restored.Registry.Groups.Where(g => g.StayStartDay > nov3 + 2).ToList();
            for (var d = nov3 + 3; d <= nov3 + 6; d++)
            {
                Assert.AreEqual(1, groups.Count(g => g.StayStartDay == d), $"guaranteed on day {d - nov3 + 1}");
            }

            Assert.AreEqual(0, groups.Count(g => g.StayStartDay > nov3 + 6), "the guarantee ends after 9 November");
            Assert.IsFalse(raised.Any(n => n.Severity == NotificationSeverity.Info), "no second announcement after loading");
        }

        [Test]
        public void AnOlderSave_On10November_WithALoopAndAHotel_LoadsOpenFrom10November()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            VisitorSaveTests.AddVisitors(session);
            var nov10 = VisitorSim.DayOf(2026, 11, 10);
            session.Calendar.Set(At(nov10, 12.0));

            var body = Newtonsoft.Json.Linq.JObject.Parse(SaveFormat.ToJson(session.Capture()));
            var migrated = Migrations.Run(body, 10);
            var opening = migrated["Visitors"]?["Opening"];
            Assert.IsTrue(opening == null || opening.Type == Newtonsoft.Json.Linq.JTokenType.Null, "a format 10 save has no opening");
            var restored = GameSession.Restore(migrated.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);
            var raised = new List<Notification>();
            restored.Visitors.Raised += raised.Add;

            for (var i = 0; i < 600; i++)
            {
                restored.Step();
            }

            Assert.IsTrue(restored.Visitors.Opening.Open, "open on load");
            Assert.AreEqual(nov10, restored.Visitors.Opening.OpeningDay, "from the load day");
            Assert.AreEqual(7, restored.Visitors.Opening.GuaranteeDaysLeft, "the guarantee counts from the opening day");
            Assert.IsFalse(raised.Any(n => n.Severity == NotificationSeverity.Info), "no announcement for an older game");
        }

        [Test]
        public void AnOlderSave_InJanuary_LoadsOpenFromTheFirstSaturdayOfDecember()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var jan10 = VisitorSim.DayOf(2027, 1, 10);
            session.Calendar.Set(At(jan10, 12.0));
            var body = Newtonsoft.Json.Linq.JObject.Parse(SaveFormat.ToJson(session.Capture()));
            var migrated = Migrations.Run(body, 10);
            var restored = GameSession.Restore(migrated.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);
            restored.Step();
            Assert.IsTrue(restored.Visitors.Opening.Open);
            Assert.AreEqual(VisitorSim.DayOf(2026, 12, 5), restored.Visitors.Opening.OpeningDay);
            Assert.AreEqual(0, restored.Visitors.Opening.GuaranteeDaysLeft);
        }

        [Test]
        public void AnOpenResort_SurvivesTheWholeSessionRoundTrip()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            VisitorSaveTests.AddVisitors(session);
            session.Step(); // ready in November: the resort opens
            Assert.IsTrue(session.Visitors.Opening.Open);

            var json = SaveFormat.ToJson(session.Capture());
            var restored = GameSession.Restore(SaveFormat.FromJson(json), baseField, cover);
            Assert.AreEqual(session.Visitors.Opening.OpeningDay, restored.Visitors.Opening.OpeningDay);
            Assert.AreEqual(session.Visitors.Opening.GuaranteeDaysLeft, restored.Visitors.Opening.GuaranteeDaysLeft);
            Assert.AreEqual(session.Visitors.Opening.Announced, restored.Visitors.Opening.Announced);
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "resaving gives the same body");
        }
    }
}
