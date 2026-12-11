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
            system.SetOpenToPublic(true);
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

            var groups = restored.Registry.Groups.Where(g => g.StayStartDay > nov3 + 2 && g.Kind == VisitorKind.StayGuest).ToList();
            for (var d = nov3 + 3; d <= nov3 + 6; d++)
            {
                Assert.AreEqual(1, groups.Count(g => g.StayStartDay == d), $"guaranteed on day {d - nov3 + 1}");
            }

            Assert.AreEqual(0, groups.Count(g => g.StayStartDay > nov3 + 6), "the guarantee ends after 9 November");
            Assert.IsFalse(raised.Any(n => n.Severity == NotificationSeverity.Info), "no second announcement after loading");
        }

        /// <summary>The visitors of a rich game on <paramref name="day"/> at noon, as the JSON body of a save.</summary>
        private static (Newtonsoft.Json.Linq.JObject Body, Mogul.Simulation.Terrain.HeightField BaseField, Mogul.Simulation.Terrain.Generation.MapCover Cover) Body(long day)
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            VisitorSaveTests.AddVisitors(session);
            session.Calendar.Set(At(day, 12.0));
            return (Newtonsoft.Json.Linq.JObject.Parse(SaveFormat.ToJson(session.Capture())), baseField, cover);
        }

        /// <summary>Turns a current body into a format-11 one: an opening record (or none) and no open flag.</summary>
        private static Newtonsoft.Json.Linq.JObject AsFormat11(Newtonsoft.Json.Linq.JObject body, SeasonOpeningSnapshot opening)
        {
            var visitors = (Newtonsoft.Json.Linq.JObject)body["Visitors"];
            visitors.Remove("OpenToPublic");
            visitors.Remove("LastGeneratedDay");
            visitors["Opening"] = opening == null ? null : Newtonsoft.Json.Linq.JObject.FromObject(opening, Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings));
            return body;
        }

        private static GameSession Load(Newtonsoft.Json.Linq.JObject body, int fromVersion, Mogul.Simulation.Terrain.HeightField baseField,
            Mogul.Simulation.Terrain.Generation.MapCover cover) =>
            GameSession.Restore(Migrations.Run(body, fromVersion).ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);

        [Test]
        public void AFormat11Save_WithAnOpenRecord_LoadsOpen()
        {
            var nov10 = VisitorSim.DayOf(2026, 11, 10);
            var (body, baseField, cover) = Body(VisitorSim.DayOf(2026, 11, 12));
            AsFormat11(body, new SeasonOpeningSnapshot { SeasonYear = 2026, Open = true, OpeningDay = nov10, GuaranteeDaysLeft = 5, Announced = true });
            var restored = Load(body, 11, baseField, cover);
            Assert.IsTrue(restored.Visitors.OpenToPublic, "open");
            Assert.AreEqual(nov10, restored.Visitors.Opening.OpeningDay, "with 10 November as its opening day");
            Assert.AreEqual(VisitorSim.DayOf(2026, 11, 12), restored.Visitors.LastGeneratedDay, "saved past 06:00: no second run that day");
        }

        [Test]
        public void AFormat11Save_WithAClosedRecord_On20November_LoadsClosed_AndStaysClosed()
        {
            var nov20 = VisitorSim.DayOf(2026, 11, 20);
            var (body, baseField, cover) = Body(nov20);
            AsFormat11(body, new SeasonOpeningSnapshot { SeasonYear = 2026, Open = false });
            var restored = Load(body, 11, baseField, cover);
            Assert.IsFalse(restored.Visitors.OpenToPublic, "closed");
            Assert.AreEqual(-1, restored.Visitors.LastGeneratedDay);
            for (var i = 0; i < 600; i++)
            {
                restored.Step();
            }

            Assert.IsFalse(restored.Visitors.OpenToPublic, "stays closed until the player opens it");
            Assert.IsFalse(restored.Visitors.Opening.Open);
        }

        [TestCase(2026, 12, 10, true)]
        [TestCase(2026, 11, 10, false)]
        [TestCase(2027, 1, 10, true)]
        [TestCase(2027, 6, 10, false)]
        public void AFormat10Save_LoadsOpen_OnlyFromTheFirstSaturdayOfDecember(int year, int month, int day, bool open)
        {
            var (body, baseField, cover) = Body(VisitorSim.DayOf(year, month, day));
            AsFormat11(body, null);
            var restored = Load(body, 10, baseField, cover);
            Assert.AreEqual(open, restored.Visitors.OpenToPublic, $"{year}-{month}-{day}");
            Assert.AreEqual(open, restored.Visitors.Opening.Open);
            if (open)
            {
                Assert.AreEqual(VisitorSim.DayOf(2026, 12, 5), restored.Visitors.Opening.OpeningDay, "a late opening on the first Saturday of December");
                Assert.IsTrue(restored.Visitors.Opening.Announced, "no announcement for an older game");
            }
        }

        [Test]
        public void AnOpenResort_SurvivesTheWholeSessionRoundTrip()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            VisitorSaveTests.AddVisitors(session);
            session.SetOpenToPublic(true);
            session.Step(); // the player has opened the resort: it opens in November
            Assert.IsTrue(session.Visitors.Opening.Open);

            var json = SaveFormat.ToJson(session.Capture());
            var restored = GameSession.Restore(SaveFormat.FromJson(json), baseField, cover);
            Assert.AreEqual(session.Visitors.Opening.OpeningDay, restored.Visitors.Opening.OpeningDay);
            Assert.AreEqual(session.Visitors.Opening.GuaranteeDaysLeft, restored.Visitors.Opening.GuaranteeDaysLeft);
            Assert.AreEqual(session.Visitors.Opening.Announced, restored.Visitors.Opening.Announced);
            Assert.IsTrue(restored.Visitors.OpenToPublic, "the open state is saved");
            Assert.AreEqual(session.Visitors.LastGeneratedDay, restored.Visitors.LastGeneratedDay);
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "resaving gives the same body");
        }
    }
}
