#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The camera and play-area settings assets (navigation task 2.1).</summary>
    public sealed class CameraSettingsTests
    {
        [UnityTest]
        public IEnumerator BothSettingsAssetsLoad_TheStartAreaIsSmall_AndHoldsTheStartView()
        {
            var camera = AssetDatabase.LoadAssetAtPath<CameraSettingsAsset>(CameraSettingsAsset.AssetPath);
            var areas = AssetDatabase.LoadAssetAtPath<PlayAreaSettingsAsset>(PlayAreaSettingsAsset.AssetPath);
            Assert.IsNotNull(camera, CameraSettingsAsset.AssetPath);
            Assert.IsNotNull(areas, PlayAreaSettingsAsset.AssetPath);
            yield return null;

            var definition = areas.ToDefinition();
            var start = definition.Get(definition.StartAreaId);
            Assert.That(start.Area, Is.LessThan(0.25f * MapAltitude.MapSize * MapAltitude.MapSize), "start area under 25 % of the map");
            Assert.That(definition.RevealOrder, Is.Not.Empty, "there is more to reveal");

            var playArea = new PlayArea(definition);
            Assert.IsTrue(playArea.Contains(camera.StartView.Focus), $"start view focus {camera.StartView.Focus} is in the start area");

            var limits = camera.Limits;
            Assert.That(camera.StartView.Distance, Is.InRange(limits.MinDistance, limits.MaxDistance));
            Assert.That(camera.StartView.Pitch, Is.InRange(limits.MinPitch, limits.MaxPitch));
            Assert.That(camera.MapEdgeMargin, Is.EqualTo(100f), "the map-edge margin defaults to 100 m");
            var map = new float2(MapAltitude.MapSize, MapAltitude.MapSize);
            Assert.That(CameraRigMath.ClampToMap(camera.StartView.Focus, map, camera.MapEdgeMargin), Is.EqualTo(camera.StartView.Focus),
                $"start view focus {camera.StartView.Focus} is inside the map-edge margin");
            Assert.IsTrue(playArea.Contains(CameraSettingsAsset.DefaultStartView.Focus), "the default start view lies in the start area");
            Assert.That(limits.MinDistance, Is.LessThan(limits.MaxDistance));
            Assert.That(definition.Areas.Select(a => a.Id), Is.Unique);
        }

        [Test]
        public void TheSettingsHaveNoStartBounds_AndAMapEdgeMarginOf100m()
        {
            var type = typeof(CameraSettingsAsset);
            Assert.That(type.GetField("StartBounds"), Is.Null, "the start bounds are gone (game-camera-free-movement)");
            var fresh = UnityEngine.ScriptableObject.CreateInstance<CameraSettingsAsset>();
            try
            {
                Assert.That(fresh.MapEdgeMargin, Is.EqualTo(100f));
                var map = new float2(MapAltitude.MapSize, MapAltitude.MapSize);
                Assert.That(CameraRigMath.ClampToMap(fresh.StartView.Focus, map, fresh.MapEdgeMargin), Is.EqualTo(fresh.StartView.Focus));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fresh);
            }
        }
    }
}
#endif
