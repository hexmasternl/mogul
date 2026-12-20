using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Session;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>grooming-run-report "Last grooming run section in the garage panel" (game-ui-grooming-run-report task 4.1).</summary>
    public sealed class GarageRunReportPanelTests
    {
        private static ConfirmDialog Dialog()
        {
            var root = new VisualElement();
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return new ConfirmDialog(root);
        }

        private static GarageDetailsContent Panel(GameSession session, int garage = 0)
        {
            var panel = new GarageDetailsContent(() => session, session.ServiceBuildings.All[garage].Id, Dialog());
            panel.Refresh();
            return panel;
        }

        private static bool Shown(VisualElement e) => e.style.display != DisplayStyle.None;

        [Test]
        public void SameReportInEveryGarage()
        {
            var session = GroomingRunReportTests.Resort(2, 1, out var slopes);
            Mogul.Tests.Maintenance.MaintenanceTestWorld.Garage(session, new float2(600f, 150f));
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));

            var a = Panel(session, 0).GroomingReport;
            var b = Panel(session, 1).GroomingReport;
            var ids = session.Grooming.LastRunReport.Entries.Select(e => e.SlopeId).ToList();
            Assert.That(ids.Count, Is.EqualTo(3));
            Assert.That(a.SlopeIds, Is.EqualTo(ids));
            Assert.That(b.SlopeIds, Is.EqualTo(ids));
            Assert.That(ids.Select(a.ResultOf), Is.EqualTo(ids.Select(b.ResultOf)));
            Assert.That(a.ResultOf(slopes[2].Id), Is.EqualTo("Failed"));
            Assert.That(a.ResultOf(slopes[0].Id), Is.EqualTo("Completed"));
        }

        [Test]
        public void ReasonOnTap_ShowsAndHidesTheReasonAndFix()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            var id = slopes[1].Id;
            session.Grooming.RestoreReport(new GroomingRunReport(new[]
            {
                new GroomingRunReportEntry(slopes[0].Id, GroomingNightResult.Groomed), new GroomingRunReportEntry(id, GroomingNightResult.NoDriver),
            }));
            var block = Panel(session).GroomingReport;

            Assert.That(block.FailedButtonOf(slopes[0].Id), Is.Null, "Completed is a label");
            Assert.That(block.FailedButtonOf(id), Is.Not.Null);
            Assert.That(block.IsReasonShown(id), Is.False);

            block.ToggleReason(id);
            Assert.That(block.IsReasonShown(id), Is.True);
            Assert.That(block.ReasonOf(id).text, Is.EqualTo("No mechanic to drive"));
            Assert.That(block.FixOf(id).text, Is.EqualTo("Hire more mechanics in the Staff panel."));

            block.Refresh(session);
            Assert.That(block.IsReasonShown(id), Is.True, "an open reason stays open while the panel refreshes");

            block.ToggleReason(id);
            Assert.That(block.IsReasonShown(id), Is.False);
        }

        [Test]
        public void WinchFix_DropsTheResearchOnceInvented()
        {
            var session = GroomingRunReportTests.Resort(0, 1, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            var panel = Panel(session);
            var id = slopes[0].Id;
            Assert.That(panel.GroomingReport.FixOf(id).text, Is.EqualTo(GroomingRunTexts.NeedsWinchFix));
            Assert.That(panel.GroomingReport.ReasonOf(id).text, Is.EqualTo("Needs a winch groomer"));

            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            panel.Refresh();
            Assert.That(panel.GroomingReport.FixOf(id).text, Is.EqualTo("Make a groomer a winch groomer at a maintenance garage."));
        }

        [Test]
        public void FocusASlope_MovesTheCameraToItsMiddle()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            session.Grooming.RestoreReport(new GroomingRunReport(slopes.Select(s => new GroomingRunReportEntry(s.Id, GroomingNightResult.Groomed))));
            var block = Panel(session).GroomingReport;
            var focused = new List<float2>();
            block.Focus = focused.Add;

            block.FocusSlope(slopes[1].Id);

            var slope = slopes[1];
            Assert.That(focused, Is.EqualTo(new[] { slope.Profile.PointAt(slope.Length * 0.5f) }));
            Assert.That(block.NameOf(slopes[1].Id).text, Is.EqualTo("Slope " + slopes[1].Id));
        }

        [Test]
        public void NoRunYet()
        {
            var session = NightRunStepTests.Resort(2, out _);
            var block = Panel(session).GroomingReport;
            Assert.That(Shown(block.EmptyLabel), Is.True);
            Assert.That(block.EmptyLabel.text, Is.EqualTo("No grooming run yet"));
            Assert.That(Shown(block.UnderWayLabel), Is.False);
            Assert.That(block.SlopeIds, Is.Empty);
        }

        [Test]
        public void RunInProgress_ShowsLastNightsReportAndTheNote()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            var panel = Panel(session);
            Assert.That(Shown(panel.GroomingReport.UnderWayLabel), Is.False);

            GroomerDriverTests.Step(session, At(12, 4, 22));
            panel.Refresh();
            Assert.That(Shown(panel.GroomingReport.UnderWayLabel), Is.True);
            Assert.That(panel.GroomingReport.UnderWayLabel.text, Is.EqualTo("Tonight's run is under way"));
            Assert.That(Shown(panel.GroomingReport.EmptyLabel), Is.False);
            Assert.That(panel.GroomingReport.SlopeIds, Is.EquivalentTo(slopes.Select(s => s.Id)));
        }

        [Test]
        public void DemolishedSlope_LeavesTheSection()
        {
            var session = GroomingRunReportTests.Resort(1, 1, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            var panel = Panel(session);
            Assert.That(panel.GroomingReport.SlopeIds.Count(), Is.EqualTo(2));

            session.Demolish(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, slopes[1].Id));
            panel.Refresh();
            Assert.That(panel.GroomingReport.SlopeIds, Is.EqualTo(new[] { slopes[0].Id }));
        }

        [Test]
        public void ControlsAreButtons_WithTheHitTargetClasses()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.RestoreReport(new GroomingRunReport(new[] { new GroomingRunReportEntry(slopes[0].Id, GroomingNightResult.NoTimeLeft) }));
            var block = Panel(session).GroomingReport;
            Assert.That(block.FailedButtonOf(slopes[0].Id).ClassListContains("details-panel__control"), Is.True);
            Assert.That(block.NameOf(slopes[0].Id).ClassListContains(GroomingReportBlock.LinkClass), Is.True);
            Assert.That(block.NameOf(slopes[0].Id).parent.parent.ClassListContains(DetailsRows.ControlRowClass), Is.True, "the row keeps the 44 px minimum");
        }
    }
}
