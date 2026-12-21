using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Game scene's camera rig and play area (navigation task 4.1).</summary>
    public sealed class GameCameraTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && CameraRig.Current != null, "Game scene with the camera rig");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANewGameOpensAtTheStartView_WithOnlyTheStartAreaRevealed()
        {
            yield return NewGame();
            var rig = CameraRig.Current;
            Assert.That(rig.Settings, Is.Not.Null, "the rig has its settings asset");
            var start = rig.StartView;
            Assert.That(rig.Loader.MapId, Is.EqualTo("base"), "a new game plays the base map");
            Assert.That(start, Is.EqualTo(rig.Settings.StartView), "the base map's entry opens on the same view as before the catalogue");
            var view = rig.View;
            Assert.That(math.distance(view.Focus, start.Focus), Is.LessThan(1f), "focus");
            Assert.That(math.abs(CameraRigMath.DeltaHeading(view.Heading, start.Heading)), Is.LessThan(0.5f), "heading");
            Assert.That(view.Pitch, Is.EqualTo(start.Pitch).Within(0.5f), "pitch");
            Assert.That(view.Distance, Is.EqualTo(start.Distance).Within(1f), "distance");
            Assert.That(CameraControls.Current, Is.SameAs(rig));
            Assert.That(rig.Settings.MapEdgeMargin, Is.EqualTo(CameraSettingsAsset.DefaultMapEdgeMargin), "the camera keeps the default map-edge margin");

            var area = PlayArea.Current;
            Assert.That(area, Is.Not.Null, "the Game scene sets the play area");
            CollectionAssert.AreEqual(new[] { area.Definition.StartAreaId }, area.Revealed, "only the start area");
            Assert.IsTrue(area.Contains(view.Focus), "the start view's focus is in the play area");

            var main = Camera.main;
            Assert.That(main.GetComponent<CinemachineBrain>(), Is.Not.Null, "the main camera has the Brain");
            Assert.That(main.fieldOfView, Is.EqualTo(50f).Within(0.01f));
            Assert.That(main.nearClipPlane, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(main.farClipPlane, Is.EqualTo(12000f).Within(1f));
            Assert.That(Vector3.Distance(main.transform.position, rig.CameraPosition), Is.LessThan(0.1f), "the Brain shows the rig's view");
        }

        [UnityTest]
        public IEnumerator AnotherNewGame_StartsAgainWithOnlyTheStartArea()
        {
            yield return NewGame();
            PlayArea.Current.RevealNext();
            PlayArea.Current.RevealNext();
            Assert.That(PlayArea.Current.Revealed.Count, Is.EqualTo(3));

            yield return ClickMainMenu();
            // Leaving saves first on a worker thread; batch-mode frames are short, so allow more than the default 300.
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "main menu", 3000);
            Assert.That(PlayArea.Current, Is.Null, "leaving the game clears the play area");
            Assert.That(CameraControls.Current, Is.Null, "and the camera controls");
            yield return null;
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && CameraRig.Current != null && PlayArea.Current != null, "the second game");
            Assert.That(PlayArea.Current.Revealed.Count, Is.EqualTo(1));
        }
    }
}
