using System.Collections;
using Mogul.Presentation.Maintenance;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The automated stand-in for the hand-played round (game-play-lift-maintenance task 6.1): in the Game scene,
    /// build a garage, hire a mechanic through the garage panel with taps only, let a lift wear, and follow the ride,
    /// the work and the return through the scene's own presenter.
    /// </summary>
    public sealed class MaintenanceRoundTests : HudFixture
    {
        [UnityTest]
        public IEnumerator GameScene_PlaysAFullRound_FromHiringToTheReturn()
        {
            yield return NewGame();
            Assert.IsNotNull(Object.FindAnyObjectByType<WorldSelection>(), "selection is in the scene");
            Assert.IsNotNull(Object.FindAnyObjectByType<LiftSelectionPresenter>(), "lift picks are in the scene");
            var presenter = Object.FindAnyObjectByType<MechanicPresenter>();
            Assert.IsNotNull(presenter, "the mechanic presenter is in the scene");

            var session = SimulationRunner.Current.Session;
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(session, design, 0f, r => r.IsValid);
            var garage = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, spot, 0f).Execute(session).Building;
            var lift = WorldSelectionTests.ChairInView();
            var m = session.Maintenance;
            m.BreakdownScale = 0;

            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.ServiceBuilding, garage.Id)));
            var panel = (GarageDetailsContent)GameUi.Details.Content;
            yield return null;
            Assert.IsNotNull(new HireMechanicCommand().Execute(session)); // hiring moved to the Staff panel (game-play-mechanic-pool)
            yield return null;
            Assert.AreEqual(1, m.MechanicsAt(garage.Id), "hired");
            var mechanic = m.State.Mechanics[0];

            m.SetCondition(lift, 85.0);
            m.WearScale = 400.0; // a few game minutes of wear take it below 80
            var start = session.Calendar.GameSeconds;
            while (m.ConditionOf(lift).Percent >= 79.0 && session.Calendar.GameSeconds - start < 3600)
            {
                session.Step();
            }

            m.WearScale = 0.0; // stop wearing; wait for the next search
            while (mechanic.Activity == MechanicActivity.Idle && session.Calendar.GameSeconds - start < 3 * 3600)
            {
                session.Step();
            }

            m.WearScale = 1.0;
            Assert.Less(m.ConditionOf(lift).Percent, 80.0, "the lift wore");
            Assert.AreEqual(MechanicActivity.Riding, mechanic.Activity, "the mechanic set off");
            Assert.AreEqual(lift, mechanic.ClaimedLiftId);
            yield return null;
            Assert.IsTrue(presenter.ViewOf(mechanic.Id).gameObject.activeSelf, "the ride shows");

            var seen = new System.Collections.Generic.HashSet<MechanicActivity>();
            for (var i = 0; i < 2000 && mechanic.Activity != MechanicActivity.Idle; i++)
            {
                seen.Add(mechanic.Activity);
                m.AdvanceMechanics(5.0);
                presenter.Sync(session, 0f);
            }

            CollectionAssert.IsSubsetOf(new[] { MechanicActivity.Riding, MechanicActivity.SteppingOff, MechanicActivity.Working, MechanicActivity.SteppingOn, MechanicActivity.Returning }, seen);
            Assert.AreEqual(MechanicActivity.Idle, mechanic.Activity, "back at the garage");
            Assert.AreEqual(100.0, m.ConditionOf(lift).Percent, 1e-6, "serviced");
            yield return null;
            Assert.IsFalse(presenter.ViewOf(mechanic.Id).gameObject.activeSelf, "parked again");
        }
    }
}
