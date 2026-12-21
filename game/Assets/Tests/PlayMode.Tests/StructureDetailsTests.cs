using System.Collections;
using System.Linq;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// structure-details, accommodation-options and lift-speed-control specs in the game (game-play-structure-details
    /// tasks 5.1–5.6). Hotels and venues have no build tool or view yet, so they are added through the session and given
    /// pick colliders here the way their presenters will.
    /// </summary>
    public sealed class StructureDetailsTests : HudFixture
    {
        private InputTestFixture _input;

        private static GameSession Session => SimulationRunner.Current.Session;

        private static DetailsPanel Details => GameUi.Details;

        private static WorldSelection Picker => Object.FindAnyObjectByType<WorldSelection>();

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        private static void Select(SelectionKind kind, int id)
        {
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(kind, id)));
            Assert.IsTrue(Details.IsOpen, "the panel opens");
        }

        /// <summary>A 20 m pick box for <paramref name="kind"/> <paramref name="id"/> at <paramref name="offset"/> from the camera focus.</summary>
        private static WorldSelectable PicksNearFocus(SelectionKind kind, int id, float2 offset)
        {
            var at = CameraRig.Current.View.Focus + offset;
            var holder = new GameObject("Test picks " + kind + " " + id);
            var group = SelectionColliders.Group(holder.transform, "Picks", kind, id);
            SelectionColliders.Box(group, "Footprint", SelectionColliders.World(Session.Profile, at, Session.Field.AltitudeAt(at.x, at.y) + 6f), 0f, new Vector3(20f, 12f, 20f));
            return group;
        }

        private static Vector2 ScreenOf(Component group)
        {
            var collider = group.GetComponentInChildren<Collider>();
            var screen = Camera.main.WorldToScreenPoint(collider.bounds.center);
            if (screen.z <= 0f || screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
            {
                Assert.Inconclusive(group.name + " is not on screen: " + screen);
            }

            return screen;
        }

        private static StructureRef Hotel(HotelSize size, HotelVariant variant, int rooms = 18) =>
            new StructureRef(StructureKind.Hotel, Session.AddHotel(HotelCatalogue.IdOf(size, variant), rooms).Id);

        /// <summary>A T-bar of about 400 m somewhere on the base map (play-area check lifted for the search).</summary>
        private static TowLift TBar()
        {
            var field = Session.Field;
            Session.InPlayArea = _ => true;
            for (var z = 200f; z < field.DepthMetres - 400f; z += 140f)
            {
                for (var x = 200f; x < field.WidthMetres - 200f; x += 140f)
                {
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    var p = new float2(x, z);
                    var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, p, p + math.normalize(uphill) * 400f).Execute(Session);
                    if (result.Built)
                    {
                        return result.Lift;
                    }
                }
            }

            Assert.Fail("no spot for a T-bar on the base map");
            return null;
        }

        private static DetachableLift QuadNearFocus()
        {
            var focus = CameraRig.Current.View.Focus;
            return Session.Lifts.AddDetachableLift(DetachableCablePath.Build(new DetachableLiftLine(DetachableLiftCatalogue.QuadId,
                focus - new float2(0f, 300f), focus + new float2(0f, 300f), new[] { new ChairTower(200f, 12), new ChairTower(400f, 12) }), Session.Field));
        }

        // --- 5.1 selection ------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TapOnAHotel_OpensItsPanel_AndATapOnABar_ReplacesIt()
        {
            yield return NewGame();
            var hotel = Hotel(HotelSize.Small, HotelVariant.Regular);
            var bar = Session.AddVenue("venue.bar.village-pub");
            var hotelPicks = PicksNearFocus(SelectionKind.Hotel, hotel.Id, new float2(-25f, 0f));
            var barPicks = PicksNearFocus(SelectionKind.Venue, bar.Id, new float2(25f, 0f));
            yield return null;

            var at = ScreenOf(hotelPicks);
            Picker.PointerDown(at);
            Assert.IsTrue(Picker.PointerUp(at));
            yield return null;
            Assert.IsInstanceOf<AccommodationDetailsContent>(Details.Content);
            Assert.AreEqual(hotel, ((AccommodationDetailsContent)Details.Content).Building);
            Assert.AreEqual("Small Regular hotel " + hotel.Id, Details.Title.text);

            at = ScreenOf(barPicks);
            Picker.PointerDown(at);
            Assert.IsTrue(Picker.PointerUp(at));
            yield return null;
            Assert.IsInstanceOf<FoodAndDrinkDetailsContent>(Details.Content, "the bar replaces the hotel");
            Assert.AreEqual("Village Pub", Details.Title.text);
            Object.Destroy(hotelPicks.transform.parent.gameObject);
            Object.Destroy(barPicks.transform.parent.gameObject);
        }

        [UnityTest]
        public IEnumerator BuiltApartment_HasPicks_AndADragAcrossItOpensNothing()
        {
            yield return NewGame();
            var design = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            var focus = CameraRig.Current.View.Focus;
            float2? found = null;
            for (var r = 0f; r < 500f && found == null; r += 23f)
            {
                for (var a = 0; a < 16 && found == null; a++)
                {
                    var p = focus + r * new float2(math.cos(a * math.PI / 8f), math.sin(a * math.PI / 8f));
                    if (Session.CheckApartment(design, p, 0f).IsValid)
                    {
                        found = p;
                    }
                }
            }

            if (found == null)
            {
                Assert.Inconclusive("no apartment spot near the camera focus");
            }

            var spot = found.Value;
            var result = new BuildApartmentCommand(design.Id, spot, 0f).Execute(Session);
            Assert.IsTrue(result.Built);
            var view = CameraRig.Current.View;
            CameraRig.Current.SetView(new CameraView(spot, view.Heading, view.Pitch, view.Distance));
            yield return Frames(3);
            var picks = Object.FindObjectsByType<WorldSelectable>(FindObjectsSortMode.None)
                .FirstOrDefault(s => s.Kind == SelectionKind.Apartment && s.Id == result.Apartment.Id);
            Assert.IsNotNull(picks, "the apartment view has pick colliders");
            var at = ScreenOf(picks);

            Picker.PointerDown(at - new Vector2(60f, 0f));
            Picker.PointerMove(at);
            Assert.IsFalse(Picker.PointerUp(at), "a camera drag never selects");
            Assert.IsFalse(Details.IsOpen);

            Picker.PointerDown(at);
            Assert.IsTrue(Picker.PointerUp(at), "a tap selects it");
            yield return null;
            Assert.IsInstanceOf<AccommodationDetailsContent>(Details.Content);
        }

        // --- 5.2 common facts and lift facts ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator NeverServicedTBar_ShowsItsFacts_AndTheRunningCostUpdatesWhileOpen()
        {
            yield return NewGame();
            // Inside the lift opening hours (game-play-lift-opening-hours): a new game starts at 08:00, before 08:30.
            Session.Calendar.Set(Mogul.Simulation.Visitors.VisitorSystem.At(
                Mogul.Simulation.Visitors.VisitorSystem.DayOf(Session.Calendar.GameSeconds), 10.0));
            var tbar = TBar();
            Select(SelectionKind.Lift, tbar.Id);
            var content = (LiftDetailsContent)Details.Content;
            yield return null;
            Assert.AreEqual("Never", content.LastMaintenanceLabel.text);
            Assert.AreEqual(Mathf.Round(tbar.Plan.Length) + " m", content.LengthLabel.text);
            StringAssert.EndsWith(" riders / h", content.CapacityLabel.text);
            StringAssert.Contains("%", content.ConditionLabel.text);
            Assert.AreEqual("Running", content.StatusLabel.text);
            Assert.AreEqual("T-bar", content.Facts.TypeLabel.text);
            Assert.AreEqual(StructureFactsBlock.BuildDateText(Session.Calendar.GameSeconds), content.Facts.BuiltLabel.text, "built today");
            Assert.AreEqual("Tl 0", content.Facts.RevenueTodayLabel.text);
            Assert.IsNull(content.SlowerButton, "a T-bar has no speed buttons");
            Assert.IsTrue(Session.Prices.TryGetLift(TowLiftCatalogue.TBarId, out var price));
            Assert.AreEqual(StructureFactsBlock.PerHour(price.RunningPerHourTaler), content.Facts.RunningCostLabel.text);

            Session.Maintenance.ConditionOf(tbar.Id).Lift.Stop();
            yield return null;
            Assert.AreSame(content, Details.Content, "not reopened");
            Assert.AreEqual("Tl 0 / h", content.Facts.RunningCostLabel.text, "a stopped lift costs nothing");
        }

        // --- 5.3 accommodation ---------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator SmallRegularHotel_ShowsCapacityOccupationStarsAndFourOptions()
        {
            yield return NewGame();
            var hotel = Hotel(HotelSize.Small, HotelVariant.Regular, 18);
            Select(SelectionKind.Hotel, hotel.Id);
            var content = (AccommodationDetailsContent)Details.Content;
            yield return null;
            Assert.AreEqual("36 guests", content.CapacityLabel.text);
            Assert.AreEqual("0 · No guests yet", content.OccupationLabel.text);
            Assert.AreEqual("1 star", content.StarsLabel.text);
            Assert.AreEqual("2 more options for 2 stars", content.NextStarLabel.text);
            Assert.AreEqual("Tl 35 per guest", content.NightlyValueLabel.text);
            Assert.AreEqual(4, content.OptionCount);
            Assert.AreEqual("Off", content.SwitchOf(AccommodationOption.Sauna).text);
            Assert.IsNull(content.SwitchOf(AccommodationOption.Spa), "no luxury options on a Regular hotel");
            Assert.AreEqual("Tl 60,000 · Tl 5 / h", content.Root.Q<Label>("option-cost-Sauna").text);
        }

        // --- game-play-visitor-spawning 4.4: the nightly price --------------------------------------------------

        [UnityTest]
        public IEnumerator NightlyPrice_ThreeTapsOnPlus_Take75To78()
        {
            yield return NewGame();
            var hotel = Hotel(HotelSize.Small, HotelVariant.Regular, 18);
            Select(SelectionKind.Hotel, hotel.Id);
            var content = (AccommodationDetailsContent)Details.Content;
            yield return null;
            var building = new StructureRef(StructureKind.Hotel, hotel.Id);
            Assert.AreEqual(35, content.Price, "a new hotel is priced at its nightly value");
            content.SetPrice(75);
            for (var i = 0; i < 3; i++)
            {
                Click(content.PricePlus);
                yield return null;
            }

            Assert.AreEqual(78, content.Price);
            Assert.AreEqual(78, Session.NightlyPriceOf(building), "the price is set at once");
            Assert.AreEqual("78", content.PriceField.value);
            Click(content.PriceMinus);
            Assert.AreEqual(77, Session.NightlyPriceOf(building));
            foreach (var button in new[] { content.PriceMinus, content.PricePlus })
            {
                Assert.GreaterOrEqual(button.worldBound.width, 44f, button.name);
                Assert.GreaterOrEqual(button.worldBound.height, 44f, button.name);
            }
        }

        [UnityTest]
        public IEnumerator NightlyPrice_TypedDigits_SetThePrice_AndSuspendGameShortcuts()
        {
            yield return NewGame();
            var hotel = Hotel(HotelSize.Small, HotelVariant.Regular, 18);
            Select(SelectionKind.Hotel, hotel.Id);
            var content = (AccommodationDetailsContent)Details.Content;
            yield return null;
            content.PriceField.Focus();
            yield return null;
            yield return null;
            Assert.IsTrue(App.Ui.IsTextInputFocused, "typing into the price field suspends the camera keys");
            content.PriceField.value = "1a20";
            Assert.AreEqual(120, Session.NightlyPriceOf(new StructureRef(StructureKind.Hotel, hotel.Id)), "digits only");
            Assert.AreEqual("120", content.PriceField.value);
            content.PriceField.Blur();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sauna_ConfirmedTurnsOn_AndCancelledChangesNothing()
        {
            yield return NewGame();
            var hotel = Hotel(HotelSize.Small, HotelVariant.Regular);
            Select(SelectionKind.Hotel, hotel.Id);
            var content = (AccommodationDetailsContent)Details.Content;
            yield return null;
            var balance = Session.BalanceTaler;
            var cost = content.Facts.RunningCostLabel.text;

            Click(content.SwitchOf(AccommodationOption.Sauna));
            Assert.IsTrue(Details.Confirm.IsOpen);
            StringAssert.Contains("Price Tl 60,000", Details.Confirm.Message.text);
            Click(Details.Confirm.CancelButton);
            yield return null;
            Assert.AreEqual(balance, Session.BalanceTaler, "Cancel changes nothing");
            Assert.AreEqual("Off", content.SwitchOf(AccommodationOption.Sauna).text);

            Click(content.SwitchOf(AccommodationOption.Sauna));
            Click(Details.Confirm.ConfirmButton);
            yield return null;
            Assert.AreEqual(balance - 60_000, Session.BalanceTaler);
            Assert.AreEqual("On", content.SwitchOf(AccommodationOption.Sauna).text);
            Assert.AreNotEqual(cost, content.Facts.RunningCostLabel.text, "the running cost rose");
            Assert.AreEqual("1 more option for 2 stars", content.NextStarLabel.text);

            Click(content.SwitchOf(AccommodationOption.Sauna));
            StringAssert.Contains("Refund Tl 30,000", Details.Confirm.Message.text);
            Click(Details.Confirm.ConfirmButton);
            yield return null;
            Assert.AreEqual(balance - 30_000, Session.BalanceTaler);
            Assert.AreEqual("Off", content.SwitchOf(AccommodationOption.Sauna).text);
        }

        [UnityTest]
        public IEnumerator UnaffordablePool_DisablesConfirm_WithTheReason()
        {
            yield return NewGame();
            var hotel = Hotel(HotelSize.Small, HotelVariant.Regular);
            Session.BalanceTaler = 50_000;
            Select(SelectionKind.Hotel, hotel.Id);
            var content = (AccommodationDetailsContent)Details.Content;
            yield return null;

            Click(content.SwitchOf(AccommodationOption.SwimmingPool));
            Assert.IsTrue(Details.Confirm.IsOpen);
            Assert.IsFalse(Details.Confirm.ConfirmButton.enabledSelf, "Confirm is disabled");
            StringAssert.Contains("Not enough money", Details.Confirm.Message.text);
            Details.Confirm.Confirm();
            yield return null;
            Assert.AreEqual(50_000, Session.BalanceTaler);
            Assert.AreEqual("Off", content.SwitchOf(AccommodationOption.SwimmingPool).text);
            Click(Details.Confirm.CancelButton);
            Assert.IsTrue(Details.Confirm.ConfirmButton.enabledSelf, "the next question starts enabled");
        }

        // --- 5.4 lift speed ------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator QuadStepper_SlowsToFourAndAHalf_AndPlusRaisesTheCapacity()
        {
            yield return NewGame();
            var quad = QuadNearFocus();
            quad.SetTargetSpeed(5.0f);
            Select(SelectionKind.Lift, quad.Id);
            var content = (LiftDetailsContent)Details.Content;
            yield return null;
            Assert.AreEqual("5.0 m/s", content.SpeedLabel.text);
            Assert.IsFalse(content.FasterButton.enabledSelf, "+ is disabled at the maximum");

            Click(content.SlowerButton);
            yield return null;
            Assert.AreEqual("4.5 m/s", content.SpeedLabel.text);
            Assert.AreEqual(4.5f, quad.State.TargetSpeed);
            var slower = float.Parse(content.CapacityLabel.text.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);

            Click(content.FasterButton);
            yield return null;
            var faster = float.Parse(content.CapacityLabel.text.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Greater(faster, slower);
        }

        [UnityTest]
        public IEnumerator TBar_ShowsItsSpeedWithoutButtons()
        {
            yield return NewGame();
            var tbar = TBar();
            Select(SelectionKind.Lift, tbar.Id);
            var content = (LiftDetailsContent)Details.Content;
            yield return null;
            StringAssert.EndsWith(" m/s", content.SpeedLabel.text);
            Assert.IsNull(content.SlowerButton);
            Assert.IsNull(content.FasterButton);
            Assert.IsNull(content.Root.Q<Button>("lift-speed-up"));
        }

        // --- 5.5 food and drink, garage, service buildings ------------------------------------------------------

        [UnityTest]
        public IEnumerator VillagePub_ShowsItsFactsAndSeats()
        {
            yield return NewGame();
            var pub = Session.AddVenue("venue.bar.village-pub");
            Select(SelectionKind.Venue, pub.Id);
            var content = (FoodAndDrinkDetailsContent)Details.Content;
            yield return null;
            Assert.AreEqual("Village Pub", Details.Title.text);
            Assert.AreEqual("Bar", content.Facts.TypeLabel.text);
            Assert.AreEqual(StructureFactsBlock.BuildDateText(Session.Calendar.GameSeconds), content.Facts.BuiltLabel.text);
            Assert.AreEqual("Tl 2 / h", content.Facts.RunningCostLabel.text, "the price list's running cost (game-play-food-drink-catalogue-expansion)");
            Assert.AreEqual("Tl 0", content.Facts.RevenueSeasonLabel.text);
            Assert.AreEqual(pub.Seats.ToString(), content.SeatsLabel.text);
        }

        [UnityTest]
        public IEnumerator GarageRunningCost_RisesOnHire_AndDropsOnDismiss()
        {
            yield return NewGame();
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid, null);
            var garage = new BuildServiceBuildingCommand(design.Id, spot, 0f).Execute(Session).Building;
            Select(SelectionKind.ServiceBuilding, garage.Id);
            var content = (GarageDetailsContent)Details.Content;
            yield return null;
            var before = Session.RunningCostPerHourTaler(new StructureRef(StructureKind.ServiceBuilding, garage.Id));
            Assert.AreEqual(StructureFactsBlock.PerHour(before), content.Facts.RunningCostLabel.text);
            var vehicles = content.Vehicles.Names.Count();

            Assert.IsNotNull(new HireMechanicCommand().Execute(Session)); // hiring moved to the Staff panel (game-play-mechanic-pool)
            yield return null;
            var wage = MaintenanceSystem.WageTalerPerDay / 24.0;
            Assert.AreEqual(StructureFactsBlock.PerHour(before + wage), content.Facts.RunningCostLabel.text, "the wage per hour is added");
            Assert.AreEqual(vehicles + 1, content.Vehicles.Names.Count(), "the mechanic's snowmobile is listed");
            var mechanic = Session.Maintenance.State.Mechanics.First(m => m.GarageId == garage.Id);

            yield return null;
            Assert.IsTrue(new DismissMechanicCommand(mechanic.Id).Execute(Session));
            yield return null;
            Assert.IsNull(Session.Maintenance.State.FindMechanic(mechanic.Id), "dismissed");
            Assert.AreEqual(StructureFactsBlock.PerHour(before), content.Facts.RunningCostLabel.text);
        }

        // --- 5.6 touch only --------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TouchOnly_OpensAHotel_ReadsIt_SwitchesAnOption_AndCloses()
        {
            yield return NewGame();
            _input = new InputTestFixture();
            _input.Setup();
            var touch = InputSystem.AddDevice<Touchscreen>();
            var hotel = Hotel(HotelSize.Large, HotelVariant.Luxurious, 60);
            var picks = PicksNearFocus(SelectionKind.Hotel, hotel.Id, float2.zero);
            yield return null;
            var at = ScreenOf(picks);

            _input.BeginTouch(1, at, queueEventOnly: true, screen: touch);
            yield return null;
            _input.EndTouch(1, at, queueEventOnly: true, screen: touch);
            yield return Frames(2);
            Assert.IsTrue(Details.IsOpen, "a tap opens the panel");
            var content = (AccommodationDetailsContent)Details.Content;
            Assert.AreEqual(8, content.OptionCount);
            foreach (var label in content.Root.Query<Label>().ToList().Where(Shown)) // the closed demolition confirmation is filled when it opens
            {
                Assert.IsFalse(string.IsNullOrEmpty(label.text), "every value is shown without hovering: " + label.name);
            }

            var balance = Session.BalanceTaler;
            Click(content.SwitchOf(AccommodationOption.Bar), touch: true);
            yield return Frames(2);
            Assert.IsTrue(Details.Confirm.IsOpen, "a tap on the switch asks first");
            Click(Details.Confirm.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(balance - 80_000, Session.BalanceTaler);
            Click(Details.CloseButton, touch: true);
            yield return null;
            Assert.IsFalse(Details.IsOpen);
            Object.Destroy(picks.transform.parent.gameObject);
        }

        /// <summary>Whether <paramref name="element"/> and every parent are displayed.</summary>
        private static bool Shown(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.style.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
