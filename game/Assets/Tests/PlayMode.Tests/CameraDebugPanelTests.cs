using System.Collections;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The development camera read-out (navigation task 5.2).</summary>
    public sealed class CameraDebugPanelTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static CameraDebugPanel Panel => GameUi.CameraDebug;
        private static CameraRig Rig => CameraRig.Current;

        private static Button HudButton(string name) => GameUi.Root.Q<Button>(name);

        private static string Text(string name) => GameUi.Root.Q<Label>(name).text;

        private IEnumerator OpenInANewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null && GameUi.CameraDebug != null
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true } && CameraRig.Current != null, "Game scene");
            yield return null;
            Click(HudButton(CameraDebugPanel.ToggleName), touch: true);
            yield return null;
            Assert.IsTrue(Panel.IsOpen, "the toggle opens the read-out");
            yield return null; // layout
        }

        private static IEnumerator Settle()
        {
            yield return null; // the rig applies its limits in its next step
            var until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until)
            {
                var v = Rig.View;
                var t = Rig.TargetView;
                if (math.distance(v.Focus, t.Focus) < 0.05f && math.abs(CameraRigMath.DeltaHeading(v.Heading, t.Heading)) < 0.05f
                    && math.abs(v.Pitch - t.Pitch) < 0.05f && math.abs(v.Distance - t.Distance) < 0.05f)
                {
                    yield break;
                }

                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheButtonsAreHitTargets_AndTheStackSitsBottomRight()
        {
            yield return OpenInANewGame();
            foreach (var name in new[]
                     {
                         CameraDebugPanel.ToggleName, CameraDebugPanel.CopyViewName, CameraDebugPanel.IgnoreLimitsName,
                         CameraDebugPanel.RevealNextName, CameraDebugPanel.ResetAreasName,
                     })
            {
                var layout = HudButton(name).layout;
                Assert.That(layout.width >= 44f - 0.01f && layout.height >= 44f - 0.01f, Is.True, $"{name} is {layout.size}");
            }

            var camera = HudButton(CameraDebugPanel.ToggleName).worldBound;
            var snow = HudButton(SnowDebugPanel.ToggleName).worldBound;
            Assert.That(camera.xMax, Is.LessThanOrEqualTo(snow.xMin + 0.5f), "next to the snow toggle, on its left");
            Assert.That(camera.yMax, Is.EqualTo(snow.yMax).Within(1f), "on the same bottom line");
            Assert.IsFalse(GameUi.CameraControlsPanel.Strip.worldBound.Overlaps(camera), "clear of the camera controls");
        }

        [UnityTest]
        public IEnumerator ZoomingChangesTheShownDistanceAndZoom()
        {
            yield return OpenInANewGame();
            yield return Settle();
            yield return new WaitForSecondsRealtime(0.3f);
            var distance = Text(CameraDebugPanel.DistanceName);
            var zoom = Text(CameraDebugPanel.ZoomName);
            StringAssert.Contains($"{Rig.View.Distance:F0} m", distance);

            Rig.Zoom(4f);
            yield return Settle();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Text(CameraDebugPanel.DistanceName), Is.Not.EqualTo(distance), "the distance");
            Assert.That(Text(CameraDebugPanel.ZoomName), Is.Not.EqualTo(zoom), "the zoom %");
            Panel.Refresh(); // compare with the rig at this very frame
            StringAssert.Contains($"{Rig.View.Distance:F0} m", Text(CameraDebugPanel.DistanceName));
            StringAssert.Contains($"{Rig.ZoomLevel * 100f:F0} %", Text(CameraDebugPanel.ZoomName));

            // At rest, a refresh writes nothing.
            var writes = Panel.LabelWrites;
            Panel.Refresh();
            Panel.Refresh();
            Assert.That(Panel.LabelWrites, Is.EqualTo(writes), "labels are written only when their text changes");
        }

        [UnityTest]
        public IEnumerator CopyView_PutsALineOnTheClipboard_ThatParsesBackToTheView()
        {
            yield return OpenInANewGame();
            Rig.SetView(new CameraView(new float2(2010f, 760f), 30f, 48f, 420f));
            yield return Settle();
            GUIUtility.systemCopyBuffer = string.Empty;
            Click(HudButton(CameraDebugPanel.CopyViewName));
            var line = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrEmpty(line))
            {
                // Some batch-mode hosts have no clipboard; the panel keeps what it copied.
                line = Panel.CopiedView;
            }

            Assert.IsTrue(CameraViewText.TryParse(line, out var parsed, out var error), $"'{line}': {error}");
            var view = Rig.View;
            Assert.That(math.distance(parsed.Focus, view.Focus), Is.LessThan(0.01f), "focus");
            Assert.That(parsed.Heading, Is.EqualTo(view.Heading).Within(0.01f), "heading");
            Assert.That(parsed.Pitch, Is.EqualTo(view.Pitch).Within(0.01f), "pitch");
            Assert.That(parsed.Distance, Is.EqualTo(view.Distance).Within(0.01f), "distance");
        }

        [UnityTest]
        public IEnumerator RevealNextTwice_ThenReset_LeavesOnlyTheStartArea_AndTheViewUnchanged()
        {
            yield return OpenInANewGame();
            var area = PlayArea.Current;
            Click(HudButton(CameraDebugPanel.RevealNextName), touch: true);
            Click(HudButton(CameraDebugPanel.RevealNextName), touch: true);
            yield return null;
            Assert.That(area.Revealed.Count, Is.EqualTo(3));
            var other = area.Revealed.First(id => id != area.Definition.StartAreaId);
            yield return new WaitForSecondsRealtime(0.3f);
            StringAssert.Contains(other, Text(CameraDebugPanel.AreasName));

            // Move the focus into another revealed area, then take it away again.
            var inside = area.Definition.Get(other).Outline;
            var centre = float2.zero;
            foreach (var p in inside)
            {
                centre += p;
            }

            centre /= inside.Length;
            Rig.SetView(new CameraView(centre, 0f, 40f, 350f));
            yield return Settle();
            Assert.IsFalse(area.Definition.Get(area.Definition.StartAreaId).Contains(Rig.View.Focus), "the focus is outside the start area");

            var before = Rig.View;
            Click(HudButton(CameraDebugPanel.ResetAreasName), touch: true);
            yield return Settle();
            CollectionAssert.AreEqual(new[] { area.Definition.StartAreaId }, area.Revealed, "only the start area");
            Assert.That(math.distance(Rig.View.Focus, before.Focus), Is.LessThan(0.05f), $"the camera's view does not change: {Rig.View.Focus}");
            Assert.That(Rig.View.Distance, Is.EqualTo(before.Distance).Within(0.05f));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Text(CameraDebugPanel.AreasName), Is.EqualTo("Areas " + area.Definition.StartAreaId));
        }

        [UnityTest]
        public IEnumerator IgnoreLimits_TogglesTheRigsLimits()
        {
            yield return OpenInANewGame();
            Assert.IsFalse(Rig.IgnoreLimits);
            Click(HudButton(CameraDebugPanel.IgnoreLimitsName));
            Assert.IsTrue(Rig.IgnoreLimits);
            StringAssert.EndsWith("on", HudButton(CameraDebugPanel.IgnoreLimitsName).text);
            Click(HudButton(CameraDebugPanel.IgnoreLimitsName));
            Assert.IsFalse(Rig.IgnoreLimits);
            yield return null;
        }

        /// <summary>camera-navigation "Ignore limits for tuning", scenario "Look beyond the map edge".</summary>
        [UnityTest]
        public IEnumerator LookBeyondTheMapEdge()
        {
            yield return OpenInANewGame();
            Rig.SetView(new CameraView(new float2(150f, 2000f), 270f, 30f, 450f));
            yield return Settle();
            Click(HudButton(CameraDebugPanel.IgnoreLimitsName), touch: true);
            Assert.IsTrue(Rig.IgnoreLimits);
            for (var i = 0; i < 60; i++)
            {
                Rig.KeyPan(new float2(0f, 1f), 1f / 30f); // forward: west, past the map's edge
                yield return null;
            }

            yield return Settle();
            Assert.That(Rig.View.Focus.x, Is.LessThan(0f), $"the view kept moving past the edge: {Rig.View.Focus}");

            Click(HudButton(CameraDebugPanel.IgnoreLimitsName), touch: true);
            Assert.IsFalse(Rig.IgnoreLimits);
            yield return Settle();
            Assert.That(Rig.View.Focus.x, Is.EqualTo(Rig.MapEdgeMargin).Within(0.1f), $"the focus {Rig.View.Focus} is back on the map, inside the margin");
        }

        /// <summary>camera-navigation "Ignore limits for tuning", scenario "Zoom past the limits".</summary>
        [UnityTest]
        public IEnumerator ZoomPastTheLimits()
        {
            yield return OpenInANewGame();
            Click(HudButton(CameraDebugPanel.IgnoreLimitsName), touch: true);
            var max = Rig.Limits.MaxDistance;
            Rig.SetView(new CameraView(Rig.View.Focus, 0f, 40f, max * 0.9f));
            yield return Settle();
            Rig.Zoom(-6f); // scroll back: each notch divides by the scroll step
            yield return Settle();
            Assert.That(Rig.View.Distance, Is.GreaterThan(max + 10f), "the distance grows beyond the maximum");

            Click(HudButton(CameraDebugPanel.IgnoreLimitsName), touch: true);
            yield return Settle();
            Assert.That(Rig.View.Distance, Is.EqualTo(max).Within(0.5f), "it eases back to the maximum");
        }
    }
}
