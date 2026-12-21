using Mogul.Simulation.Lifts.Gondola;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Gondola
{
    /// <summary>
    /// The cabins of one gondola, drawn with <see cref="Graphics.RenderMeshInstanced"/> (game-play-gondola-lift design
    /// §8). Four buckets: doors closed / open × LOD (150 m switch). Each cabin hangs at its grip on the cable (or on the
    /// station rail), yawed to its horizontal travel direction so its doors face out of the line on both sides,
    /// plumb, swung by the lift's pendulum angle times the track's swing weight (0 on the rails). Per bucket four calls:
    /// the palette, the snow-collecting roof, the see-through windows and the body, the last with the palette offset
    /// of the lift's cabin colour, so a colour change shows on every cabin at once with the same mesh and materials.
    /// The palette and body draws use the instanced palette detail material and the roof the detail roof
    /// (game-art-detail-gondolas design D4): the offset moves UV0 only (<c>_BaseMap_ST</c>), so the body keeps its
    /// Detail UV and baked AO colour in every colour.
    /// </summary>
    public sealed class GondolaCabinDrawer
    {
        /// <summary>Cabins further than this from the camera use LOD1.</summary>
        public const float Lod1Distance = 150f;

        public const int Buckets = 2 * GondolaLiftModelInfo.LodCount;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        private readonly GondolaLift _lift;
        private readonly GondolaLiftModelInfo.Kit _kit;
        private readonly GondolaLiftModelInfo _info;
        private readonly Matrix4x4[] _matrices;
        private readonly int[] _counts = new int[Buckets];
        private readonly int[] _slots;
        private readonly double[] _x;
        private readonly GondolaDoorPose[] _doors;
        private readonly MaterialPropertyBlock _body = new MaterialPropertyBlock();

        public GondolaCabinDrawer(GondolaLift lift, GondolaLiftModelInfo.Kit kit, GondolaLiftModelInfo info)
        {
            _lift = lift;
            _kit = kit;
            _info = info;
            var n = lift.CabinCount;
            _matrices = new Matrix4x4[n * Buckets];
            _slots = new int[n];
            _x = new double[n];
            _doors = new GondolaDoorPose[n];
        }

        /// <summary>Bucket index of a door pose and LOD.</summary>
        public static int Bucket(GondolaDoorPose doors, int lod) => (int)doors * GondolaLiftModelInfo.LodCount + lod;

        public int Count(int bucket) => _counts[bucket];

        /// <summary>The world matrix cabin <paramref name="cabin"/> was drawn with by the last <see cref="Prepare"/>.</summary>
        public Matrix4x4 CabinMatrix(int cabin) => _matrices[_slots[cabin]];

        /// <summary>Where on the loop each cabin was drawn by the last <see cref="Prepare"/>.</summary>
        public double DrawnX(int cabin) => _x[cabin];

        /// <summary>The door pose each cabin was drawn in by the last <see cref="Prepare"/>.</summary>
        public GondolaDoorPose DrawnDoors(int cabin) => _doors[cabin];

        /// <summary>The cabin colour the body was drawn in by the last <see cref="Draw"/>.</summary>
        public int DrawnColour { get; private set; } = -1;

        /// <summary>The palette UV offset the body was drawn with by the last <see cref="Draw"/>.</summary>
        public Vector2 DrawnOffset { get; private set; }

        /// <summary>RenderMeshInstanced calls made by the last <see cref="Draw"/>.</summary>
        public int DrawCalls { get; private set; }

        /// <summary>Triangles submitted by the last <see cref="Draw"/>.</summary>
        public int Triangles { get; private set; }

        /// <summary>Distinct materials used by the last <see cref="Draw"/>.</summary>
        public int Materials { get; private set; }

        /// <summary>
        /// Places every cabin for this frame: <paramref name="localToWorld"/> maps the lift's altitude frame to the world;
        /// <paramref name="forceLod"/> (0 or 1) overrides the distance buckets.
        /// </summary>
        public void Prepare(Matrix4x4 localToWorld, Vector3 cameraWorld, float alpha, int forceLod = -1)
        {
            for (var b = 0; b < Buckets; b++)
            {
                _counts[b] = 0;
            }

            var cameraLocal = localToWorld.inverse.MultiplyPoint3x4(cameraWorld);
            var forward2 = _lift.Line.Frame.Forward;
            var fallback = new float3(forward2.x, 0f, forward2.y);
            var up = new float3(0f, 1f, 0f);
            var n = _lift.CabinCount;
            for (var i = 0; i < n; i++)
            {
                var x = _lift.CabinX(i, alpha);
                _x[i] = x;
                var point = _lift.Track.Evaluate(x);
                var grip = point.Position;
                var flat = new float3(point.Tangent.x, 0f, point.Tangent.z);
                var forward = math.lengthsq(flat) > 1e-8f ? math.normalize(flat) : fallback;
                var right = new float3(forward.z, 0f, -forward.x);
                math.sincos(_lift.SwingAt(x), out var sin, out var cos);
                var hangerUp = up * cos - forward * sin;
                var hangerForward = forward * cos + up * sin;
                var doors = _lift.DoorsAt(x);
                _doors[i] = doors;
                var lod = forceLod >= 0 ? forceLod : math.distancesq(grip, (float3)cameraLocal) > Lod1Distance * Lod1Distance ? 1 : 0;
                var bucket = Bucket(doors, lod);
                var local = new Matrix4x4(new float4(right, 0f), new float4(hangerUp, 0f), new float4(hangerForward, 0f), new float4(grip, 1f));
                var slot = bucket * n + _counts[bucket];
                _slots[i] = slot;
                _matrices[slot] = localToWorld * local;
                _counts[bucket]++;
            }
        }

        /// <summary>Queues the instanced draws of every non-empty bucket.</summary>
        public void Draw(Bounds worldBounds)
        {
            DrawCalls = 0;
            Triangles = 0;
            var colour = math.clamp(_lift.CabinColour, 0, _info.ColourOffsets.Length - 1);
            var offset = _info.ColourOffsets.Length > 0 ? _info.ColourOffsets[colour] : Vector2.zero;
            _body.SetVector(BaseMapSt, new Vector4(1f, 1f, offset.x, offset.y));
            DrawnColour = colour;
            DrawnOffset = offset;
            Materials = 3;
            for (var b = 0; b < Buckets; b++)
            {
                var count = _counts[b];
                if (count == 0)
                {
                    continue;
                }

                var lod = b % GondolaLiftModelInfo.LodCount;
                var doors = (GondolaDoorPose)(b / GondolaLiftModelInfo.LodCount);
                var mesh = _kit.Cabin(doors, lod);
                var shadows = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                Submit(new RenderParams(_info.Palette) { worldBounds = worldBounds, shadowCastingMode = shadows, receiveShadows = lod == 0 }, mesh, 0, count, b);
                Submit(new RenderParams(_info.Roof) { worldBounds = worldBounds, shadowCastingMode = shadows, receiveShadows = lod == 0 }, mesh, _kit.RoofSubmesh, count, b);
                Submit(new RenderParams(_info.Palette) { worldBounds = worldBounds, shadowCastingMode = shadows, receiveShadows = lod == 0, matProps = _body }, mesh, _kit.BodySubmesh, count, b);
                Submit(new RenderParams(_info.Glass) { worldBounds = worldBounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, mesh, _kit.WindowSubmesh, count, b);
            }
        }

        private void Submit(in RenderParams rp, Mesh mesh, int submesh, int count, int bucket)
        {
            if (submesh < 0 || submesh >= mesh.subMeshCount)
            {
                return;
            }

            Graphics.RenderMeshInstanced(rp, mesh, submesh, _matrices, count, bucket * _lift.CabinCount);
            DrawCalls++;
            Triangles += (int)mesh.GetIndexCount(submesh) / 3 * count;
        }
    }
}
