using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// Draws the terrain's tree instances (trees and rocks) with GPU instancing, instead of Unity's terrain tree
    /// renderer, which handles LODGroup prototypes one instance at a time and cost about 20 ms of CPU per frame for
    /// the base map's 54,000 instances (task 9.1). The terrain keeps the instances (they stay removable by index);
    /// this only draws them. Instances are bucketed in square cells for frustum culling; each instance picks its
    /// LOD from the prefab's LODGroup the way Unity would. The draw lists are rebuilt only when the camera moves
    /// or <see cref="Refresh"/> is called after the instances change.
    /// </summary>
    public sealed partial class TerrainTreeRenderer : MonoBehaviour
    {
        public const float CellSize = 256f;
        private const int Batch = 1023;

        private sealed class Part
        {
            public Mesh Mesh;
            public int SubMesh;
            public Material Material;
            public Matrix4x4 Local;
            public bool Identity;
            public bool CastShadows;
            public readonly List<Matrix4x4> Matrices = new List<Matrix4x4>(); // visible instances, rebuilt with the draw lists
            public readonly List<Matrix4x4> Highlighted = new List<Matrix4x4>(); // visible highlighted instances (drawn tinted)
        }

        private sealed class Prototype
        {
            public float Size;                // LODGroup size, local metres
            public float[] Transitions;       // screen-relative height where each LOD ends
            public List<Part>[] Lods;         // parts per LOD level
        }

        private struct Instance
        {
            public Matrix4x4 Matrix;
            public Vector3 Position;
            public float Scale;
            public bool Highlighted;
            public bool IsCover;              // small cover (game-art-detail-nature D5), tinted with its host
            public Vector2 Host;              // the host tree or rock (map x, z)
        }

        private sealed class Cell
        {
            public Bounds Bounds;
            public bool HasBounds;
            public readonly List<Instance>[] ByPrototype;

            public Cell(int prototypes)
            {
                ByPrototype = new List<Instance>[prototypes];
                for (var i = 0; i < prototypes; i++)
                {
                    ByPrototype[i] = new List<Instance>();
                }
            }
        }

        private readonly Plane[] _planes = new Plane[6];
        private UnityEngine.Terrain[] _terrains;
        private Prototype[] _prototypes;
        private Cell[] _cells;
        private Camera _camera;
        private Vector3 _lastPosition;
        private Quaternion _lastRotation;
        private float _lastFov;
        private bool _dirty = true;

        /// <summary>Instances drawn in the last rebuild of the draw lists, per LOD level (diagnostics and tests).</summary>
        public int[] VisiblePerLod { get; private set; } = System.Array.Empty<int>();

        public int InstanceCount { get; private set; }

        /// <summary>How many times the draw lists were rebuilt, and how long the last rebuild took (diagnostics).</summary>
        public int RebuildCount { get; private set; }

        public double LastRebuildMilliseconds { get; private set; }

        /// <summary>How long the last submission of the instanced draws took on the CPU (diagnostics, the forest measurement).</summary>
        public double LastDrawMilliseconds { get; private set; }

        private readonly System.Diagnostics.Stopwatch _rebuildWatch = new System.Diagnostics.Stopwatch();

        /// <summary>Takes over drawing the trees of these terrains (which must share their tree prototypes).</summary>
        public void Initialise(UnityEngine.Terrain[] terrains)
        {
            _terrains = terrains;
            foreach (var terrain in terrains)
            {
                terrain.drawTreesAndFoliage = false;
            }

            _prototypes = BuildPrototypes(System.Array.ConvertAll(terrains[0].terrainData.treePrototypes, p => p.prefab));
            _treePrototypeCount = _prototypes.Length;
            Refresh();
        }

        /// <summary>Reads the tree instances again (after trees were added or removed).</summary>
        public void Refresh()
        {
            if (_terrains == null)
            {
                return;
            }

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var terrain in _terrains)
            {
                var p = terrain.transform.position;
                var size = terrain.terrainData.size;
                min = Vector2.Min(min, new Vector2(p.x, p.z));
                max = Vector2.Max(max, new Vector2(p.x + size.x, p.z + size.z));
            }

            var columns = Mathf.CeilToInt((max.x - min.x) / CellSize);
            var rows = Mathf.CeilToInt((max.y - min.y) / CellSize);
            _cells = new Cell[columns * rows];
            InstanceCount = 0;
            foreach (var terrain in _terrains)
            {
                var data = terrain.terrainData;
                var origin = terrain.transform.position;
                foreach (var tree in data.treeInstances)
                {
                    var position = origin + Vector3.Scale(tree.position, data.size);
                    var scale = new Vector3(tree.widthScale, tree.heightScale, tree.widthScale);
                    var matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, tree.rotation * Mathf.Rad2Deg, 0f), scale);
                    var cx = Mathf.Clamp((int)((position.x - min.x) / CellSize), 0, columns - 1);
                    var cz = Mathf.Clamp((int)((position.z - min.y) / CellSize), 0, rows - 1);
                    var cell = _cells[cz * columns + cx] ??= new Cell(_prototypes.Length);
                    var size = _prototypes[tree.prototypeIndex].Size * Mathf.Max(tree.widthScale, tree.heightScale);
                    var bounds = new Bounds(position + Vector3.up * size * 0.5f, Vector3.one * size);
                    if (!cell.HasBounds)
                    {
                        cell.Bounds = bounds;
                        cell.HasBounds = true;
                    }
                    else
                    {
                        cell.Bounds.Encapsulate(bounds);
                    }

                    cell.ByPrototype[tree.prototypeIndex].Add(new Instance { Matrix = matrix, Position = position, Scale = Mathf.Max(tree.widthScale, tree.heightScale) });
                    InstanceCount++;
                }
            }

            AddSmallCover(min, columns, rows);
            _gridMin = min;
            _columns = columns;
            _rows = rows;
            ApplyHighlight();
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (_prototypes == null)
            {
                return;
            }

            var camera = Camera.main;
            if (camera != null)
            {
                Submit(camera);
            }
        }

        /// <summary>Queues this frame's tree draws for the camera (also usable outside Play mode before Camera.Render).</summary>
        public void Submit(Camera camera)
        {
            if (_prototypes == null)
            {
                return;
            }

            if (_dirty || camera != _camera || (camera.transform.position - _lastPosition).sqrMagnitude > 0.25f ||
                Quaternion.Angle(camera.transform.rotation, _lastRotation) > 0.2f || !Mathf.Approximately(camera.fieldOfView, _lastFov))
            {
                RebuildDrawLists(camera);
            }

            _rebuildWatch.Restart();
            Draw();
            LastDrawMilliseconds = _rebuildWatch.Elapsed.TotalMilliseconds;
        }

        private void RebuildDrawLists(Camera camera)
        {
            _rebuildWatch.Restart();
            try
            {
                Rebuild(camera);
            }
            finally
            {
                LastRebuildMilliseconds = _rebuildWatch.Elapsed.TotalMilliseconds;
                RebuildCount++;
            }
        }

        private void Rebuild(Camera camera)
        {
            _camera = camera;
            _lastPosition = camera.transform.position;
            _lastRotation = camera.transform.rotation;
            _lastFov = camera.fieldOfView;
            _dirty = false;

            GeometryUtility.CalculateFrustumPlanes(camera, _planes);
            // Unity's LOD metric: object size over the view height at that distance, times the LOD bias.
            var perDistance = 1f / (2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * QualitySettings.lodBias;
            var eye = camera.transform.position;
            var lods = 0;
            foreach (var prototype in _prototypes)
            {
                foreach (var parts in prototype.Lods)
                {
                    foreach (var part in parts)
                    {
                        part.Matrices.Clear();
                        part.Highlighted.Clear();
                    }
                }

                lods = Mathf.Max(lods, prototype.Lods.Length);
            }

            var counts = new int[lods];
            var coverVisible = 0;
            foreach (var cell in _cells)
            {
                if (cell == null || !GeometryUtility.TestPlanesAABB(_planes, cell.Bounds))
                {
                    continue;
                }

                for (var p = 0; p < _prototypes.Length; p++)
                {
                    var prototype = _prototypes[p];
                    foreach (var instance in cell.ByPrototype[p])
                    {
                        var distance = Mathf.Max(1f, Vector3.Distance(eye, instance.Position));
                        var height = prototype.Size * instance.Scale * perDistance / distance;
                        var lod = 0;
                        while (lod < prototype.Transitions.Length && height < prototype.Transitions[lod])
                        {
                            lod++;
                        }

                        if (lod >= prototype.Lods.Length)
                        {
                            continue; // culled: smaller than the last LOD's transition
                        }

                        foreach (var part in prototype.Lods[lod])
                        {
                            (instance.Highlighted ? part.Highlighted : part.Matrices).Add(part.Identity ? instance.Matrix : instance.Matrix * part.Local);
                        }

                        if (p < _treePrototypeCount)
                        {
                            counts[lod]++;
                        }
                        else
                        {
                            coverVisible++;
                        }
                    }
                }
            }

            VisiblePerLod = counts;
            VisibleSmallCover = coverVisible;
        }

        private void Draw()
        {
            var bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            foreach (var prototype in _prototypes)
            {
                foreach (var parts in prototype.Lods)
                {
                    foreach (var part in parts)
                    {
                        DrawPart(part, part.Matrices, bounds, null);
                        DrawPart(part, part.Highlighted, bounds, HighlightTint);
                    }
                }
            }

            DrawHighlightMarkers(bounds);
        }

        private void DrawPart(Part part, List<Matrix4x4> matrices, Bounds bounds, MaterialPropertyBlock properties)
        {
            if (matrices.Count == 0)
            {
                return;
            }

            var parameters = new RenderParams(part.Material)
            {
                worldBounds = bounds,
                shadowCastingMode = part.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
                matProps = properties,
            };

            for (var start = 0; start < matrices.Count; start += Batch)
            {
                Graphics.RenderMeshInstanced(parameters, part.Mesh, part.SubMesh, matrices, Mathf.Min(Batch, matrices.Count - start), start);
            }
        }

        private static Prototype[] BuildPrototypes(GameObject[] prototypes)
        {
            var result = new Prototype[prototypes.Length];
            for (var i = 0; i < prototypes.Length; i++)
            {
                var prefab = prototypes[i];
                var group = prefab.GetComponent<LODGroup>();
                var root = prefab.transform.worldToLocalMatrix;
                var lods = group != null ? group.GetLODs() : new[] { new LOD(0f, prefab.GetComponentsInChildren<Renderer>()) };
                var prototype = new Prototype
                {
                    Size = group != null ? group.size : 10f,
                    Transitions = new float[lods.Length],
                    Lods = new List<Part>[lods.Length],
                };

                for (var l = 0; l < lods.Length; l++)
                {
                    prototype.Transitions[l] = lods[l].screenRelativeTransitionHeight;
                    prototype.Lods[l] = new List<Part>();
                    foreach (var renderer in lods[l].renderers)
                    {
                        if (renderer == null || !renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null)
                        {
                            continue;
                        }

                        var materials = renderer.sharedMaterials;
                        var local = root * renderer.transform.localToWorldMatrix;
                        for (var s = 0; s < filter.sharedMesh.subMeshCount && s < materials.Length; s++)
                        {
                            prototype.Lods[l].Add(new Part
                            {
                                Mesh = filter.sharedMesh,
                                SubMesh = s,
                                Material = materials[s],
                                Local = local,
                                Identity = local == Matrix4x4.identity,
                                // game-art-detail-nature D7 lever 2: only LOD0 casts (the card-built LOD1 doubled the shadow pass).
                                CastShadows = renderer.shadowCastingMode != ShadowCastingMode.Off && l == 0,
                            });
                        }
                    }
                }

                result[i] = prototype;
            }

            return result;
        }
    }
}
