using System;
using Mogul.Simulation.Lifts.Detachable;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Detachable
{
    /// <summary>
    /// The chairs of one detachable chairlift, drawn with <see cref="Graphics.RenderMeshInstanced"/> (design §7).
    /// Twelve buckets: the six <see cref="DetachableChairPose"/>s × LOD (150 m switch). A Burst job maps each chair's
    /// virtual coordinate u to its place x on the loop with the track's closed-form zones, derives its bar and cover
    /// pose as <see cref="DetachableLift.PoseOf"/> does, and builds its matrix: at the grip, yawed to the horizontal
    /// travel direction, hanging plumb, swung by the lift's pendulum angle times the track's swing weight (0 on the
    /// rail). Each bucket draws the palette submesh, and the cover poses also the cover submesh on the transparent
    /// cover material.
    /// </summary>
    public sealed class DetachableChairDrawer : IDisposable
    {
        /// <summary>Chairs further than this from the camera use LOD1.</summary>
        public const float Lod1Distance = 150f;

        public const int Buckets = DetachableLiftModelInfo.PoseCount * DetachableLiftModelInfo.LodCount;

        private readonly DetachableLift _lift;
        private readonly DetachableLiftModelInfo.Kit _kit;
        private readonly Material _palette;
        private readonly Material _cover;
        private NativeArray<float3> _points;
        private NativeArray<double> _arc;
        private NativeArray<double4> _zones;
        private NativeArray<byte> _riders;
        private NativeArray<Matrix4x4> _matrices;
        private NativeArray<int> _counts;
        private NativeArray<double> _xOut;
        private NativeArray<int> _slots;
        private NativeArray<byte> _poseOut;

        public DetachableChairDrawer(DetachableLift lift, DetachableLiftModelInfo.Kit kit, Material palette, Material cover)
        {
            _lift = lift;
            _kit = kit;
            _palette = palette;
            _cover = cover;
            var loop = lift.Loop;
            _points = new NativeArray<float3>(loop.SampleCount, Allocator.Persistent);
            _arc = new NativeArray<double>(loop.SampleCount, Allocator.Persistent);
            for (var i = 0; i < loop.SampleCount; i++)
            {
                _points[i] = loop.SampleAt(i);
                _arc[i] = loop.ArcLengthAt(i);
            }

            var track = lift.Track;
            _zones = new NativeArray<double4>(track.ZoneCount, Allocator.Persistent);
            for (var i = 0; i < track.ZoneCount; i++)
            {
                var (x0, u0, kind, factor) = track.ZoneAt(i);
                _zones[i] = new double4(x0, u0, kind, factor);
            }

            var n = lift.ChairCount;
            _riders = new NativeArray<byte>(n, Allocator.Persistent);
            _matrices = new NativeArray<Matrix4x4>(n * Buckets, Allocator.Persistent);
            _counts = new NativeArray<int>(Buckets, Allocator.Persistent);
            _xOut = new NativeArray<double>(n, Allocator.Persistent);
            _slots = new NativeArray<int>(n, Allocator.Persistent);
            _poseOut = new NativeArray<byte>(n, Allocator.Persistent);
        }

        /// <summary>Bucket index of a pose and LOD.</summary>
        public static int Bucket(DetachableChairPose pose, int lod) => (int)pose * DetachableLiftModelInfo.LodCount + lod;

        /// <summary>Chairs in a bucket after the last <see cref="Prepare"/>.</summary>
        public int Count(int bucket) => _counts[bucket];

        /// <summary>The instance matrix of the n-th chair of a bucket (world space) after the last <see cref="Prepare"/>.</summary>
        public Matrix4x4 Matrix(int bucket, int n) => _matrices[bucket * _lift.ChairCount + n];

        /// <summary>The world matrix chair <paramref name="chair"/> was drawn with by the last <see cref="Prepare"/> (riders sit on it).</summary>
        public Matrix4x4 ChairMatrix(int chair) => _matrices[_slots[chair]];

        /// <summary>Where on the loop each chair was drawn by the last <see cref="Prepare"/>.</summary>
        public double DrawnX(int chair) => _xOut[chair];

        /// <summary>The pose each chair was drawn in by the last <see cref="Prepare"/>.</summary>
        public DetachableChairPose DrawnPose(int chair) => (DetachableChairPose)_poseOut[chair];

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
                var riders = _lift.RidersOn(i);
                _riders[i] = (byte)(riders == 0 ? 0 : _lift.WantsCover(i) ? 2 : 1);
            }

            var track = _lift.Track;
            var forward = _lift.Line.Frame.Forward;
            new PlaceChairsJob
            {
                Points = _points,
                Arc = _arc,
                Zones = _zones,
                Riders = _riders,
                Matrices = _matrices,
                Counts = _counts,
                XOut = _xOut,
                PoseOut = _poseOut,
                SlotOut = _slots,
                LoopLength = _lift.Loop.Length,
                VirtualLength = track.VirtualLength,
                Slow = (float)track.ZoneAt(0).Factor,
                A = track.RampA,
                B = track.RampB,
                Offset = _lift.InterpolatedOffset(alpha),
                Spacing = _lift.ChairSpacing,
                ChairCount = _lift.ChairCount,
                HasCovers = _lift.HasCovers,
                BarDownFrom = track.LoadLineX + DetachableLift.BarDownAfterLoad,
                BarDownTo = track.UnloadX - DetachableLift.BarUpBeforeUnload,
                CoverFrom = track.LoadLineX + DetachableLift.CoverCloseAfterLoad,
                CoverTo = track.UnloadX - DetachableLift.CoverOpenBeforeUnload,
                ReturnFrom = track.TopAttachX,
                ReturnTo = track.BaseDetachX,
                LocalToWorld = localToWorld,
                CameraLocal = localToWorld.inverse.MultiplyPoint3x4(cameraWorld),
                Lod1DistanceSq = Lod1Distance * Lod1Distance,
                ForceLod = forceLod,
                Swing = swingRadians,
                FallbackForward = new float3(forward.x, 0f, forward.y),
            }.Run();
        }

        /// <summary>
        /// Queues the instanced draws: per non-empty bucket one call for the chair (palette, shadows at LOD0) and, for
        /// the cover poses, one for the cover (transparent queue, no shadows).
        /// </summary>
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

                var lod = b % DetachableLiftModelInfo.LodCount;
                var pose = (DetachableChairPose)(b / DetachableLiftModelInfo.LodCount);
                var mesh = _kit.Chair(pose, lod);
                var chair = new RenderParams(_palette)
                {
                    worldBounds = worldBounds,
                    shadowCastingMode = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = lod == 0,
                };
                Submit(chair, mesh, 0, count, b);
                if (DetachableLiftModelInfo.Kit.HasCover(pose) && _kit.CoverSubmesh > 0 && _kit.CoverSubmesh < mesh.subMeshCount)
                {
                    var cover = new RenderParams(_cover)
                    {
                        worldBounds = worldBounds,
                        shadowCastingMode = ShadowCastingMode.Off,
                        receiveShadows = false,
                    };
                    Submit(cover, mesh, _kit.CoverSubmesh, count, b);
                }
            }
        }

        private void Submit(in RenderParams rp, Mesh mesh, int submesh, int count, int bucket)
        {
            Graphics.RenderMeshInstanced(rp, mesh, submesh, _matrices, count, bucket * _lift.ChairCount);
            DrawCalls++;
            Triangles += (int)mesh.GetIndexCount(submesh) / 3 * count;
        }

        public void Dispose()
        {
            if (_points.IsCreated)
            {
                _points.Dispose();
                _arc.Dispose();
                _zones.Dispose();
                _riders.Dispose();
                _matrices.Dispose();
                _counts.Dispose();
                _xOut.Dispose();
                _slots.Dispose();
                _poseOut.Dispose();
            }
        }

        [BurstCompile]
        private struct PlaceChairsJob : IJob
        {
            private const int RampUp = 1;
            private const int RampDown = 2;

            [ReadOnly] public NativeArray<float3> Points;
            [ReadOnly] public NativeArray<double> Arc;
            [ReadOnly] public NativeArray<double4> Zones;

            /// <summary>0 empty, 1 riders without cover wish, 2 riders who want the cover.</summary>
            [ReadOnly] public NativeArray<byte> Riders;

            public NativeArray<Matrix4x4> Matrices;
            public NativeArray<int> Counts;
            public NativeArray<double> XOut;
            public NativeArray<byte> PoseOut;
            public NativeArray<int> SlotOut;
            public double LoopLength;
            public double VirtualLength;
            public float Slow;
            public float A;
            public float B;
            public double Offset;
            public double Spacing;
            public int ChairCount;
            public bool HasCovers;
            public double BarDownFrom;
            public double BarDownTo;
            public double CoverFrom;
            public double CoverTo;
            public double ReturnFrom;
            public double ReturnTo;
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

                var up = new float3(0f, 1f, 0f);
                for (var i = 0; i < ChairCount; i++)
                {
                    var u = WrapU(Offset + i * Spacing);
                    var x = XOf(u, out var weight);
                    XOut[i] = x;
                    var k = Find(x);
                    var a = Points[k];
                    var c = Points[k + 1];
                    var t = (float)((x - Arc[k]) / math.max(Arc[k + 1] - Arc[k], 1e-9));
                    var grip = math.lerp(a, c, t);
                    var flat = new float3(c.x - a.x, 0f, c.z - a.z);
                    var lengthSq = math.lengthsq(flat);
                    var forward = lengthSq > 1e-8f ? flat * math.rsqrt(lengthSq) : FallbackForward;
                    var right = new float3(forward.z, 0f, -forward.x);

                    // Swing about the right axis, scaled by how free the chair is to swing here.
                    math.sincos(Swing * weight, out var sin, out var cos);
                    var hangerUp = up * cos - forward * sin;
                    var hangerForward = forward * cos + up * sin;
                    var pose = PoseOf(Riders[i], x);
                    PoseOut[i] = (byte)pose;
                    var lod = ForceLod >= 0 ? ForceLod : math.distancesq(grip, CameraLocal) > Lod1DistanceSq ? 1 : 0;
                    var bucket = (int)pose * DetachableLiftModelInfo.LodCount + lod;
                    var local = new float4x4(new float4(right, 0f), new float4(hangerUp, 0f), new float4(hangerForward, 0f), new float4(grip, 1f));
                    SlotOut[i] = bucket * ChairCount + Counts[bucket];
                    Matrices[bucket * ChairCount + Counts[bucket]] = math.mul(LocalToWorld, local);
                    Counts[bucket]++;
                }
            }

            /// <summary>As DetachableLift.PoseOf: the bar with riders on the loaded stretch, the cover as fitted and wanted.</summary>
            private DetachableChairPose PoseOf(byte riders, double x)
            {
                var bar = riders > 0 && x >= BarDownFrom && x < BarDownTo;
                if (!HasCovers)
                {
                    return bar ? DetachableChairPose.BarDown : DetachableChairPose.BarUp;
                }

                var closed = (x >= ReturnFrom && x < ReturnTo) || (riders == 2 && x >= CoverFrom && x < CoverTo);
                if (closed)
                {
                    return bar ? DetachableChairPose.BarDownCoverClosed : DetachableChairPose.BarUpCoverClosed;
                }

                return bar ? DetachableChairPose.BarDownCoverOpen : DetachableChairPose.BarUpCoverOpen;
            }

            private double WrapU(double u)
            {
                u %= VirtualLength;
                return u < 0 ? u + VirtualLength : u;
            }

            /// <summary>DetachableTrack.XOf and SwingWeight in one pass over the zones.</summary>
            private double XOf(double u, out float weight)
            {
                var z = Zones.Length - 1;
                for (var i = 0; i < Zones.Length - 1; i++)
                {
                    if (u < Zones[i + 1].y)
                    {
                        z = i;
                        break;
                    }
                }

                var zone = Zones[z];
                var x0 = zone.x;
                var x1 = z + 1 < Zones.Length ? Zones[z + 1].x : LoopLength;
                var v = u - zone.y;
                var kind = (int)zone.z;
                double x;
                if (kind == RampUp)
                {
                    var f = Slow + B * v / 2.0;
                    x = x0 + (f * f - A) / B;
                }
                else if (kind == RampDown)
                {
                    var f = 1.0 - B * v / 2.0;
                    x = x0 + (1.0 - f * f) / B;
                }
                else
                {
                    x = x0 + v * zone.w;
                }

                var s = (float)((x - x0) / math.max(x1 - x0, 1e-9));
                weight = kind == RampUp ? math.smoothstep(0f, 1f, s)
                    : kind == RampDown ? math.smoothstep(0f, 1f, 1f - s)
                    : zone.w == 1.0 ? 1f : 0f;
                return x;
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
