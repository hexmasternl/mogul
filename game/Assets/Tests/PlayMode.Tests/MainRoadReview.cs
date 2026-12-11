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

        /// <summary>Renders from a temporary copy of the main camera at <paramref name="position"/>, looking at <paramref name="target"/>.</summary>
        private static void Capture(string file, Vector3 position, Vector3 target)
        {
            var go = Object.Instantiate(Camera.main.gameObject);
            foreach (var behaviour in go.GetComponents<MonoBehaviour>())
            {
                behaviour.enabled = false;
            }

            go.transform.position = position;
            go.transform.LookAt(target);
            var camera = go.GetComponent<Camera>();
            camera.tag = "Untagged";
            Capture(file, camera);
            Object.Destroy(go);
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
            var ground = MapAltitude.ToWorldY(session.Field.AltitudeAt(road.x, road.y));
            yield return Frames(5);
            var focus = new Vector3(road.x, ground, road.y);
            var far = new Vector3(road.x - 60f, ground + 70f, road.y - 160f);
            var near = new Vector3(road.x - 15f, ground + 18f, road.y - 35f);
            Capture("main-road-start-area-day.png", far, focus);
            yield return Frames(5);
            Capture("main-road-close-day.png", near, focus);

            session.Calendar.Set(VisitorSystem.At(day, 22.0));
            yield return Frames(10);
            Capture("main-road-start-area-night.png", far, focus);
            Capture("main-road-close-night.png", near, focus);
        }
    }
}
#endif
