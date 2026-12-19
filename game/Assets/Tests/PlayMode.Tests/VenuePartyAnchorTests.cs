#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The party rig on the model's anchors (game-art-detail-food-and-drink 5.3): at 17:00 the DJ stands on the
    /// PartyAnchor_DJ (on the stage or behind the booth) and every lamp on its PartyAnchor_Lamp_* (truss, gantry or light
    /// posts) and the slopeside string-light runs carry party bulbs. Partygoer spots: EditMode VenuePartyAreaTests.
    /// </summary>
    public sealed class VenuePartyAnchorTests
    {
        private const string SetPath = "Assets/Mogul/Content/Prefabs/Buildings/FoodAndDrink/VenuePrefabSet.asset";
        private readonly List<GameObject> _owned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _owned)
            {
                Object.Destroy(go);
            }

            _owned.Clear();
        }

        private VenueView Spawn(string id)
        {
            var set = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(SetPath);
            var view = Object.Instantiate(set.Get(id));
            _owned.Add(view.gameObject);
            return view;
        }

        private static IEnumerable<string> PartyIds => new[]
        {
            VenueCatalogue.PartyAlmId, VenueCatalogue.SnowLoungeId, VenueCatalogue.LegacyApresSkiDancingId,
        };

        [UnityTest]
        public IEnumerator At1700_DjAndLampsSitOnTheirAnchors_AndStringLightsGlow([ValueSource(nameof(PartyIds))] string id)
        {
            var view = Spawn(id);
            yield return null;
            var design = view.Design;
            if (design.PlacementClass == VenuePlacementClass.Slopeside)
            {
                Assert.IsTrue(VenuePartyRig.IsOn(design, 17.0, true), "the party runs at 17:00");
            }

            var anchors = VenuePartyRig.AnchorsOf(view.transform);
            Assert.IsNotNull(anchors);
            var (rig, _) = VenuePartyRig.Build(view);
            var vertices = rig.GetComponent<MeshFilter>().sharedMesh.vertices;
            float Nearest(Vector3 p) => vertices.Min(v => Vector3.Distance(v, p));
            var dj = view.transform.InverseTransformPoint(anchors.Find("PartyAnchor_DJ").position);
            Assert.Less(Nearest(dj), 0.35f, "the DJ stands on its anchor");
            Assert.Greater(dj.y, 0.3f, "on the stage, riser or booth platform");
            var lamps = anchors.Cast<Transform>().Where(t => t.name.StartsWith(VenuePartyRig.LampPrefix)).ToArray();
            Assert.IsNotEmpty(lamps);
            foreach (var lamp in lamps)
            {
                var p = view.transform.InverseTransformPoint(lamp.position);
                Assert.Less(Nearest(p), 0.45f, $"{lamp.name} carries a lamp (a box centred on it)");
                Assert.Greater(p.y, 2f, $"{lamp.name} hangs on the truss, gantry or a light post");
            }

            var strings = anchors.Cast<Transform>().Count(t => t.name.StartsWith(VenuePartyRig.StringPrefix) && !t.name.EndsWith("_End"));
            var boxes = vertices.Length / 24;
            var figure = 6;
            if (design.PlacementClass == VenuePlacementClass.Slopeside)
            {
                Assert.Greater(strings, 0, "the slopeside string-light runs are exported");
                Assert.Greater(boxes, lamps.Length + figure + strings, "party bulbs along the string lights");
            }

            Debug.Log($"[PartyRig] {id}: DJ at {dj}, {lamps.Length} lamps, {strings} string runs, {boxes} boxes");
        }

    }
}
#endif
