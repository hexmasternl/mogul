using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Built apartments and the build preview in the Game scene (game-play-build-appartments tasks 3.1–3.2).</summary>
    public sealed partial class ApartmentPresenterTests : MogulUiFixture
    {
        public const string PrefabSetPath = "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset";
        public const string TowPrefabSetPath = "Assets/Mogul/Content/Prefabs/Lifts/Tow/TowLiftPrefabSet.asset";

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSession Session => SimulationRunner.Current.Session;

        private static ApartmentPrefabSet Prefabs => AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(PrefabSetPath);

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Object.FindAnyObjectByType<GameSceneController>() != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null, "Game scene");
            yield return null;
        }

        private static ApartmentPresenter Presenter()
        {
            var presenter = Object.FindAnyObjectByType<ApartmentPresenter>();
            if (presenter == null)
            {
                presenter = new GameObject("Apartments").AddComponent<ApartmentPresenter>();
                presenter.Prefabs = Prefabs;
                presenter.Runner = SimulationRunner.Current;
            }

            presenter.Attach();
            return presenter;
        }

        /// <summary>The first spot on a coarse grid where the check gives what <paramref name="wanted"/> asks for.</summary>
        internal static float2 FindSpot(GameSession session, ApartmentDesign design, float yaw, System.Func<ApartmentPlacementResult, bool> wanted)
        {
            var seen = new System.Collections.Generic.Dictionary<string, int>();
            var mostTrees = 0;
            for (var z = 150f; z < MapAltitude.MapSize - 150f; z += 23f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 23f)
                {
                    var p = new float2(x, z);
                    var check = session.CheckApartment(design, p, yaw);
                    if (wanted(check))
                    {
                        return p;
                    }

                    var key = check.Issue.ToString();
                    seen[key] = seen.TryGetValue(key, out var n) ? n + 1 : 1;
                    if (check.IsValid)
                    {
                        mostTrees = System.Math.Max(mostTrees, check.Trees.Length);
                    }
                }
            }

            Assert.Fail("no such spot on the base map; seen " + string.Join(", ", seen.Select(kv => kv.Key + " " + kv.Value)) +
                        "; most trees on a valid spot " + mostTrees);
            return default;
        }

        [UnityTest]
        public IEnumerator BuildingThroughTheSession_PutsTheApartmentOnItsFloorAndPoles()
        {
            yield return NewGame();
            var presenter = Presenter();
            var design = ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious);
            var spot = FindSpot(Session, design, 20f, r => r.IsValid && r.Poles.Any(p => !p.Hidden));
            var before = presenter.Views.Count;
            Session.BalanceTaler = 10_000_000; // a Large Luxurious apartment costs more than the starting balance (game-play-economy)
            Session.DebugInvent("research.hospitality.luxury-apartments"); // and needs research (game-research-tree)

            var result = new BuildApartmentCommand(design.Id, spot, 20f).Execute(Session);
            yield return null;

            Assert.IsTrue(result.Built);
            Assert.AreEqual(before + 1, presenter.Views.Count);
            var view = presenter.Views[presenter.Views.Count - 1];
            Assert.AreEqual(design.Id, view.DesignId);
            Assert.IsFalse(view.IsPreview);
            CollectionAssert.Contains(ApartmentView.All.ToList(), view, "a built apartment gets snow");
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.Placement.FloorAltitude), view.transform.position.y, 1e-3f);
            Assert.AreEqual(spot.x, view.transform.position.x, 1e-3f);
            Assert.AreEqual(spot.y, view.transform.position.z, 1e-3f);
            Assert.AreEqual(20f, view.transform.eulerAngles.y, 1e-2f);

            var field = Session.Field;
            var posts = view.Poles.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Post").ToArray();
            Assert.AreEqual(result.Placement.Poles.Count(p => !p.Hidden), posts.Length);
            foreach (var post in posts)
            {
                var foot = post.transform.TransformPoint(new Vector3(0f, -1f, 0f));
                Assert.LessOrEqual(foot.y, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(foot.x, foot.z)) + 1e-3f, "the poles reach the ground");
            }
        }
    }
}
