using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The automated stand-in for the touch-only play-through of game-play-parking-lot-upgrade task 7.2: place a Large
    /// parking lot by touch until it connects, set the fee to Tl 5 in the Lift passes panel, let cars come, follow the one
    /// "Parking too expensive" warning (Show me and Set parking fee), lower the fee to Tl 2, see cars park on the raised
    /// lot, the Parking line in the finance panel, and save and load.
    /// </summary>
    public sealed class ParkingLotPlayThroughTests : HudFixture
    {
        private static GameSession Session => GameUi.Game;

        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static LiftPassesPanel Passes => GameUi.LiftPasses;

        private static NotificationDrawerController Drawer => Hud.Drawer;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private sealed class RecordingCamera : ICameraControls
        {
            public float2? Focused;

            public CameraView View => default;

            public CameraView TargetView => default;

            public float3 FocusPosition => default;

            public float3 CameraPosition => default;

            public float ZoomLevel => 0f;

            public bool IgnoreLimits { get; set; }

            public void Zoom(float steps) { }

            public void Rotate(float degrees) { }

            public void Tilt(float degrees) { }

            public void ResetHeading() { }

            public void SetView(CameraView view) { }

            public void FocusOn(float2 point) => Focused = point;
        }

        /// <summary>A valid Large lot spot whose entry road, at the returned yaw, ends 2 m from the main road.</summary>
        private static (float2 Centre, float Yaw)? ConnectingSpot(float2 size)
        {
            var main = Session.Roads.MainRoad;
            if (main == null)
            {
                return null;
            }

            var points = main.Points;
            for (var i = 0; i + 1 < points.Count; i++)
            {
                for (var t = 0.25f; t < 1f; t += 0.25f)
                {
                    var p = math.lerp(points[i], points[i + 1], t);
                    for (var yaw = 0f; yaw < 360f; yaw += ServiceBuildTool.RotateStepDegrees)
                    {
                        var forward = ServiceBuildingPlacement.ToWorld(float2.zero, yaw, new float2(0f, 1f));
                        var centre = p - forward * (size.y * 0.5f + 8f + 2f);
                        if (Session.CheckParkingLot(centre, yaw, size, ParkingLotTypes.Large.Id).IsValid
                            && Session.Roads.IsReachable(ParkingLotDesign.EntryRoadEndOf(centre, yaw, size), 5f))
                        {
                            return (centre, yaw);
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>Day visitor groups that choose their lot when their car enters, arriving from an hour from now.</summary>
        private static void Cars(int count, long from)
        {
            var day = VisitorSystem.DayOf(from);
            for (var i = 0; i < count; i++)
            {
                Session.Visitors.Registry.AddGroup(new VisitorGroup
                {
                    Kind = VisitorKind.DayVisitor,
                    HomeKind = VisitorHomeKind.ParkingLot,
                    HomeId = -1,
                    StayStartDay = day,
                    StayDays = 1,
                    ArriveAt = from + 3600 + i * 30,
                    LeaveAt = from + 8 * 3600,
                    Tolerance = 1f,
                });
            }
        }

        /// <summary>Steps the cars (the game is paused) from <paramref name="from"/> for <paramref name="seconds"/>.</summary>
        private static void Drive(long from, long seconds, System.Action<Car> watch = null)
        {
            for (var t = from; t < from + seconds; t += 5)
            {
                Session.Cars.Step(Session.Roads, Session.ParkingLots, Session.Visitors.Registry, t, t + 5);
                if (watch != null)
                {
                    foreach (var car in Session.Cars.Cars)
                    {
                        watch(car);
                    }
                }
            }
        }

        private static IEnumerator OpenLiftPasses()
        {
            Click(GameUi.ResortMenu.Pill, touch: true);
            yield return Settle();
            Click(GameUi.ResortMenu.EntryButton(LiftPassesPanel.EntryId), touch: true);
            yield return Settle();
            Assert.IsTrue(Passes.IsOpen, "the Lift passes panel opened");
            Passes.Scroll.ScrollTo(Passes.ParkingSection);
            yield return Frames(3);
        }

        private static IEnumerator Tap(Button button, int times)
        {
            for (var i = 0; i < times; i++)
            {
                Click(button, touch: true);
                yield return null;
            }
        }

        private static IEnumerator OpenWarning(string title)
        {
            yield return new WaitForSecondsRealtime(0.5f); // the pill's entry animation
            Click(Drawer.Pill.Handle, touch: true);
            yield return Frames(3);
            Assert.IsTrue(Drawer.Queue.IsOpen, "the drawer opened");
            var row = Drawer.List.Query(className: NotificationDrawerController.RowClass).ToList()
                .Find(r => r.Q<Label>(className: "notification-row__title").text == title);
            Assert.IsNotNull(row, "a row for " + title);
            Click(row, touch: true);
            yield return Frames(3);
            Assert.AreEqual(title, Drawer.Shown?.Title);
        }

        [UnityTest]
        public IEnumerator TouchOnly_LargeLot_Fee_Warning_LowerFee_Finance_AndSave()
        {
            yield return NewGame(mobile: true);
            Session.Speed.Select(GameSpeed.Paused); // the test drives the cars itself

            // Place a Large parking lot by touch, rotating until the preview says "Connects to road".
            var menu = GameUi.BuildMenu;
            Click(menu.BuildButton, touch: true);
            yield return null;
            Click(menu.TileOf(BuildCategory.Services), touch: true);
            yield return null;
            var card = Tool.Picker.CardOf(ServiceBuildTool.LargeParkingLotCard.Key);
            Tool.Picker.Root.Q<ScrollView>("service-picker-scroll").ScrollTo(card);
            yield return Frames(2);
            Click(card, touch: true);
            yield return null;
            Assert.IsTrue(Tool.IsPlacingLot);
            var found = ConnectingSpot(Tool.LotSize);
            if (!found.HasValue)
            {
                Assert.Inconclusive("no Large lot spot by the main road on this map");
            }

            var (centre, yaw) = found.Value;
            Tool.MoveTo(centre, true);
            yield return null;
            var guard = 0;
            while (Mathf.Abs(Mathf.DeltaAngle(Tool.YawDegrees, yaw)) > 0.5f && guard++ < 24) // turn to the searched yaw: another yaw may connect but not fit
            {
                Click(Tool.RotateRightButton, touch: true);
                yield return null;
                Tool.MoveTo(centre, true);
                yield return null;
            }

            Assert.IsTrue(Tool.LotConnected, "rotated until the entry road meets the road");
            Assert.AreEqual(0f, Mathf.DeltaAngle(Tool.YawDegrees, yaw), 0.5f);
            StringAssert.Contains(ServiceBuildTool.ConnectsText, Tool.StepBar.Figures);
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return Frames(2);
            Assert.AreEqual(1, Session.ParkingLots.Count);
            var lot = Session.ParkingLots.All[0];
            Assert.AreSame(ParkingLotTypes.Large, lot.Type);
            Assert.IsTrue(Session.IsLotConnected(lot));
            if (Tool.IsPlacingLot)
            {
                Click(Tool.StepBar.CancelButton, touch: true);
                yield return null;
            }

            // Set the fee to Tl 5 by touch.
            yield return OpenLiftPasses();
            yield return Tap(Passes.ParkingPlusButton, 3);
            Click(Passes.ApplyButton, touch: true);
            yield return Settle();
            Assert.AreEqual(5, Session.ParkingFees.FeeTaler);

            // A morning of cars: visitors pay up to about Tl 3, so every car turns at the entry road and drives on.
            var raised = new List<Notification>();
            Session.Visitors.Raised += raised.Add;
            var now = Session.Calendar.GameSeconds;
            Cars(12, now);
            var turned = false;
            Drive(now, 2 * 3600, car => turned |= car.State == CarState.TurningAway && car.LotId == lot.Id);
            Assert.IsTrue(turned, "cars turned at the lot's entry road");
            Assert.AreEqual(12, Session.FeeDriveOnsToday(lot.Id));
            var warnings = raised.Where(n => n.Title == ParkingWarnings.TooExpensiveTitle).ToList();
            Assert.AreEqual(1, warnings.Count, "one Parking too expensive warning");
            yield return Frames(3);

            // Show me goes to the lot.
            var camera = new RecordingCamera();
            var real = CameraControls.Current;
            CameraControls.Current = camera;
            try
            {
                yield return OpenWarning(ParkingWarnings.TooExpensiveTitle);
                Assert.GreaterOrEqual(Drawer.ShowMeButton.worldBound.height, 44f);
                Click(Drawer.ShowMeButton, touch: true);
                yield return Frames(3);
                Assert.IsTrue(camera.Focused.HasValue, "Show me moves the camera");
                Assert.Less(math.distance(camera.Focused.Value, lot.Centre), 0.01f, "to the lot");
            }
            finally
            {
                CameraControls.Current = real;
            }

            // Set parking fee opens the Parking section; lower the fee to Tl 2.
            yield return OpenWarning(ParkingWarnings.TooExpensiveTitle);
            Assert.AreEqual(ParkingWarnings.SetParkingFeeLabel, Drawer.ActionButton.text);
            Click(Drawer.ActionButton, touch: true);
            yield return Settle();
            Assert.IsTrue(Passes.IsOpen);
            Assert.IsTrue(Passes.ParkingInView, "the Parking section is in view");
            yield return Tap(Passes.ParkingMinusButton, 3);
            Click(Passes.ApplyButton, touch: true);
            yield return Settle();
            Assert.AreEqual(2, Session.ParkingFees.FeeTaler);

            // Now cars drive up the ramp and park on the raised surface, paying Tl 2 each.
            var later = now + 2 * 3600;
            Cars(4, later);
            Drive(later, 2 * 3600);
            var parked = Session.Cars.Cars.Where(c => c.State == CarState.Parked && c.LotId == lot.Id).ToList();
            Assert.AreEqual(4, parked.Count, "every car parked");
            var presenter = Object.FindAnyObjectByType<InfrastructurePresenter>();
            Assert.IsNotNull(presenter);
            foreach (var car in parked)
            {
                var ground = Session.Field.AltitudeAt(car.Position.x, car.Position.y);
                Assert.Greater(presenter.CarPosition(car).y, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(ground + 0.4f), "the car stands on the raised lot");
            }

            Assert.AreEqual(1, warnings.Count, "still one warning that day");

            // The Parking line in the finance panel.
            GameUi.Finance.Open();
            GameUi.Finance.SelectPeriod(FinancePeriod.Today);
            yield return Frames(3);
            Assert.AreEqual("Tl 8", GameUi.Finance.AmountText(FinanceCategory.Parking));
            GameUi.Finance.Close();

            // Saving and loading keeps the fee and the lot type.
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(Session.Capture())), Session.Field, Session.Cover);
            Assert.AreEqual(2, restored.ParkingFees.FeeTaler);
            Assert.AreSame(ParkingLotTypes.Large, restored.ParkingLots.Find(lot.Id).Type);
            Assert.AreEqual(12, restored.FeeDriveOnsToday(lot.Id));
        }
    }
}
