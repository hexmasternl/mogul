#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// camera-navigation "No empty space at the edge" (game-camera-free-movement 4.2): with the focus at each map corner,
    /// at the maximum distance and the minimum pitch, looking outward, every screen point below the horizon shows the
    /// terrain or the land around the map. "Below the horizon" is a ray that meets the valley floor's level within
    /// <see cref="GroundDisc"/> of the map centre, inside the backdrop ring (ridges up to about 9.8 km out); each such
    /// ray must hit a terrain tile or the backdrop mesh.
    /// </summary>
    public sealed class CameraMapCornerViewTests : MogulUiFixture
    {
        private const float GroundDisc = 9000f;
        private const int GridX = 16;
        private const int GridY = 12;

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        [UnityTest]
        public IEnumerator EveryCornerView_ShowsLandBelowTheHorizon()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && CameraRig.Current != null, "Game scene with the camera rig");
            yield return Frames(3);

            var loader = Loader;
            Assert.That(loader.Backdrop, Is.Not.Null, "the map has a backdrop");
            var collider = loader.Backdrop.AddComponent<MeshCollider>();
            collider.sharedMesh = loader.Backdrop.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();

            var rig = CameraRig.Current;
            var limits = rig.Limits;
            var map = rig.MapSize;
            var m = rig.MapEdgeMargin;
            var floorY = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor);
            var centre = new Vector2(map.x * 0.5f, map.y * 0.5f);
            var corners = new[]
            {
                (name: "south-west", at: new float2(m, m), heading: 225f),
                (name: "south-east", at: new float2(map.x - m, m), heading: 135f),
                (name: "north-east", at: new float2(map.x - m, map.y - m), heading: 45f),
                (name: "north-west", at: new float2(m, map.y - m), heading: 315f),
            };

            var misses = new List<string>();
            var shot = false;
            foreach (var corner in corners)
            {
                rig.SetView(new CameraView(corner.at, corner.heading, limits.MinPitch, limits.MaxDistance));
                yield return Frames(3);
                Assert.That(math.distance(rig.View.Focus, corner.at), Is.LessThan(0.5f), $"{corner.name}: the focus is at the corner");

                var camera = Camera.main;
                var tested = 0;
                for (var j = 0; j < GridY; j++)
                {
                    for (var i = 0; i < GridX; i++)
                    {
                        var screen = new Vector3((i + 0.5f) / GridX * camera.pixelWidth, (j + 0.5f) / GridY * camera.pixelHeight, 0f);
                        var ray = camera.ScreenPointToRay(screen);
                        if (ray.direction.y >= -1e-4f)
                        {
                            continue; // at or above the horizon
                        }

                        var t = (ray.origin.y - floorY) / -ray.direction.y;
                        var floor = ray.origin + ray.direction * t;
                        if (Vector2.Distance(new Vector2(floor.x, floor.z), centre) > GroundDisc)
                        {
                            continue; // beyond the land around the map: the horizon
                        }

                        tested++;
                        if (!Physics.Raycast(ray, 20000f)) // terrain tiles, the backdrop or anything standing on them
                        {
                            misses.Add($"{corner.name} ({screen.x:0}, {screen.y:0})");
                        }
                    }
                }

                Assert.That(tested, Is.GreaterThan(GridX * GridY / 4), $"{corner.name}: most of the screen is below the horizon");
                if (!shot && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    ScreenCapture.CaptureScreenshot("Temp/camera-map-corner-" + corner.name + ".png");
                    shot = true;
                }
            }

            Object.Destroy(collider);
            Assert.That(misses, Is.Empty, "screen points below the horizon that show no land: " + string.Join(", ", misses));
        }
    }
}
#endif
