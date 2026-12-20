using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The Last grooming run section in the real details panel (grooming-run-report, game-ui-grooming-run-report tasks
    /// 4.1 Keyboard and 4.2): a failed slope opens its reason by tap, click or Submit, the name moves the camera with the
    /// panel open, every control is a hit target, and a picture at 1920×1080 and at 1280×720 with touch.
    /// </summary>
    public sealed class GroomingReportPanelPlayTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static DetailsPanel Details => GameUi.Details;

        private static BuiltServiceBuilding Garage()
        {
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid, null);
            var result = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, spot, 0f).Execute(Session);
            Assert.IsTrue(result.Built);
            return result.Building;
        }

        /// <summary>A slope beside the game's chair lift, from its top back to its base.</summary>
        private static Slope SlopeBesideTheChair()
        {
            var lift = WorldSelectionTests.ChairInView();
            var ends = Session.LiftEnds().First(e => e.LiftId == lift);
            Session.BalanceTaler = 50_000_000;
            foreach (var x in new[] { 30f, -30f, 60f, -60f })
            {
                var side = new float2(x, 0f);
                var result = Session.BuildSlope(new SlopeRequest(ends.Exit + side, 80f, ends.Entrance + side, 80f, null, 20f));
                if (result.Built)
                {
                    return result.Slope;
                }
            }

            Assert.Inconclusive("no slope fits beside the chair lift");
            return null;
        }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        [UnityTest]
        public IEnumerator FailedSlope_ReasonOnTapClickAndSubmit_NameFocuses_HitTargets_AndPictures([Values(false, true)] bool touch)
        {
            yield return NewGame(touch);
            var texture = touch ? UseClearedScreenSize(1280, 720) : UseClearedScreenSize(1920, 1080);
            var garage = Garage();
            var slope = SlopeBesideTheChair();
            Session.Grooming.RestoreReport(new GroomingRunReport(new[] { new GroomingRunReportEntry(slope.Id, GroomingNightResult.NeedsWinch) }));
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.ServiceBuilding, garage.Id)));
            yield return Frames(3);

            var block = ((GarageDetailsContent)Details.Content).GroomingReport;
            var failed = block.FailedButtonOf(slope.Id);
            Assert.IsNotNull(failed);
            Assert.AreEqual("Failed", failed.text);
            Details.Body.ScrollTo(failed);
            yield return Frames(2);

            Click(failed, touch);
            yield return Frames(2);
            Assert.IsTrue(block.IsReasonShown(slope.Id), "Failed opens the reason");
            Assert.AreEqual("Needs a winch groomer", block.ReasonOf(slope.Id).text);
            Assert.IsTrue(IsShown(block.FixOf(slope.Id)));
            Details.Body.ScrollTo(block.FixOf(slope.Id));
            yield return Frames(3);
            Capture(texture, touch ? "grooming-report-4.2-1280x720-touch" : "grooming-report-4.2-1920x1080");

            foreach (var button in Details.Container.Query<Button>().Where(IsShown).ToList())
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} '{button.text}' width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} '{button.text}' height {button.layout}");
            }

            Click(failed, touch);
            yield return Frames(1);
            Assert.IsFalse(block.IsReasonShown(slope.Id), "tapping Failed again hides it");

            failed.Focus();
            Send(NavigationSubmitEvent.GetPooled(), failed);
            yield return Frames(1);
            Assert.IsTrue(block.IsReasonShown(slope.Id), "Submit opens it as a tap does");

            var focused = new List<float2>();
            block.Focus = focused.Add;
            Click(block.NameOf(slope.Id), touch);
            yield return Frames(1);
            Assert.AreEqual(1, focused.Count, "the name moves the camera");
            Assert.IsTrue(Details.IsOpen, "the garage panel stays open");
        }

        [UnityTest]
        public IEnumerator NameButton_UsesTheRealCamera()
        {
            yield return NewGame();
            var garage = Garage();
            var slope = SlopeBesideTheChair();
            Session.Grooming.RestoreReport(new GroomingRunReport(new[] { new GroomingRunReportEntry(slope.Id, GroomingNightResult.Groomed) }));
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.ServiceBuilding, garage.Id)));
            yield return Frames(3);

            var block = ((GarageDetailsContent)Details.Content).GroomingReport;
            Assert.AreEqual("Completed", block.ResultOf(slope.Id));
            Assert.IsNotNull(CameraControls.Current);
            block.FocusSlope(slope.Id);
            var target = slope.Profile.PointAt(slope.Length * 0.5f);
            yield return WaitFor(() =>
            {
                var focus = CameraControls.Current.FocusPosition;
                return math.distance(new float2(focus.x, focus.z), target) < 60f;
            }, "the camera moved to the slope");
            Assert.IsTrue(Details.IsOpen);
        }
    }
}
