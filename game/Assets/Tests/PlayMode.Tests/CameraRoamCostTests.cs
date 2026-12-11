#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The cost of roaming (game-camera-free-movement 3.2): the trees drawn and the frame time of a maximum-distance view
    /// over the densest forest at the north map edge and over the summit, against today's maximum-distance view over the
    /// start area. The numbers are logged with the prefix <c>[roam-cost]</c>; a view more than 10 % dearer is logged as a
    /// warning for a follow-up, not a failure (the task adds no limits back).
    /// </summary>
    public sealed class CameraRoamCostTests : MogulUiFixture
    {
        private const int SettleFrames = 20;
        private const int MeasureFrames = 60;

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private struct Cost
        {
            public int Trees;
            public double RebuildMs;
            public float FrameMs;

            public override string ToString() => $"trees {Trees}, rebuild {RebuildMs:0.00} ms, frame {FrameMs:0.00} ms";
        }

        private Cost _last;

        private IEnumerator Measure(CameraRig rig, CameraView view)
        {
            rig.SetView(view);
            for (var i = 0; i < SettleFrames; i++)
            {
                yield return null;
            }

            var total = 0f;
            for (var i = 0; i < MeasureFrames; i++)
            {
                yield return null;
                total += Time.unscaledDeltaTime;
            }

            var trees = Loader.Trees;
            _last = new Cost
            {
                Trees = trees != null ? trees.VisiblePerLod.Sum() : 0,
                RebuildMs = trees != null ? trees.LastRebuildMilliseconds : 0,
                FrameMs = total / MeasureFrames * 1000f,
            };
        }

        private static void Compare(string name, Cost cost, Cost start)
        {
            var trees = start.Trees > 0 ? (float)cost.Trees / start.Trees : 1f;
            var frame = start.FrameMs > 0f ? cost.FrameMs / start.FrameMs : 1f;
            var line = $"[roam-cost] {name}: {cost} (trees ×{trees:0.00}, frame ×{frame:0.00} of the start-area view)";
            if (trees > 1.1f || frame > 1.1f)
            {
                Debug.LogWarning(line + " — more than 10 % dearer: follow-up");
            }
            else
            {
                Debug.Log(line);
            }
        }

        [UnityTest]
        public IEnumerator MaximumDistanceViews_OverTheNorthEdgeAndTheSummit_AgainstTheStartArea()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && CameraRig.Current != null, "Game scene with the camera rig");
            yield return Frames(3);

            var rig = CameraRig.Current;
            var limits = rig.Limits;
            var distance = limits.MaxDistance;
            var pitch = CameraRigMath.BasePitch(distance, limits);
            var map = rig.MapSize;
            var margin = rig.MapEdgeMargin;

            // Today's view: the start area at the maximum distance.
            yield return Measure(rig, new CameraView(rig.Settings.StartView.Focus, 0f, pitch, distance));
            var start = _last;
            Debug.Log($"[roam-cost] start area: {start}");
            Assert.That(start.Trees, Is.GreaterThan(0), "the start-area view draws trees");

            // The densest forest near the north edge: the most trees drawn along it, looking back over the map.
            var north = default(Cost);
            var northAt = float2.zero;
            for (var x = margin; x <= map.x - margin; x += 600f)
            {
                var at = new float2(x, map.y - margin);
                yield return Measure(rig, new CameraView(at, 180f, pitch, distance));
                if (_last.Trees > north.Trees)
                {
                    north = _last;
                    northAt = at;
                }
            }

            Compare($"north edge at {northAt}", north, start);

            // The summit: the highest ground on a 64 m grid.
            var heights = Loader.Heights;
            var summit = new float2(map.x * 0.5f, map.y * 0.5f);
            var top = float.MinValue;
            for (var z = margin; z <= map.y - margin; z += 64f)
            {
                for (var x = margin; x <= map.x - margin; x += 64f)
                {
                    var altitude = heights.AltitudeAt(x, z);
                    if (altitude > top)
                    {
                        top = altitude;
                        summit = new float2(x, z);
                    }
                }
            }

            yield return Measure(rig, new CameraView(summit, 0f, pitch, distance));
            Compare($"summit at {summit} ({top:0} m)", _last, start);
            Assert.That(math.distance(rig.View.Focus, summit), Is.LessThan(1f), "the camera may look at the summit");
        }
    }
}
#endif
