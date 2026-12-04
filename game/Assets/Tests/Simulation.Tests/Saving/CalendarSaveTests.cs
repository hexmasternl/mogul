using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>The calendar in saves (game-hud-time-of-day task 5.1, game-clock spec "Clock is saved and restored").</summary>
    public sealed class CalendarSaveTests
    {
        [Test]
        public void ASessionAt9December1437_PlusAPartialStep_RoundTripsByteIdentically()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var local = (long)(new DateTime(2026, 12, 9, 14, 37, 0) - GameClockSettings.Epoch).TotalSeconds;
            session.Calendar.Set(local);
            session.Advance(0.04); // a partial step: nothing due yet
            Assert.AreEqual(new DateTime(2026, 12, 9, 14, 37, 0), session.Calendar.LocalDateTime);
            Assert.AreEqual(DayOfWeek.Wednesday, session.Calendar.Weekday);

            var first = session.Capture();
            SaveTestWorld.AddPresentation(first);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), first, SaveFormat.Deflate);

            var (header, decoded) = SaveFormat.Decode(file);
            var restored = GameSession.Restore(decoded, baseField, cover);
            var second = restored.Capture();
            SaveTestWorld.CopyPresentation(first, second);
            CollectionAssert.AreEqual(file, SaveFormat.Encode(header, second, SaveFormat.Deflate));

            Assert.AreEqual(new DateTime(2026, 12, 9, 14, 37, 0), restored.Calendar.LocalDateTime);
            Assert.AreEqual(session.Clock.Alpha, restored.Clock.Alpha, 1e-6, "the partial step is kept");

            session.Advance(0.06);
            restored.Advance(0.06);
            Assert.AreEqual(session.Calendar.GameSeconds, restored.Calendar.GameSeconds, "both carry on alike");
        }

        [Test]
        public void AVersion3Body_MigratesTo1November0800()
        {
            var body = JObject.Parse(SaveFormat.ToJson(new SaveSnapshot()));
            body.Remove("Calendar");

            var migrated = Migrations.Run(body, 3);
            var calendar = new GameCalendar(migrated["Calendar"]["GameSeconds"].Value<long>());

            Assert.AreEqual(new DateTime(2026, 11, 1, 8, 0, 0), calendar.LocalDateTime);
        }

        [Test]
        public void AVersion1Body_MigratesTo1November0800()
        {
            var body = JObject.Parse(SaveFormat.ToJson(new SaveSnapshot()));
            body.Remove("Calendar");
            body.Remove("ServiceBuildings");

            var migrated = Migrations.Run(body, 1);

            Assert.AreEqual(GameClockSettings.NewGameSeconds, migrated["Calendar"]["GameSeconds"].Value<long>());
        }
    }
}
