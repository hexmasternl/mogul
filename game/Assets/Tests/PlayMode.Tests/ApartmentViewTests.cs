using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>ApartmentView (apartment task 5.1): snow levels by shared material and cap, and poles on a slope.</summary>
    public sealed class ApartmentViewTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        private (ApartmentView View, Material[] Roofs, Renderer[] Renderers, GameObject Cap) Make(string id = "apartment.medium.regular")
        {
            var shader = Shader.Find("Mogul/SnowLit");
            var roofs = Enumerable.Range(0, 4).Select(i => Track(new Material(shader) { name = $"Roof{i}" })).ToArray();
            var palette = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Palette" });
            var root = Track(new GameObject("Apartment"));
            root.SetActive(false);
            var renderers = new Renderer[2];
            for (var i = 0; i < 2; i++)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(root.transform, false);
                renderers[i] = body.GetComponent<Renderer>();
                renderers[i].sharedMaterials = new[] { palette, roofs[2] };
            }

            var cap = new GameObject("SnowCap_Heavy");
            cap.transform.SetParent(root.transform, false);
            var poles = new GameObject("Poles").transform;
            poles.SetParent(root.transform, false);
            var view = root.AddComponent<ApartmentView>();
            view.Configure(id, roofs, renderers, 1, cap, poles, palette);
            root.SetActive(true);
            return (view, roofs, renderers, cap);
        }

        [UnityTest]
        public IEnumerator EachLevel_SwapsTheSharedRoofMaterial_AndTheCap_WithoutInstances()
        {
            var (view, roofs, renderers, cap) = Make();
            yield return null;
            var before = Resources.FindObjectsOfTypeAll<Material>().Length;

            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                view.SetSnowLevelOverride(level);
                Assert.AreEqual(level, view.SnowLevel);
                foreach (var r in renderers)
                {
                    Assert.AreSame(roofs[(int)level], r.sharedMaterials[1], $"{level} roof material");
                }

                Assert.AreEqual(level == BuildingSnowLevel.Heavy, cap.activeSelf, $"{level} cap");
            }

            Assert.AreEqual(before, Resources.FindObjectsOfTypeAll<Material>().Length, "no material instances");
        }

        [UnityTest]
        public IEnumerator Override_HoldsAgainstTheDepthLevel()
        {
            var (view, _, _, cap) = Make();
            yield return null;
            view.SetSnowLevelOverride(BuildingSnowLevel.None);
            view.SetSnowLevel(BuildingSnowLevel.Heavy);
            Assert.AreEqual(BuildingSnowLevel.None, view.SnowLevel);
            Assert.IsFalse(cap.activeSelf);
            view.SetSnowLevelOverride(null);
            Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel);
            Assert.IsTrue(cap.activeSelf);
        }

        [UnityTest]
        public IEnumerator Place_OnEightDegrees_BuildsPolesDownIntoTheTerrain()
        {
            var (view, _, _, _) = Make();
            const int size = 81;
            var t = math.tan(math.radians(8f));
            var field = new HeightField(size, size, 1f);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    field[x, z] = 1400f + (x - 40f) * t;
                }
            }

            var result = view.Place(field, Mogul.Simulation.Terrain.MapProfile.Base, new float2(40f, 40f), 25f);
            yield return null;
            Assert.IsTrue(result.IsValid, result.Issue.ToString());
            var expected = result.Poles.Count(p => !p.Hidden);
            Assert.Greater(expected, 0);
            var posts = view.Poles.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Post").ToArray();
            Assert.AreEqual(expected, posts.Length);
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.FloorAltitude), view.transform.position.y, 1e-3f);
            foreach (var post in posts)
            {
                var top = post.transform.position;
                var foot = post.transform.TransformPoint(new Vector3(0f, -1f, 0f));
                Assert.AreEqual(view.transform.position.y, top.y, 1e-3f, "posts hang from the floor");
                var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(foot.x, foot.z));
                Assert.LessOrEqual(foot.y, ground + 1e-3f, "the foot is at or below the terrain");
            }
        }

        private static PoleSpec Pole(float x, float z, float floorAboveGround) =>
            new PoleSpec(new float2(x, z), new float2(x, z), 0f, floorAboveGround + ApartmentPlacement.PoleEmbedM, false);

        [Test]
        public void BankVisible_HidesOnlyTheSideStandingOnTallPoles()
        {
            // An 8 x 10 m footprint on a slope falling to +Z: the front (+Z) poles hold the floor 1.2 m up, the back
            // poles 0.3 m (game-art-detail-apartments task 4.2: banks go where the floor is more than 0.5 m up).
            var footprint = new float2(8f, 10f);
            var poles = new[]
            {
                Pole(-4f, 5f, 1.2f), Pole(4f, 5f, 1.2f), Pole(-4f, 0f, 0.7f), Pole(4f, 0f, 0.7f),
                Pole(-4f, -5f, 0.3f), Pole(4f, -5f, 0.3f),
            };

            Assert.IsFalse(ApartmentView.BankVisible(new float2(0f, 5.4f), footprint, poles), "front bank over tall poles");
            Assert.IsTrue(ApartmentView.BankVisible(new float2(0f, -5.4f), footprint, poles), "back bank on low poles");
            Assert.IsFalse(ApartmentView.BankVisible(new float2(4.4f, 0f), footprint, poles), "side bank: its front end is on tall poles");
            Assert.IsTrue(ApartmentView.BankVisible(new float2(0f, 5.4f), footprint, null), "on flat ground every bank stays");
            Assert.IsTrue(ApartmentView.BankVisible(new float2(0f, 5.4f), footprint, new[] { Pole(-4f, 5f, 0.5f) }), "0.5 m is not above the limit");
        }
    }
}
