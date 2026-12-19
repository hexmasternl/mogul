using System;
using Mogul.Simulation.Lifts.Chair;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>
    /// The chairs of one running chairlift, drawn with <see cref="Graphics.RenderMeshInstanced"/> (chair design §7).
    /// Four buckets: bar pose (up/down) × LOD (150 m switch). Each chair sits at its grip on the cable, yawed to the
    /// horizontal travel direction and hanging plumb (no pitch on steep spans), then swung about its grip's right
    /// axis by the lift's pendulum angle. The matrices are filled by a Burst job from a copy of the cable samples.
    /// The material is the model info's shared palette detail material (MogulPaletteDetail, instancing on): the
    /// detailed chairs carry its Detail UV and baked AO colour, and one material keeps every bucket instanced
    /// (game-art-detail-chair-lifts 5.3).
    /// </summary>
    public sealed class ChairDrawer : IDisposable
    {
        /// <summary>Chairs further than this from the camera use LOD1.</summary>
        public const float Lod1Distance = 150f;

        public const int Buckets = 4;

        private readonly ChairLift _lift;
        private readonly ChairLiftModelInfo.Kit _kit;
        private readonly Material _material;
        private NativeArray<float3> _points;
        private NativeArray<double> _arc;
        private NativeArray<byte> _riders;
        private NativeArray<Matrix4x4> _matrices;
        private NativeArray<int> _counts;
        private NativeArray<double> _arcOut;
        private NativeArray<int> _slots;

        public ChairDrawer(ChairLift lift, ChairLiftModelInfo.Kit kit, Material material)
        {
            _lift = lift;
            _kit = kit;
            _material = material;
            var loop = lift.Loop;
            _points = new NativeArray<float3>(loop.SampleCount, Allocator.Persistent);
            _arc = new NativeArray<double>(loop.SampleCount, Allocator.Persistent);
            for (var i = 0; i < loop.SampleCount; i++)
            {
                _points[i] = loop.SampleAt(i);
                _arc[i] = loop.ArcLengthAt(i);
            }

            _riders = new NativeArray<byte>(lift.ChairCount, Allocator.Persistent);
            _matrices = new NativeArray<Matrix4x4>(lift.ChairCount * Buckets, Allocator.Persistent);
            _counts = new NativeArray<int>(Buckets, Allocator.Persistent);
            _arcOut = new NativeArray<double>(lift.ChairCount, Allocator.Persistent);
            _slots = new NativeArray<int>(lift.ChairCount, Allocator.Persistent);
        }

        /// <summary>Bucket index of a pose and LOD.</summary>
        public static int Bucket(bool barDown, int lod) => (barDown ? 2 : 0) + lod;

        /// <summary>Chairs in a bucket after the last <see cref="Prepare"/>.</summary>
        public int Count(int bucket) => _counts[bucket];

        /// <summary>The instance matrix of the n-th chair of a bucket (world space) after the last <see cref="Prepare"/>.</summary>
        public Matrix4x4 Matrix(int bucket, int n) => _matrices[bucket * _lift.ChairCount + n];

        /// <summary>The world matrix chair <paramref name="chair"/> was drawn with by the last <see cref="Prepare"/> (riders sit on it).</summary>
        public Matrix4x4 ChairMatrix(int chair) => _matrices[_slots[chair]];

        /// <summary>Arc length each chair was drawn at by the last <see cref="Prepare"/>.</summary>
        public double DrawnArcLength(int chair) => _arcOut[chair];

        /// <summary>RenderMeshInstanced calls made by the last <see cref="Draw"/>.</summary>
        public int DrawCalls { get; private set; }

        /// <summary>Triangles submitted by the last <see cref="Draw"/>.</summary>
        public int Triangles { get; private set; }

        /// <summary>
        /// Places every chair for this frame: <paramref name="localToWorld"/> maps the lift's altitude frame to the
        /// world, <paramref name="swingRadians"/> is the pendulum angle (positive: seats swing forward), and
        /// <paramref name="forceLod"/> (0 or 1) overrides the distance buckets.
        /// </summary>
        public void Prepare(Matrix4x4 localToWorld, Vector3 cameraWorld, float alpha, float swingRadians, int forceLod = -1)
        {
            for (var i = 0; i < _lift.ChairCount; i++)
            {
                _riders[i] = (byte)_lift.RidersOn(i);
            }

            var path = _lift.Path;
            var forward = _lift.Line.Frame.Forward;
            new PlaceChairsJob
            {
                Points = _points,
                Arc = _arc,
                Riders = _riders,
                Matrices = _matrices,
                Counts = _counts,
                ArcOut = _arcOut,
                SlotOut = _slots,
                LoopLength = _lift.Loop.Length,
                Offset = _lift.InterpolatedOffset(alpha),
                Spacing = _lift.ChairSpacing,
                ChairCount = _lift.ChairCount,
                BarDownFrom = path.LoadLine + ChairLift.BarDownAfterLoad,
                BarDownTo = path.UnloadPoint - ChairLift.BarUpBeforeUnload,
                LocalToWorld = localToWorld,
                CameraLocal = localToWorld.inverse.MultiplyPoint3x4(cameraWorld),
                Lod1DistanceSq = Lod1Distance * Lod1Distance,
                ForceLod = forceLod,
                Swing = swingRadians,
                FallbackForward = new float3(forward.x, 0f, forward.y),
            }.Run();
        }

        /// <summary>Queues the instanced draws: one call per non-empty bucket (per sub-mesh).</summary>
        public void Draw(Bounds worldBounds)
        {
            DrawCalls = 0;
            Triangles = 0;
            for (var b = 0; b < Buckets; b++)
            {
                var count = _counts[b];
                if (count == 0)
                {
                    continue;
                }

                var lod = b & 1;
                var mesh = (b & 2) != 0 ? _kit.ChairBarDown[lod] : _kit.ChairBarUp[lod];
                var rp = new RenderParams(_material)
                {
                    worldBounds = worldBounds,
                    shadowCastingMode = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = lod == 0,
                };
                for (var s = 0; s < mesh.subMeshCount; s++)
                {
                    Graphics.RenderMeshInstanced(rp, mesh, s, _matrices, count, b * _lift.ChairCount);
                    DrawCalls++;
                    Triangles += (int)mesh.GetIndexCount(s) / 3 * count;
                }
            }
        }

        public void Dispose()
        {
            if (_points.IsCreated)
            {
                _points.Dispose();
                _arc.Dispose();
                _riders.Dispose();
                _matrices.Dispose();
                _counts.Dispose();
                _arcOut.Dispose();
                _slots.Dispose();
            }
        }

        [BurstCompile]
        private struct PlaceChairsJob : IJob
        {
            [ReadOnly] public NativeArray<float3> Points;
            [ReadOnly] public NativeArray<double> Arc;
            [ReadOnly] public NativeArray<byte> Riders;
            public NativeArray<Matrix4x4> Matrices;
            public NativeArray<int> Counts;
            public NativeArray<double> ArcOut;
            public NativeArray<int> SlotOut;
            public double LoopLength;
            public double Offset;
            public double Spacing;
            public int ChairCount;
            public double BarDownFrom;
            public double BarDownTo;
            public float4x4 LocalToWorld;
            public float3 CameraLocal;
            public float Lod1DistanceSq;
            public int ForceLod;
            public float Swing;
            public float3 FallbackForward;

            public void Execute()
            {
                for (var b = 0; b < Buckets; b++)
                {
                    Counts[b] = 0;
                }

                math.sincos(Swing, out var sin, out var cos);
                var up = new float3(0f, 1f, 0f);
                for (var i = 0; i < ChairCount; i++)
                {
                    var s = Wrap(Offset + i * Spacing);
                    ArcOut[i] = s;
                    var k = Find(s);
                    var a = Points[k];
                    var c = Points[k + 1];
                    var t = (float)((s - Arc[k]) / math.max(Arc[k + 1] - Arc[k], 1e-9));
                    var grip = math.lerp(a, c, t);
                    var flat = new float3(c.x - a.x, 0f, c.z - a.z);
                    var lengthSq = math.lengthsq(flat);
                    var forward = lengthSq > 1e-8f ? flat * math.rsqrt(lengthSq) : FallbackForward;
                    var right = new float3(forward.z, 0f, -forward.x);

                    // Swing about the right axis: the hanger's down vector leans towards the travel direction.
                    var hangerUp = up * cos - forward * sin;
                    var hangerForward = forward * cos + up * sin;
                    var barDown = Riders[i] > 0 && s >= BarDownFrom && s < BarDownTo;
                    var lod = ForceLod >= 0 ? ForceLod : math.distancesq(grip, CameraLocal) > Lod1DistanceSq ? 1 : 0;
                    var bucket = Bucket(barDown, lod);
                    var local = new float4x4(new float4(right, 0f), new float4(hangerUp, 0f), new float4(hangerForward, 0f), new float4(grip, 1f));
                    SlotOut[i] = bucket * ChairCount + Counts[bucket];
                    Matrices[bucket * ChairCount + Counts[bucket]] = math.mul(LocalToWorld, local);
                    Counts[bucket]++;
                }
            }

            private double Wrap(double s)
            {
                s %= LoopLength;
                return s < 0 ? s + LoopLength : s;
            }

            private int Find(double s)
            {
                int lo = 0, hi = Arc.Length - 1;
                while (hi - lo > 1)
                {
                    var mid = (lo + hi) >> 1;
                    if (Arc[mid] <= s)
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid;
                    }
                }

                return lo;
            }
        }
    }
}
