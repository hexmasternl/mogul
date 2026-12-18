using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Terrain;
using Mogul.Tests.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The food and drink details panel (game-play-food-drink-catalogue-expansion task 8.1).</summary>
    public sealed class VenueDetailsPanelTests
    {
        private sealed class ValleyBelow : IMapRegions
        {
            public MapRegion Classify(float x, float z) => z < 400f ? MapRegion.Valley : MapRegion.Mountain;
        }

        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static GameSession Session(double hour)
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            session.Regions = new ValleyBelow();
            session.Calendar.Set(VisitorSystem.At(Day, hour));
            return session;
        }

        private static bool Shown(Label value) => value.parent.style.display != DisplayStyle.None;

        [Test]
        public void AVillagePubPanel_ShowsItsHoursStatusAndGuestsToday_Live()
        {
            var session = Session(15.0);
            var pub = session.AddVenue(VenueCatalogue.VillagePubId, new float2(600f, 200f));
            var panel = new FoodAndDrinkDetailsContent(() => session, pub.Id);
            panel.Refresh();
            Assert.AreEqual("16:30–21:00", panel.HoursLabel.text);
            Assert.AreEqual("Closed · opens 16:30", panel.StatusLabel.text);
            Assert.AreEqual("0", panel.GuestsTodayLabel.text);
            Assert.AreEqual("40", panel.SeatsLabel.text);
            Assert.IsFalse(Shown(panel.PartyHoursLabel), "no party row for a valley bar");
            Assert.IsFalse(panel.ShowsPartyClosed);

            session.Calendar.Set(VisitorSystem.At(Day, 17.0));
            session.Visitors.Income.Venue(new StructureRef(StructureKind.Venue, pub.Id), 7);
            session.Visitors.Income.Venue(new StructureRef(StructureKind.Venue, pub.Id), 7);
            panel.Refresh();
            Assert.AreEqual("Open", panel.StatusLabel.text);
            Assert.AreEqual("2", panel.GuestsTodayLabel.text, "updates live");
        }

        [Test]
        public void AnUnconnectedSnowLounge_At1700_ShowsThePartyClosedReason()
        {
            var session = Session(17.0);
            var lounge = session.AddVenue(VenueCatalogue.SnowLoungeId, new float2(600f, 800f));
            var panel = new FoodAndDrinkDetailsContent(() => session, lounge.Id);
            panel.Refresh();
            Assert.AreEqual("08:30–16:00", panel.HoursLabel.text);
            Assert.IsTrue(Shown(panel.PartyHoursLabel));
            Assert.AreEqual("16:00–19:00", panel.PartyHoursLabel.text);
            Assert.AreEqual("Party closed", panel.StatusLabel.text);
            Assert.IsTrue(panel.ShowsPartyClosed);
            Assert.AreEqual(FoodAndDrinkDetailsContent.PartyClosedText, panel.PartyClosedMark.Q<Label>("venue-party-closed").text);
        }

        [Test]
        public void GuestsToday_SurviveSaveAndLoad_AndResetTheNextDay()
        {
            var system = new VisitorSystem();
            var venue = new StructureRef(StructureKind.Venue, 3);
            system.Income.Venue(venue, 18);
            system.Income.Venue(venue, 18);
            var s = new Mogul.Simulation.Saving.SaveSnapshot();
            system.CaptureInto(s);
            var loaded = new VisitorSystem();
            loaded.RestoreFrom(Mogul.Simulation.Saving.SaveFormat.FromJson(Mogul.Simulation.Saving.SaveFormat.ToJson(s)));
            Assert.AreEqual(2, loaded.Income.GuestsByVenueToday[venue]);
            loaded.Income.StartDay(Day + 1);
            Assert.IsFalse(loaded.Income.GuestsByVenueToday.ContainsKey(venue));
        }
    }
}
