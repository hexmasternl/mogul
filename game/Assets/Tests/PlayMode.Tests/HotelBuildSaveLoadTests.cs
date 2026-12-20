using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The end-to-end check of game-play-hotel-build-tool task 5.1, automated in place of the manual run: in a real game
    /// with Hotels invented, a widened Angled hotel built in the valley charges exactly its quote, and after saving (leave
    /// to the main menu) and loading (Continue) the hotel is unchanged and drawn as built.
    /// </summary>
    public sealed class HotelBuildSaveLoadTests : SaveFixture
    {
        private static HotelPresenter Presenter => Object.FindAnyObjectByType<HotelPresenter>();

        [UnityTest]
        public IEnumerator WidenedAngledHotel_ChargesItsQuote_AndIsUnchangedAfterSaveAndLoad()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();

            Game.Research.Invent(HotelPresenterTests.HotelsResearch);
            Game.BalanceTaler = 500_000_000L;
            var layout = new HotelLayout(HotelCatalogue.Get(HotelSize.Medium, HotelVariant.Regular), HotelShape.Angled, 2, 3);
            const float yaw = 15f;
            var spot = HotelPresenterTests.FindHotelSpot(layout, yaw);
            if (spot == null)
            {
                Assert.Inconclusive("no valley spot for the hotel near the camera");
            }

            var check = Game.CheckHotel(layout, spot.Value, yaw);
            Assert.IsTrue(check.IsValid, "a valley spot: " + check.Issue);
            var quote = Game.QuoteHotel(layout, check);
            Assert.Greater(quote.TotalTaler, 0L);
            var before = Game.BalanceTaler;

            var built = new BuildHotelCommand(layout, spot.Value, yaw, quote).Execute(Game);
            Assert.IsTrue(built.Built, built.Placement.Issue + " / " + built.Affordability);
            Assert.AreEqual(quote.TotalTaler, before - Game.BalanceTaler, "the charge is the shown price");
            Assert.AreEqual(quote.TotalTaler, built.Quote.TotalTaler);
            var hotel = built.Hotel;
            Assert.AreEqual(HotelCapacity.Rooms(layout), hotel.Rooms);
            var balance = Game.BalanceTaler;
            var footprints = Game.Hotels.Footprints.Count;
            yield return null;
            Assert.IsNotNull(Presenter.ViewOf(hotel.Id), "drawn after building");

            // Save (leaving to the main menu saves) and load (Continue).
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            var loaded = Game.Hotels.All.Single();
            Assert.AreEqual(hotel.Id, loaded.Id);
            Assert.AreEqual(hotel.Design.Id, loaded.Design.Id);
            Assert.AreEqual(layout, loaded.Layout, "design, shape and sections per wing");
            Assert.AreEqual(hotel.Rooms, loaded.Rooms);
            Assert.AreEqual(hotel.MaxGuests, loaded.MaxGuests);
            Assert.AreEqual(spot.Value, loaded.Position.Value);
            Assert.AreEqual(yaw, loaded.YawDegrees);
            Assert.AreEqual(hotel.FloorAltitude, loaded.FloorAltitude);
            Assert.AreEqual(footprints, Game.Hotels.Footprints.Count, "its footprint still occupies the ground");
            Assert.AreEqual(balance, Game.BalanceTaler, "the balance is as saved");
            Assert.IsFalse(Game.CheckHotel(layout, spot.Value, yaw).IsValid, "the spot is taken by the loaded hotel");
            yield return null;
            var view = Presenter.ViewOf(loaded.Id);
            Assert.IsNotNull(view, "the hotel is drawn after loading");
            Assert.AreEqual(layout, view.Layout);
            Assert.AreEqual(yaw, view.transform.eulerAngles.y, 0.01f);
        }
    }
}
