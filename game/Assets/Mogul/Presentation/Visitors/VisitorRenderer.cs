using System;
using System.Collections.Generic;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Visitors
{
    /// <summary>
    /// Draws every visitor of an <see cref="IVisitorRenderSource"/> without GameObjects (assets-visitor-characters
    /// design §6, docs/engine.md §7 "Visitor rendering"). Each <see cref="Draw"/>:
    /// <list type="number">
    /// <item>turns the source's visitors into <see cref="VisitorGpuInstance"/>s: the clip for the character's
    /// proportion, an idle time offset from the id hash, and a <see cref="BlendSeconds"/> blend from the previous clip
    /// when the clip changes; a <c>Run_Straight_*</c> clip with a <see cref="VisitorRenderInstance.Turn"/> blends
    /// towards the full left or right run by |Turn| instead, and <see cref="VisitorRenderInstance.Mirror"/> sets
    /// <see cref="VisitorGpuInstance.FlagMirror"/>;</item>
    /// <item>runs VisitorCull.compute, which culls against the camera frustum, picks LOD0 (&lt; 40 m), LOD1
    /// (&lt; 120 m) or LOD2, and appends each visible index to its character/LOD list and to the list of every gear
    /// mesh its clip shows (rest clips show none);</item>
    /// <item>calls <see cref="Graphics.RenderMeshIndirect"/> once per character, gear mesh and LOD, skipping the
    /// lists no visitor in the source can reach. All draws share one material; per-visitor colours live in the
    /// instance buffer.</item>
    /// </list>
    /// </summary>
    public sealed class VisitorRenderer : IDisposable
    {
        public const float BlendSeconds = 0.2f;
        public const float Lod0Distance = 40f;
        public const float Lod1Distance = 120f;

        /// <summary>Beyond this a visitor is drawn as the shared card in its jacket colour (game-art-detail-visitors D5).</summary>
        public const float CardDistance = 600f;

        /// <summary>Idle time offsets spread over this many seconds (longer than any clip).</summary>
        public const float TimeOffsetRange = 8f;

        private const int Lods = VisitorCharacterSet.LodCount;

        private static readonly int ClipGearId = Shader.PropertyToID("_ClipGear");
        private static readonly int ArgsId = Shader.PropertyToID("_Args");
        private static readonly int FrustumPlanesId = Shader.PropertyToID("_FrustumPlanes");
        private static readonly int CameraPositionId = Shader.PropertyToID("_CameraPosition");
        private static readonly int LodDistancesId = Shader.PropertyToID("_LodDistances");
        private static readonly int CountId = Shader.PropertyToID("_Count");
        private static readonly int CapacityId = Shader.PropertyToID("_Capacity");
        private static readonly int CharacterCountId = Shader.PropertyToID("_CharacterCount");
        private static readonly int CardListId = Shader.PropertyToID("_CardList");
        private static readonly int CardId = Shader.PropertyToID("_VisitorCard");

        private readonly VisitorCharacterSet _set;
        private readonly Material _material;
        private readonly ComputeShader _cull;
        private readonly int _kernel;
        private readonly int _characterCount;
        private readonly int _gearCount;
        private readonly Mesh[] _listMeshes;
        private readonly int[] _listInfluences;
        private readonly MaterialPropertyBlock[] _blocks;
        private readonly GraphicsBuffer.IndirectDrawIndexedArgs[] _argsTemplate;
        private readonly int[] _proportionClip;
        private readonly int[] _turnClips;
        private readonly uint[] _clipGear;
        private readonly bool[] _listReachable;
        private readonly Dictionary<int, PoseState> _poses = new();
        private readonly Plane[] _planes = new Plane[6];
        private readonly Vector4[] _planeVectors = new Vector4[6];
        private readonly GraphicsBuffer _args;
        private readonly GraphicsBuffer _clips;
        private readonly GraphicsBuffer _clipGearBuffer;

        private GraphicsBuffer _instances;
        private GraphicsBuffer _visible;
        private VisitorGpuInstance[] _gpu = Array.Empty<VisitorGpuInstance>();
        private int _capacity;
        private int _count;
        private int _frame;

        public VisitorRenderer(VisitorCharacterSet set, Material material, ComputeShader cull)
        {
            _set = set ? set : throw new ArgumentNullException(nameof(set));
            _material = material ? material : throw new ArgumentNullException(nameof(material));
            _cull = cull ? cull : throw new ArgumentNullException(nameof(cull));
            _kernel = _cull.FindKernel("Cull");

            var bones = set.Bones;
            _characterCount = set.Characters.Length;
            _gearCount = set.Gear.Length;
            CardList = (_characterCount + _gearCount) * Lods;
            ListCount = CardList + 1;
            _listMeshes = new Mesh[ListCount];
            _listInfluences = new int[ListCount];
            _blocks = new MaterialPropertyBlock[ListCount];
            _argsTemplate = new GraphicsBuffer.IndirectDrawIndexedArgs[ListCount];
            _listReachable = new bool[ListCount];
            for (var l = 0; l < ListCount; l++)
            {
                var lod = l % Lods;
                var mesh = l == CardList ? set.Card
                    : l < _characterCount * Lods ? set.Characters[l / Lods].Lods[lod] : set.Gear[l / Lods - _characterCount].Lods[lod];
                _listMeshes[l] = mesh;
                _listInfluences[l] = l == CardList ? 1 : VisitorShaderIds.InfluencesFor(mesh, lod);
                _blocks[l] = new MaterialPropertyBlock();
                _blocks[l].SetInteger(CardId, l == CardList ? 1 : 0);
                _argsTemplate[l] = new GraphicsBuffer.IndirectDrawIndexedArgs
                {
                    indexCountPerInstance = mesh.GetIndexCount(0),
                    startIndex = mesh.GetIndexStart(0),
                    baseVertexIndex = mesh.GetBaseVertex(0),
                };
            }

            // The clip of the other proportion with the same name, and the gear every clip shows.
            var clips = bones.Clips;
            _proportionClip = new int[clips.Length * 2];
            _clipGear = new uint[clips.Length];
            for (var c = 0; c < clips.Length; c++)
            {
                _proportionClip[c * 2 + (int)VisitorSex.Female] = bones.IndexOf(clips[c].Name, VisitorSex.Female);
                _proportionClip[c * 2 + (int)VisitorSex.Male] = bones.IndexOf(clips[c].Name, VisitorSex.Male);
                foreach (var gear in clips[c].Gear ?? Array.Empty<string>())
                {
                    var g = set.GearIndexOf(gear);
                    if (g >= 0)
                    {
                        _clipGear[c] |= 1u << g;
                    }
                }
            }

            _args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments | GraphicsBuffer.Target.Raw, ListCount, GraphicsBuffer.IndirectDrawIndexedArgs.size);

            // Run_Straight_* clips turn towards Run_Left_* (slot 0) and Run_Right_* (slot 1) of the same proportion.
            _turnClips = new int[clips.Length * 2];
            for (var c = 0; c < clips.Length; c++)
            {
                const string straight = "Run_Straight_";
                var name = clips[c].Name;
                var left = name.StartsWith(straight, StringComparison.Ordinal) ? bones.IndexOf("Run_Left_" + name.Substring(straight.Length), clips[c].Proportion) : -1;
                var right = left >= 0 ? bones.IndexOf("Run_Right_" + name.Substring(straight.Length), clips[c].Proportion) : -1;
                _turnClips[c * 2] = right >= 0 ? left : -1;
                _turnClips[c * 2 + 1] = right;
            }

            var table = VisitorShaderIds.ClipTable(bones);
            _clips = new GraphicsBuffer(GraphicsBuffer.Target.Structured, clips.Length, 8);
            _clips.SetData(table);
            _clipGearBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, clips.Length, 4);
            _clipGearBuffer.SetData(_clipGear);
            EnsureCapacity(64);
        }

        /// <summary>LOD0 switch distance in use (<see cref="Lod0Distance"/>; the crowd benchmark compares others).</summary>
        public float Lod0Switch { get; set; } = Lod0Distance;

        /// <summary>LOD1 switch distance in use (<see cref="Lod1Distance"/>).</summary>
        public float Lod1Switch { get; set; } = Lod1Distance;

        /// <summary>The visitors to draw; nothing is drawn while it is null.</summary>
        public IVisitorRenderSource Source { get; set; }

        /// <summary>Character lists then gear lists, <see cref="VisitorCharacterSet.LodCount"/> per mesh, then the card list.</summary>
        public int ListCount { get; }

        /// <summary>List index of the shared card (the last list).</summary>
        public int CardList { get; }

        /// <summary>The material every draw uses.</summary>
        public Material Material => _material;

        /// <summary>Visitors uploaded by the last <see cref="Draw"/>.</summary>
        public int Count => _count;

        /// <summary><see cref="Graphics.RenderMeshIndirect"/> calls made by the last <see cref="Draw"/>.</summary>
        public int DrawCalls { get; private set; }

        /// <summary>List index of a character mesh at a LOD.</summary>
        public int CharacterList(int character, int lod) => character * Lods + lod;

        /// <summary>List index of a gear mesh at a LOD.</summary>
        public int GearList(int gear, int lod) => (_characterCount + gear) * Lods + lod;

        /// <summary>The instance as the last <see cref="Draw"/> uploaded it.</summary>
        public VisitorGpuInstance InstanceAt(int index) => _gpu[index];

        /// <summary>Idle loop offset of a visitor, from its id hash, in [0, <see cref="TimeOffsetRange"/>).</summary>
        public static float TimeOffset(int id)
        {
            var h = (uint)id * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFFu) / 65536f * TimeOffsetRange;
        }

        /// <summary>Uploads the source, culls for <paramref name="camera"/> and queues the draws for this frame.</summary>
        public void Draw(Camera camera, float time)
        {
            DrawCalls = 0;
            _frame++;
            var source = Source;
            _count = source?.Count ?? 0;
            if (_count == 0 || camera == null)
            {
                return;
            }

            EnsureCapacity(_count);
            Array.Clear(_listReachable, 0, _listReachable.Length);
            var instances = source.Instances;
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (var i = 0; i < _count; i++)
            {
                var input = instances[i];
                var sex = _set.Characters[input.Character].Sex;
                var clip = _proportionClip[input.Clip * 2 + (int)sex];
                if (!_poses.TryGetValue(input.Id, out var pose))
                {
                    pose = new PoseState { Current = clip, Previous = clip, ChangedAt = float.NegativeInfinity };
                }
                else if (pose.Current != clip)
                {
                    pose.Previous = pose.Current;
                    pose.Current = clip;
                    pose.ChangedAt = time;
                }

                pose.SeenFrame = _frame;
                _poses[input.Id] = pose;

                var clock = time + TimeOffset(input.Id);
                var clipA = pose.Previous;
                var clipB = clip;
                var blend = Mathf.Clamp01((time - pose.ChangedAt) / BlendSeconds);
                var turn = Mathf.Clamp(input.Turn, -1f, 1f);
                if (turn != 0f && _turnClips[clip * 2] >= 0)
                {
                    var turned = _turnClips[clip * 2 + (turn > 0f ? 1 : 0)];
                    if (blend >= 1f)
                    {
                        // Turn blend: straight run (A) towards the full left or right run (B).
                        clipA = clip;
                        clipB = turned;
                        blend = Mathf.Abs(turn);
                    }
                    else if (Mathf.Abs(turn) >= 0.5f)
                    {
                        // A pose change is still blending in: blend towards the nearer of straight and full turn.
                        clipB = turned;
                    }
                }

                var gpu = new VisitorGpuInstance
                {
                    Position = input.Position,
                    Yaw = input.Yaw,
                    Scale = input.HeightScale,
                    Character = (uint)input.Character,
                    ClipA = (uint)clipA,
                    TimeA = clock,
                    ClipB = (uint)clipB,
                    TimeB = clock,
                    Blend = blend,
                    Flags = input.Mirror ? VisitorGpuInstance.FlagMirror : 0u,
                };
                gpu.SetColours(input.Colours);
                _gpu[i] = gpu;

                for (var lod = 0; lod < Lods; lod++)
                {
                    _listReachable[CharacterList(input.Character, lod)] = true;
                }

                _listReachable[CardList] = true;

                for (uint gear = _clipGear[clip], g = 0; gear != 0; gear >>= 1, g++)
                {
                    if ((gear & 1u) != 0)
                    {
                        for (var lod = 0; lod < Lods; lod++)
                        {
                            _listReachable[GearList((int)g, lod)] = true;
                        }
                    }
                }

                min = Vector3.Min(min, input.Position);
                max = Vector3.Max(max, input.Position);
            }

            PrunePoses();
            _instances.SetData(_gpu, 0, 0, _count);
            _args.SetData(_argsTemplate);

            GeometryUtility.CalculateFrustumPlanes(camera, _planes);
            for (var p = 0; p < 6; p++)
            {
                _planeVectors[p] = new Vector4(_planes[p].normal.x, _planes[p].normal.y, _planes[p].normal.z, _planes[p].distance);
            }

            _cull.SetBuffer(_kernel, VisitorShaderIds.Instances, _instances);
            _cull.SetBuffer(_kernel, ClipGearId, _clipGearBuffer);
            _cull.SetBuffer(_kernel, VisitorShaderIds.Visible, _visible);
            _cull.SetBuffer(_kernel, ArgsId, _args);
            _cull.SetVectorArray(FrustumPlanesId, _planeVectors);
            _cull.SetVector(CameraPositionId, camera.transform.position);
            _cull.SetVector(LodDistancesId, new Vector4(Lod0Switch, Lod1Switch, CardDistance));
            _cull.SetInt(CardListId, CardList);
            _cull.SetInt(CountId, _count);
            _cull.SetInt(CapacityId, _capacity);
            _cull.SetInt(CharacterCountId, _characterCount);
            _cull.Dispatch(_kernel, (_count + 63) / 64, 1, 1);

            var bounds = new Bounds((min + max) * 0.5f, max - min + new Vector3(4f, 6f, 4f));
            for (var l = 0; l < ListCount; l++)
            {
                if (!_listReachable[l])
                {
                    continue;
                }

                var block = _blocks[l];
                block.SetTexture(VisitorShaderIds.Bones, _set.Bones.Texture);
                block.SetBuffer(VisitorShaderIds.Clips, _clips);
                block.SetBuffer(VisitorShaderIds.Instances, _instances);
                block.SetBuffer(VisitorShaderIds.Visible, _visible);
                block.SetInteger(VisitorShaderIds.ListOffset, l * _capacity);
                block.SetInteger(VisitorShaderIds.Influences, _listInfluences[l]);
                var rp = new RenderParams(_material)
                {
                    matProps = block,
                    worldBounds = bounds,
                    // LOD2 and card visitors (beyond 120 m) cast no shadow: subpixel in the far cascades, and an indirect
                    // draw cannot be culled per cascade, so it would be drawn into every one (game-art-detail-visitors 5.4).
                    shadowCastingMode = l == CardList || l % Lods == Lods - 1 ? ShadowCastingMode.Off : ShadowCastingMode.On,
                    receiveShadows = true,
                };
                Graphics.RenderMeshIndirect(rp, _listMeshes[l], _args, 1, l);
                DrawCalls++;
            }
        }

        /// <summary>Instance counts per list after the last cull (a synchronous GPU read; for tests and diagnostics).</summary>
        public uint[] ReadListCounts()
        {
            var args = new GraphicsBuffer.IndirectDrawIndexedArgs[ListCount];
            _args.GetData(args);
            var counts = new uint[ListCount];
            for (var l = 0; l < ListCount; l++)
            {
                counts[l] = args[l].instanceCount;
            }

            return counts;
        }

        public void Dispose()
        {
            _args.Dispose();
            _clips.Dispose();
            _clipGearBuffer.Dispose();
            _instances?.Dispose();
            _visible?.Dispose();
        }

        private void EnsureCapacity(int count)
        {
            if (count <= _capacity)
            {
                return;
            }

            _capacity = Mathf.NextPowerOfTwo(count);
            _instances?.Dispose();
            _visible?.Dispose();
            _instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _capacity, VisitorGpuInstance.Stride);
            _visible = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _capacity * ListCount, 4);
            Array.Resize(ref _gpu, _capacity);
        }

        private readonly List<int> _stale = new();

        private void PrunePoses()
        {
            if (_poses.Count <= _count * 2)
            {
                return;
            }

            _stale.Clear();
            foreach (var pair in _poses)
            {
                if (pair.Value.SeenFrame != _frame)
                {
                    _stale.Add(pair.Key);
                }
            }

            foreach (var id in _stale)
            {
                _poses.Remove(id);
            }
        }

        private struct PoseState
        {
            public int Current;
            public int Previous;
            public float ChangedAt;
            public int SeenFrame;
        }
    }
}
