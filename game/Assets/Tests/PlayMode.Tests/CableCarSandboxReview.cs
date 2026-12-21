#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Session;
using Mogul.Tools.Dev;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Cable car task 6.2 in CableCarSandbox.unity: one line per type (a Cable car 150 to the summit, a Cable car 100,
    /// a Cable car 80 with no towers); the cabins shuttle, pass halfway, dwell with their doors open and swing on
    /// arrival, as the views show; the dev panel works by touch. Writes review renders to
    /// art/blender/lifts/cablecar/sandbox_*.png.
    /// </summary>
    public sealed class CableCarSandboxReview : MogulUiFixture
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/CableCarSandbox.unity";

        private static readonly string ArtFolder = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "cablecar");

        [UnityTearDown]
        public IEnumerator Leave() => LeaveToEmptyScene();

        private static CableCarSandbox Sandbox => Object.FindAnyObjectByType<CableCarSandbox>();

        private static DevFreeCamera FreeCamera => Object.FindAnyObjectByType<DevFreeCamera>();

        private static Vector3 World(float2 at, float altitude) => new Vector3(at.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(altitude), at.y);

        private static IEnumerator LookAt(Vector3 focus, float distance, float yaw, float pitch)
        {
            var camera = FreeCamera;
            camera.Focus = focus;
            camera.Distance = distance;
            camera.Yaw = yaw;
            camera.Pitch = pitch;
            camera.Apply();
            yield return null;
        }

        private static void Capture(string file)
        {
            var camera = Camera.main;
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            Object.FindAnyObjectByType<BaseMapLoader>().Trees.Submit(camera);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = previous;
            Directory.CreateDirectory(ArtFolder);
            File.WriteAllBytes(Path.Combine(ArtFolder, file), texture.EncodeToPNG());
            Object.Destroy(texture);
            Object.Destroy(target);
        }

        private static void Run(CableCar car, double seconds)
        {
            for (var t = 0.0; t < seconds - 1e-9; t += 1.0 / 30.0)
            {
                CableCarSystem.Step(car, 1.0 / 30.0);
            }
        }

        [UnityTest]
        public IEnumerator ThreeCableCars_ShuttlePassHalfwayDwellAndSwing()
        {
            Boot();
            yield return LoadMainMenu();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => Sandbox != null && Sandbox.IsBuilt && Sandbox.Panel != null && FreeCamera != null, "the cable car sandbox");
            yield return null;

            var sandbox = Sandbox;
            var session = SimulationRunner.Current.Session;
            Assert.AreEqual(3, sandbox.Cars.Count);
            Assert.AreEqual(3, session.Lifts.CableCars.Count, "registered with the session");
            CollectionAssert.AreEquivalent(CableCarCatalogue.All.Select(t => t.Id).ToArray(), sandbox.Cars.Select(c => c.Type.Id).ToArray(), "one line per type");
            Assert.IsTrue(sandbox.Cars.Any(c => c.Line.Towers.Count == 0), "one with no towers");
            Assert.IsTrue(sandbox.Cars.Any(c => c.Line.Towers.Count == 3), "one with three towers");
            Assert.IsTrue(sandbox.Cars.Any(c => c.Figures.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base)), "one to the summit");

            // The overview and a close look at the summit line's top station.
            var summit = sandbox.Cars.First(c => c.Figures.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base));
            var middle = math.lerp(summit.Line.Base, summit.Line.Top, 0.5f);
            yield return LookAt(World(middle, summit.Path.RopeAt(summit.Line.HorizontalLength * 0.5f) - 200f), 2600f, summit.Line.Frame.YawDegrees + 70f, 22f);
            Capture("sandbox_overview.png");
            yield return LookAt(World(summit.Line.Top, summit.Path.TopGroundAltitude), 90f, summit.Line.Frame.YawDegrees + 140f, 20f);
            Capture("sandbox_top_station.png");
            yield return LookAt(World(summit.Line.Base, summit.Path.BaseGroundAltitude), 90f, summit.Line.Frame.YawDegrees + 200f, 18f);
            Capture("sandbox_base_station.png");

            // From here the test drives the cabins itself.
            session.Speed.Select(GameSpeed.Paused);
            foreach (var car in sandbox.Cars)
            {
                var view = sandbox.Views.First(v => v.Car == car);
                var travel = new CableCarProfile(car.Length, car.TargetSpeed, car.Type.Acceleration).TravelTime;

                // Wait until the next departure, then dwell is over: both cabins at the platforms with their doors open first.
                while (car.State.Phase != CableCarPhase.Dwell)
                {
                    Run(car, 1.0);
                }

                view.Refresh();
                Assert.IsTrue(view.CabinsOpen[0].activeSelf && view.CabinsOpen[1].activeSelf, $"{car.Type.DisplayName}: doors open while dwelling");
                Assert.IsTrue(car.CabinDistance(0) < 1e-3 || car.CabinDistance(0) > car.Length - 1e-3, "cabin A at a platform");
                Assert.AreEqual(car.Length, car.CabinDistance(0) + car.CabinDistance(1), 1e-3, "one cabin at each end");
                var startA = car.CabinDistance(0);
                while (car.State.Phase == CableCarPhase.Dwell)
                {
                    Run(car, 1.0 / 30.0);
                }

                // Halfway: the cabins pass each other.
                Run(car, travel * 0.5);
                view.Refresh();
                Assert.AreEqual(car.Length * 0.5, car.CabinDistance(0), car.Length * 0.02, $"{car.Type.DisplayName}: halfway");
                Assert.AreEqual(car.CabinDistance(0), car.CabinDistance(1), car.Length * 0.04, "the cabins pass halfway");
                Assert.IsTrue(view.CabinsClosed[0].activeSelf, "doors closed while moving");
                if (car == summit)
                {
                    var a = view.CabinPivots[0].position;
                    var side = Quaternion.Euler(0f, summit.Line.Frame.YawDegrees + 90f, 0f) * Vector3.forward;
                    var cam = Camera.main.transform;
                    cam.position = a + side * 45f + Vector3.up * 6f; // beside the cabins in the air (the free camera keeps its focus on the ground)
                    cam.LookAt(a + Vector3.down * 3f - side * 6f);
                    Capture("sandbox_passing.png");
                }

                // Arrival: the cabins swap ends and swing, then settle within 10 s.
                while (car.State.Phase == CableCarPhase.Travel)
                {
                    Run(car, 1.0 / 30.0);
                }

                Assert.AreEqual(car.Length - startA, car.CabinDistance(0), 1e-3, $"{car.Type.DisplayName}: shuttled to the other end");
                var swing = math.max(math.abs(car.Swing[0]), math.abs(car.Swing[1]));
                Assert.Greater(swing, math.radians(0.05f), "the cabins swing on arrival");
                Assert.LessOrEqual(swing, CableCar.MaxSwing + 1e-6f);
                view.Refresh();
                Assert.IsTrue(view.CabinsOpen[0].activeSelf, "doors open again");
                Run(car, 10.0);
                Assert.Less(math.max(math.abs(car.Swing[0]), math.abs(car.Swing[1])), swing * 0.5f, "the swing settles");
            }

            // The dev panel by touch.
            var panel = sandbox.Panel;
            Click(panel.Q<Button>(CableCarSandbox.StopName), touch: true);
            Assert.IsFalse(sandbox.SelectedCar.State.Running);
            Click(panel.Q<Button>(CableCarSandbox.StartName), touch: true);
            Assert.IsTrue(sandbox.SelectedCar.State.Running);
            var speed = sandbox.SelectedCar.TargetSpeed;
            Click(panel.Q<Button>(CableCarSandbox.SlowerName), touch: true);
            Assert.AreEqual(speed - CableCarSandbox.SpeedStep, sandbox.SelectedCar.TargetSpeed, 1e-3f);
            Click(panel.Q<Button>(CableCarSandbox.LiftName), touch: true);
            Assert.AreEqual(1, sandbox.Selected);
        }
    }
}
#endif
