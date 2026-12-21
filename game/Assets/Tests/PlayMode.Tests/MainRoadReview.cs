#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// game-play-main-road-cars task 4.1 by eye: a new game on the snowy base map, the default camera, and the camera on the
    /// main road in the start area, at noon and at night. Writes renders to Builds/Review/main-road-*.png.
    /// </summary>
    public sealed class MainRoadReview : MogulUiFixture
    {
        private static readonly string Folder = Path.Combine(Application.dataPath, "..", "..", "Builds", "Review");

        [UnityTearDown]
        public IEnumerator Leave() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static void Capture(string file) => Capture(file, Camera.main);

        /// <summary>
        /// Renders from a temporary copy of the main camera at <paramref name="position"/>, looking at <paramref name="target"/>,
        /// during normal frames so instanced draws (cars, edge posts) are included.
        /// </summary>
        private static IEnumerator Capture(string file, Vector3 position, Vector3 target)
        {
            var go = Object.Instantiate(Camera.main.gameObject);
            foreach (var behaviour in go.GetComponents<MonoBehaviour>())
            {
                behaviour.enabled = false;
            }

            go.tag = "Untagged";
            go.transform.position = position;
            go.transform.LookAt(target);
            var camera = go.GetComponent<Camera>();
            var texture = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = texture;
            for (var i = 0; i < 3; i++)
            {
                Loader.Trees.Submit(camera);
                yield return null;
            }

            RenderTexture.active = texture;
            var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            pixels.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, file), pixels.EncodeToPNG());
            Object.Destroy(pixels);
            Object.Destroy(go);
            Object.Destroy(texture);
        }

        private static void Capture(string file, Camera camera)
        {
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            Loader.Trees.Submit(camera);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = previous;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, file), texture.EncodeToPNG());
            Object.Destroy(texture);
            Object.Destroy(target);
        }

        private static IEnumerator Frames(int n)
        {
            for (var i = 0; i < n; i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        [Explicit("Writes review renders of the main road to Builds/Review")]
        public IEnumerator TheMainRoad_IsVisibleOnSnow_ByDayAndByNight()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded, "Game scene");
            yield return Frames(10);
            var runner = SimulationRunner.Current;
            runner.GameSpeed = 0f;
            var session = runner.Session;
            Assert.Greater(session.SnowDepths.ValleyCm, 0f, "a snowy map");
            var day = VisitorSystem.DayOf(session.Calendar.GameSeconds);

            session.Calendar.Set(VisitorSystem.At(day, 12.0));
            yield return Frames(5);
            Capture("main-road-default-day.png");

            // The camera placed by hand, south of the road looking north towards it and the mountain.
            var road = session.MainRoadPointNear(session.StartAreaCentre());
            var ground = session.Profile.ToWorldY(session.Field.AltitudeAt(road.x, road.y));
            yield return Frames(5);
            var focus = new Vector3(road.x, ground, road.y);
            var far = new Vector3(road.x - 60f, ground + 70f, road.y - 160f);
            var near = new Vector3(road.x - 15f, ground + 18f, road.y - 35f);
            yield return Capture("main-road-start-area-day.png", far, focus);
            yield return Frames(5);
            yield return Capture("main-road-close-day.png", near, focus);

            // Task 4.2: a busy morning, a lot by the road with small and large cars in several colours, and cars on the road.
            var lot = new BuildParkingLotCommand(road + new Unity.Mathematics.float2(0f, -45f), 0f).Execute(session).Lot;
            Assert.IsNotNull(lot, "a lot south of the main road");
            for (var i = 0; i < 18; i++)
            {
                var model = (Mogul.Simulation.Infrastructure.CarModel)(i % 3);
                session.Cars.Restore(session.Roads, lot, 9000 + i, i, Mogul.Simulation.Infrastructure.CarState.Parked, 1e6f, model, (i * 3) % 8, 0, 1); // parked: at the end of the route in
            }

            var main = session.Roads.MainRoad;
            var along = Mogul.Simulation.Infrastructure.RoadNetwork.LengthOf(main.Points);
            var roadAlong = 0f;
            for (var s = 0f; s <= along; s += 2f)
            {
                if (Unity.Mathematics.math.distance(Mogul.Simulation.Infrastructure.RoadNetwork.PointAlong(main.Points, s), road) <
                    Unity.Mathematics.math.distance(Mogul.Simulation.Infrastructure.RoadNetwork.PointAlong(main.Points, roadAlong), road))
                {
                    roadAlong = s;
                }
            }

            for (var i = 0; i < 4; i++)
            {
                session.Cars.Restore(session.Roads, null, 9100 + i, 0, Mogul.Simulation.Infrastructure.CarState.DrivingThrough,
                    i % 2 == 0 ? roadAlong - 40f + i * 22f : along - (roadAlong - 40f + i * 22f), (Mogul.Simulation.Infrastructure.CarModel)(i % 3), (i * 5 + 1) % 8, i % 2, i % 2);
            }

            yield return Frames(3);
            var lotCentre = new Vector3(lot.Centre.x, ground, lot.Centre.y);
            yield return Capture("main-road-cars-day.png", lotCentre + new Vector3(-25f, 30f, -45f), (lotCentre + focus) * 0.5f);
            Assert.GreaterOrEqual(session.Cars.Cars.Count, 22);

            session.Calendar.Set(VisitorSystem.At(day, 22.0));
            yield return Frames(10);
            yield return Capture("main-road-start-area-night.png", far, focus);
            yield return Capture("main-road-close-night.png", near, focus);
        }
    }
}
#endif
