#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// Partygoers on the party venues (game-art-detail-food-and-drink 5.3): the simulation's dance areas match the
    /// models' PartyArea_0 empties, and no partygoer spot lies inside furniture, the stage, the booth or a wall of the LOD0
    /// body (edit mode, where the model meshes are readable).
    /// </summary>
    public sealed class VenuePartyAreaTests
    {
        private static IEnumerable<string> PartyIds => new[]
        {
            VenueCatalogue.PartyAlmId, VenueCatalogue.SnowLoungeId, VenueCatalogue.LegacyApresSkiDancingId,
        };

        [TestCaseSource(nameof(PartyIds))]
        public void Partygoers_StandInTheDanceArea_ClearOfFurnitureStageAndWalls(string id)
        {
            var view = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(VenuePrefabBuilder.PrefabSetPath).Get(id);
            var design = view.Design;
            var anchors = VenuePartyRig.AnchorsOf(view.transform);
            var areaEmpty = anchors.Find("PartyArea_0");
            Assert.IsNotNull(areaEmpty);
            var centre = view.transform.InverseTransformPoint(areaEmpty.position);
            Vector3 Abs(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));
            var ext = Abs(areaEmpty.TransformVector(Vector3.right)) + Abs(areaEmpty.TransformVector(Vector3.up)) + Abs(areaEmpty.TransformVector(Vector3.forward));
            var half = new Vector2(ext.x, ext.z); // the unit cube of the empty, scaled to the area's half sizes (Blender Z scale 1 goes up)

            Assert.IsTrue(VenuePartyAreas.TryGet(id, out var area));
            Assert.AreEqual(centre.x - half.x, area.x, 0.05f, "simulation table matches the model's PartyArea (min x)");
            Assert.AreEqual(centre.z - half.y, area.y, 0.05f, "min z");
            Assert.AreEqual(centre.x + half.x, area.z, 0.05f, "max x");
            Assert.AreEqual(centre.z + half.y, area.w, 0.05f, "max z");

            var body = view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith("_LOD0"));
            var mesh = body.sharedMesh;
            var v = mesh.vertices.Select(p => view.transform.InverseTransformPoint(body.transform.TransformPoint(p))).ToArray();
            var tris = mesh.triangles;
            var obstacles = new List<Rect>();
            for (var i = 0; i < tris.Length; i += 3)
            {
                var a = v[tris[i]];
                var b = v[tris[i + 1]];
                var c = v[tris[i + 2]];
                var lo = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                var hi = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                if (hi < 0.15f || lo > 1.8f)
                {
                    continue; // the deck and dance floor below the knees; roofs, canopies and truss bars overhead
                }

                var x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                var z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                obstacles.Add(new Rect(x0 - 0.2f, z0 - 0.2f, Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - x0 + 0.4f,
                    Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - z0 + 0.4f));
            }

            for (var visitor = 1; visitor <= 300; visitor++)
            {
                var s = VenueTerraceSpots.LocalSpot(design, visitor);
                Assert.IsTrue(s.x >= area.x && s.x <= area.z && s.y >= area.y && s.y <= area.w, $"visitor {visitor} at {s} in the dance area");
                var p = new Vector2(s.x, s.y);
                var hit = obstacles.FirstOrDefault(r => r.Contains(p));
                Assert.IsTrue(hit.width == 0f, $"visitor {visitor} at {s} overlaps the model ({hit})");
            }
        }
    }
}
#endif
