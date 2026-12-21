using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Tests.Content
{
    /// <summary>The apartment review scene (apartment task 6.1): 8 designs × 4 levels, poles on the ground, one invalid example.</summary>
    public sealed class ApartmentGalleryTests
    {
        private Scene _scene;

        [OneTimeSetUp]
        public void Open() => _scene = EditorSceneManager.OpenScene(ApartmentGallery.ScenePath, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.CloseScene(_scene, true);

        private ApartmentView[] Views => _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ApartmentView>(true)).ToArray();

        [Test]
        public void Gallery_ShowsEveryDesignAtEveryLevel()
        {
            var placed = Views.Where(v => v.name != "Invalid placement").ToArray();
            Assert.AreEqual(32, placed.Length);
            foreach (var design in ApartmentCatalogue.All)
            {
                var levels = placed.Where(v => v.DesignId == design.Id).Select(v => v.SnowLevelOverride).OrderBy(l => l).ToArray();
                CollectionAssert.AreEqual(new BuildingSnowLevel?[]
                {
                    BuildingSnowLevel.None, BuildingSnowLevel.Light, BuildingSnowLevel.Moderate, BuildingSnowLevel.Heavy,
                }, levels, design.Id);
            }
        }

        [Test]
        public void EveryPole_MeetsTheGround()
        {
            var field = ApartmentGallery.Field();
            var poles = 0;
            foreach (var view in Views)
            {
                foreach (var post in view.Poles.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Post"))
                {
                    poles++;
                    var foot = post.transform.TransformPoint(new Vector3(0f, -1f, 0f));
                    var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(foot.x, foot.z));
                    Assert.LessOrEqual(foot.y, ground + 1e-3f, $"{view.name}: a pole ends above the ground");
                    Assert.Greater(foot.y, ground - 1f, $"{view.name}: a pole is buried more than 1 m");
                }
            }

            Assert.Greater(poles, 32, "the apartments stand on poles");
        }

        [Test]
        public void TheInvalidExample_IsTooSteep_AndLabelled()
        {
            var invalid = Views.Single(v => v.name == "Invalid placement");
            var result = ApartmentPlacement.Evaluate(ApartmentGallery.Field(), invalid.Design, ApartmentGallery.InvalidSlot, ApartmentGallery.Yaw);
            Assert.AreEqual(PlacementIssue.TooSteep, result.Issue);
            var label = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TextMesh>(true))
                .Single(t => t.text.StartsWith("Can't build here"));
            StringAssert.Contains(ApartmentGallery.Reason(PlacementIssue.TooSteep), label.text);
        }

        [Test]
        public void EveryGalleryPlacement_IsValid()
        {
            var field = ApartmentGallery.Field();
            for (var i = 0; i < ApartmentCatalogue.All.Count; i++)
            {
                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    var result = ApartmentPlacement.Evaluate(field, ApartmentCatalogue.All[i], ApartmentGallery.Slot(i, level), ApartmentGallery.Yaw);
                    Assert.IsTrue(result.IsValid, $"{ApartmentCatalogue.All[i].Id} at {level}: {result.Issue}");
                }
            }

            Assert.AreEqual(new float2(30f, 30f), ApartmentGallery.InvalidSlot);
        }
    }
}
