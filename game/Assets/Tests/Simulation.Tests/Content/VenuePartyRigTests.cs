using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>The slopeside party show (game-play-food-drink-catalogue-expansion task 7.3), on a fixed clock.</summary>
    public sealed class VenuePartyRigTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("Party rig tests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static VenuePrefabSet Set => AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(VenuePrefabBuilder.PrefabSetPath);

        [Test]
        public void TheShow_IsOnAt1700WhenConnected_AndOffAtNoonOrUnconnected()
        {
            foreach (var id in new[] { VenueCatalogue.PartyAlmId, VenueCatalogue.SnowLoungeId })
            {
                var design = VenueCatalogue.Get(id);
                Assert.IsTrue(VenuePartyRig.IsOn(design, 17.0, true), id);
                Assert.IsFalse(VenuePartyRig.IsOn(design, 12.0, true), id + " at noon");
                Assert.IsFalse(VenuePartyRig.IsOn(design, 17.0, false), id + " unconnected");
                Assert.IsFalse(VenuePartyRig.IsOn(design, 19.0, true), id + " after 19:00");
            }

            Assert.IsFalse(VenuePartyRig.IsOn(VenueCatalogue.Get(VenueCatalogue.PizzeriaId), 17.0, true), "valley venues have no show");
        }

        [Test]
        public void SetParty_ShowsTheRigAndGlow_WithoutRealTimeLights_AndHidesThemAgain()
        {
            var view = VenueViews.Create(_root.transform, VenueCatalogue.PartyAlmId, Set);
            Assert.IsNull(view.PartyRig, "built on first use");
            view.SetParty(true);
            Assert.IsTrue(view.PartyRig.activeSelf);
            Assert.IsTrue(view.PartyGlow.activeSelf);
            Assert.AreEqual("Mogul/PartyLights", view.PartyRig.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
            Assert.AreEqual("Mogul/PartyGlow", view.PartyGlow.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
            Assert.IsEmpty(view.GetComponentsInChildren<Light>(true), "no real-time lights");
            Assert.IsEmpty(view.PartyRig.GetComponents<MonoBehaviour>(), "no per-venue scripts on the rig");

            view.SetParty(false);
            Assert.IsFalse(view.PartyRig.activeSelf);
            Assert.IsFalse(view.PartyGlow.activeSelf);
        }

        [Test]
        public void TheGlow_IsOnTheDistantLevel_AndTheRigOnTheNearLevels()
        {
            var view = VenueViews.Create(_root.transform, VenueCatalogue.SnowLoungeId, Set);
            view.SetParty(true);
            var lods = view.GetComponent<LODGroup>().GetLODs();
            var glow = view.PartyGlow.GetComponent<Renderer>();
            var rig = view.PartyRig.GetComponent<Renderer>();
            Assert.Contains(glow, lods[lods.Length - 1].renderers);
            Assert.IsFalse(lods.Take(lods.Length - 1).Any(l => l.renderers.Contains(glow)));
            Assert.Contains(rig, lods[0].renderers);
            Assert.IsFalse(lods[lods.Length - 1].renderers.Contains(rig));
        }

        [Test]
        public void ValleyVenues_NeverShowAParty()
        {
            var view = VenueViews.Create(_root.transform, VenueCatalogue.VillagePubId, Set);
            view.SetParty(true);
            Assert.IsFalse(view.IsPartyOn);
            Assert.IsNull(view.PartyRig);
        }

        [Test]
        public void TheRigMesh_HasLampsAndADjFigure()
        {
            foreach (var id in new[] { VenueCatalogue.PartyAlmId, VenueCatalogue.SnowLoungeId })
            {
                var mesh = VenuePartyRig.RigMesh(VenueCatalogue.Get(id));
                var uv = new System.Collections.Generic.List<Vector2>();
                mesh.GetUVs(0, uv);
                Assert.Greater(uv.Count(u => u.x == 0f), 8 * 24 - 1, id + ": at least 8 lamps");
                Assert.Greater(uv.Count(u => u.x == 1f), 0, id + ": a DJ");
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
