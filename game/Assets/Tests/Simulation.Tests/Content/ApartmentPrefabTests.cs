using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>The apartment prefabs, prefab set and impostor atlas (apartment tasks 5.2–5.3).</summary>
    public sealed class ApartmentPrefabTests
    {
        private static IEnumerable<string> Ids => ApartmentCatalogue.All.Select(d => d.Id);

        private static int Budget(ApartmentDesign d) => d.Size switch
        {
            ApartmentSize.Small => 4000,
            ApartmentSize.Medium => 4000,
            ApartmentSize.Double => 6000,
            _ => 8000,
        };

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static ApartmentView Prefab(string id)
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabBuilder.PrefabSetPath);
            Assert.IsNotNull(set, "prefab set");
            var view = set.Get(id);
            Assert.IsNotNull(view, $"{id} has a prefab");
            return view;
        }

        [Test]
        public void PrefabSet_MapsEveryCatalogueId()
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabBuilder.PrefabSetPath);
            Assert.IsNotNull(set);
            CollectionAssert.AreEquivalent(Ids.ToArray(), set.Entries.Select(e => e.DesignId).ToArray());
            foreach (var e in set.Entries)
            {
                Assert.AreEqual(e.DesignId, e.Prefab.DesignId);
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_HasTheChildren_AndLodsAt25And4Percent(string id)
        {
            var view = Prefab(id);
            foreach (var child in new[] { "Body", "SnowCap_Heavy", "Poles", "Impostor" })
            {
                Assert.IsNotNull(view.transform.Find(child), child);
            }

            Assert.AreSame(view.transform.Find("SnowCap_Heavy").gameObject, view.HeavyCap);
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(3, lods.Length);
            Assert.AreEqual(0.25f, lods[0].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(0.04f, lods[1].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreSame(view.Impostor.GetComponent<Renderer>(), lods[2].renderers.Single());
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_KeepsTheTriangleBudgets(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            var lods = Prefab(id).GetComponent<LODGroup>().GetLODs();
            var lod0 = Triangles(lods[0].renderers);
            var lod1 = Triangles(lods[1].renderers);
            Assert.LessOrEqual(lod0, Budget(design), "LOD0 with the Heavy cap");
            Assert.LessOrEqual(lod1, Budget(design) * 0.3f, "LOD1 with the Heavy cap");
            foreach (ApartmentSnowLevel level in System.Enum.GetValues(typeof(ApartmentSnowLevel)))
            {
                var mesh = Prefab(id).ImpostorMesh(level);
                Assert.IsNotNull(mesh, $"impostor at {level}");
                Assert.LessOrEqual(mesh.triangles.Length / 3, 12, "impostor");
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_UsesOnlyPaletteAndRoofMaterials(string id)
        {
            var view = Prefab(id);
            var allowed = new HashSet<string>(new[] { "MogulPalette", "ApartmentImpostor" }
                .Concat(System.Enum.GetNames(typeof(ApartmentSnowLevel)).Select(l => "ApartmentRoof_" + l)));
            foreach (var r in view.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.IsTrue(allowed.Contains(m.name), $"{r.name} uses {m.name}");
                }
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_WallsFitTheFootprint(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            var view = Prefab(id);
            // Perimeter beams and corner trims may stand up to 0.15 m proud of the wall line.
            var half = new Vector2(design.FootprintM.x, design.FootprintM.y) / 2f + Vector2.one * 0.15f;
            var body = view.transform.Find("Body").GetComponentsInChildren<MeshFilter>()
                .First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var v = body.vertices;
            var t = body.triangles;
            var walls = 0;
            for (var i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]];
                var b = v[t[i + 1]];
                var c = v[t[i + 2]];
                var cross = Vector3.Cross(b - a, c - a);
                var area = cross.magnitude / 2f;
                if (area < 4f || Mathf.Abs(cross.normalized.y) > 0.05f)
                {
                    continue;
                }

                walls++;
                foreach (var p in new[] { a, b, c })
                {
                    Assert.LessOrEqual(Mathf.Abs(p.x), half.x, $"wall vertex {p} outside the footprint (x)");
                    Assert.LessOrEqual(Mathf.Abs(p.z), half.y, $"wall vertex {p} outside the footprint (z)");
                }
            }

            Assert.Greater(walls, 0, "found large wall faces");
        }

        [Test]
        public void Atlas_Has32Cells_OneForEveryDesignAndLevel()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(ApartmentPrefabBuilder.AtlasPath);
            Assert.IsNotNull(atlas);
            Assert.AreEqual(ApartmentPrefabBuilder.Columns * ApartmentPrefabBuilder.CellSize, atlas.width);
            Assert.AreEqual(ApartmentPrefabBuilder.Rows * ApartmentPrefabBuilder.CellSize, atlas.height);
            Assert.AreEqual(32, ApartmentPrefabBuilder.Columns * ApartmentPrefabBuilder.Rows);
            Assert.AreEqual(8, ApartmentCatalogue.All.Count);

            var meshes = new HashSet<Mesh>();
            for (var i = 0; i < ApartmentCatalogue.All.Count; i++)
            {
                var view = Prefab(ApartmentCatalogue.All[i].Id);
                foreach (ApartmentSnowLevel level in System.Enum.GetValues(typeof(ApartmentSnowLevel)))
                {
                    var mesh = view.ImpostorMesh(level);
                    meshes.Add(mesh);
                    var cell = ApartmentPrefabBuilder.Cell(i, level);
                    foreach (var uv in mesh.uv)
                    {
                        var px = new Vector2(uv.x * atlas.width, uv.y * atlas.height);
                        Assert.IsTrue(px.x >= cell.xMin && px.x <= cell.xMax && px.y >= cell.yMin && px.y <= cell.yMax,
                            $"{view.DesignId} {level}: uv {uv} outside its cell");
                    }
                }
            }

            Assert.AreEqual(32, meshes.Count, "one impostor card per cell");
        }
    }
}
