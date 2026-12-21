using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The apartment build preview (game-play-build-appartments task 3.2).</summary>
    public sealed partial class ApartmentPresenterTests
    {
        [UnityTest]
        public IEnumerator Preview_ChangesNothing_AndIsTintedWhenInvalid()
        {
            yield return NewGame();
            var design = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            var marker = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(TowPrefabSetPath).Marker;
            var holder = new GameObject("Preview holder");
            var preview = ApartmentPreview.Create(holder.transform, Prefabs, design.Id, marker);
            var views = ApartmentView.All.Count;
            Session.InPlayArea = _ => true; // the regenerated map has no forest on a valid apartment spot inside the start area
            var forest = FindSpot(Session, design, 0f, r => r.IsValid && r.Trees.Length >= 2);
            var steep = FindSpot(Session, design, 0f, r => r.Issue == PlacementIssue.TooSteep);

            var check = Session.CheckApartment(design, forest, 0f);
            preview.Show(check, forest, 0f, Session.Field, Session.Profile, Session.Trees);
            yield return null;
            Assert.IsTrue(preview.IsValid);
            Assert.IsFalse(preview.IsTinted, "a valid preview shows its own colours");
            Assert.AreEqual(check.Trees.Length, preview.MarkedTrees);
            Assert.AreEqual(check.Trees.Length, preview.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "Removed tree"));
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(check.FloorAltitude), preview.View.transform.position.y, 1e-3f);

            preview.Show(Session.CheckApartment(design, steep, 0f), steep, 0f, Session.Field, Session.Profile, Session.Trees);
            yield return null;
            Assert.IsFalse(preview.IsValid);
            Assert.IsTrue(preview.IsTinted, "an invalid preview is tinted");
            Assert.AreEqual(0, preview.MarkedTrees, "trees are marked only while valid");

            Assert.AreEqual(views, ApartmentView.All.Count, "the preview is not an apartment");
            Assert.IsTrue(preview.View.IsPreview);
            Assert.IsEmpty(Session.RemovedTrees, "a preview removes no tree");
            Assert.AreEqual(0, Session.Apartments.Count);
            Assert.IsTrue(preview.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), "colliders are off");

            preview.Dispose();
            Object.Destroy(holder);
        }
    }
}
