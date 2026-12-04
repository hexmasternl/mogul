using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.UI.Build;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>object-details-panel spec "Selecting an object" (game-play-lift-maintenance task 4.1).</summary>
    public sealed class WorldSelectionTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        /// <summary>A double chair through the camera's focus, its pick colliders built; returns the lift id.</summary>
        internal static int ChairInView()
        {
            var focus = CameraRig.Current.View.Focus;
            var line = new ChairLiftLine(ChairLiftCatalogue.DoubleId, focus - new float2(0f, 150f), focus + new float2(0f, 150f),
                new[] { new ChairTower(100f, 10), new ChairTower(200f, 10) });
            var lift = Session.Lifts.AddChairLift(ChairCablePath.Build(line, Session.Field));
            Object.FindAnyObjectByType<LiftSelectionPresenter>().Refresh();
            return lift.Id;
        }

        /// <summary>Where the middle of a pick collider of <paramref name="liftId"/> named <paramref name="part"/> shows on screen.</summary>
        internal static Vector2 ScreenOf(int liftId, string part)
        {
            var group = Object.FindAnyObjectByType<LiftSelectionPresenter>().GroupOf(liftId);
            Assert.IsNotNull(group, "the lift has pick colliders");
            var collider = group.transform.Find(part).GetComponent<Collider>();
            var screen = Camera.main.WorldToScreenPoint(collider.bounds.center);
            if (screen.z <= 0f || screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
            {
                Assert.Inconclusive(part + " is not on screen");
            }

            return screen;
        }

        private static WorldSelection Picker => Object.FindAnyObjectByType<WorldSelection>();

        [UnityTest]
        public IEnumerator TapOnAPole_SelectsTheLift()
        {
            yield return NewGame();
            var id = ChairInView();
            yield return null;
            var tower = ScreenOf(id, "Tower 1");
            SelectionTarget? selected = null;
            WorldSelectionHub.Selected += t => selected = t;

            Picker.PointerDown(tower);
            Assert.IsTrue(Picker.PointerUp(tower));

            Assert.AreEqual(new SelectionTarget(SelectionKind.Lift, id), selected);
            Assert.AreEqual(new SelectionTarget(SelectionKind.Lift, id), WorldSelectionHub.Current);
        }

        [UnityTest]
        public IEnumerator DragAcrossALift_SelectsNothing()
        {
            yield return NewGame();
            var id = ChairInView();
            yield return null;
            var tower = ScreenOf(id, "Tower 1");
            Picker.PointerDown(tower - new Vector2(60f, 0f));
            Picker.PointerMove(tower);
            Assert.IsFalse(Picker.PointerUp(tower), "a camera drag never selects");
            Assert.IsNull(WorldSelectionHub.Current);
        }

        [UnityTest]
        public IEnumerator WithTheApartmentToolOpen_ATapSelectsNothing()
        {
            yield return NewGame();
            var id = ChairInView();
            yield return null;
            var tower = ScreenOf(id, "Span 2");
            Assert.IsTrue(GameUi.Session.Tools.Start(BuildCategory.Accommodation), "the apartment tool opens");
            yield return null;
            Picker.PointerDown(tower);
            Assert.IsFalse(Picker.PointerUp(tower));
            Assert.IsNull(WorldSelectionHub.Current);
        }
    }
}
