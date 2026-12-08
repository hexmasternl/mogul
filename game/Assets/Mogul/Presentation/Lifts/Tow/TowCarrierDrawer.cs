using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// The carriers of one running tow lift, drawn with <see cref="Graphics.RenderMeshInstanced"/> (design §6–7).
    /// Each carrier hangs along -Y from its clamp on the cable, turned to the cable direction. Empty carriers use
    /// the one-piece empty pose. Ridden carriers (up side only) tilt 20° down-line and pull the rod or cord out so
    /// the disc or bar rides <see cref="RiderHeight"/> above the ground under it; since only the rod stretches they
    /// are drawn as three instanced pieces (head, rod, end) that keep their size. Two LOD buckets by distance.
    /// </summary>
    public sealed class TowCarrierDrawer
    {
        /// <summary>Carriers further than this from the camera use LOD1 (design §7).</summary>
        public const float Lod1Distance = 150f;

        /// <summary>Spring box bottom below the clamp (tow_kit.SPRING_BOX_BOTTOM).</summary>
        public const float SpringBoxBottom = 0.75f;

        /// <summary>Disc or bar above the ground when ridden (tow_kit.RIDER_HEIGHT; spec 0.6–0.9 m).</summary>
        public const float RiderHeight = 0.75f;

        /// <summary>Ridden hangers lean back down the line by this much.</summary>
        public const float RiddenTiltDeg = 20f;

        /// <summary>Shortest rod or cord drawn (m), for a cable that comes very close to the ground.</summary>
        public const float MinRod = 0.05f;

        private const int Buckets = 2;

        private readonly TowLift _lift;
        private readonly TowLiftPrefabSet.Kit _kit;
        private readonly Material _material;
        private readonly ITowTerrain _terrain;
        private readonly float _endDrop;
        private readonly Matrix4x4[][] _empty = new Matrix4x4[Buckets][];
        private readonly Matrix4x4[][] _heads = new Matrix4x4[Buckets][];
        private readonly Matrix4x4[][] _rods = new Matrix4x4[Buckets][];
        private readonly Matrix4x4[][] _ends = new Matrix4x4[Buckets][];
        private readonly int[] _emptyCount = new int[Buckets];
        private readonly int[] _riddenCount = new int[Buckets];
        private readonly float[] _ridingHeights;
        private readonly Vector3[] _ridingPoints;
        private readonly Vector3[] _ridingForwards;
        private Vector3 _lastForward = Vector3.forward;

        /// <param name="terrain">Ground under ridden carriers; without it the rod is set for a 6 m cable.</param>
        public TowCarrierDrawer(TowLift lift, TowLiftPrefabSet.Kit kit, Material material, ITowTerrain terrain)
        {
            _lift = lift;
            _kit = kit;
            _material = material;
            _terrain = terrain;
            _endDrop = lift.Type.Id == TowLiftCatalogue.ButtonId ? 0.085f : 0.5f; // tow_kit.end_drop: disc centre / bar
            for (var b = 0; b < Buckets; b++)
            {
                _empty[b] = new Matrix4x4[lift.CarrierCount];
                _heads[b] = new Matrix4x4[lift.CarrierCount];
                _rods[b] = new Matrix4x4[lift.CarrierCount];
                _ends[b] = new Matrix4x4[lift.CarrierCount];
            }

            _ridingHeights = new float[lift.CarrierCount];
            _ridingPoints = new Vector3[lift.CarrierCount];
            _ridingForwards = new Vector3[lift.CarrierCount];
        }

        /// <summary>Carriers placed by the last <see cref="Prepare"/> (all of them).</summary>
        public int InstanceCount { get; private set; }

        /// <summary>Empty carriers per LOD bucket after the last <see cref="Prepare"/>.</summary>
        public int EmptyCount(int bucket) => _emptyCount[bucket];

        /// <summary>Ridden carriers per LOD bucket after the last <see cref="Prepare"/>.</summary>
        public int RiddenCount(int bucket) => _riddenCount[bucket];

        /// <summary>Height of each ridden carrier's disc or bar above the ground at the last prepare (NaN if not ridden).</summary>
        public float RidingHeight(int carrier) => _ridingHeights[carrier];

        /// <summary>
        /// The world riding point (disc or bar middle) of a ridden carrier at the last <see cref="Prepare"/>, and its
        /// horizontal travel direction (game-play-real-time-motion design §3): riders are drawn on it. False when the
        /// carrier was drawn empty.
        /// </summary>
        public bool TryRidingPoint(int carrier, out Vector3 world, out Vector3 forward)
        {
            world = _ridingPoints[carrier];
            forward = _ridingForwards[carrier];
            return !float.IsNaN(_ridingHeights[carrier]);
        }

        /// <summary>RenderMeshInstanced calls made by the last <see cref="Draw"/>.</summary>
        public int DrawCalls { get; private set; }

        /// <summary>Triangles submitted by the last <see cref="Draw"/>.</summary>
        public int Triangles { get; private set; }

        /// <summary>
        /// Places every carrier for this frame. <paramref name="localToWorld"/> maps the lift's altitude frame
        /// to the world; <paramref name="forceLod"/> (0 or 1) overrides the distance buckets.
        /// </summary>
        public void Prepare(Matrix4x4 localToWorld, Vector3 cameraWorld, float alpha, int forceLod = -1)
        {
            var path = _lift.Path;
            var cameraLocal = localToWorld.inverse.MultiplyPoint3x4(cameraWorld);
            System.Array.Clear(_emptyCount, 0, Buckets);
            System.Array.Clear(_riddenCount, 0, Buckets);
            // The lift view only moves its root (Y = -ValleyFloor), so matrices are built directly with the offset
            // added; any other transform falls back to a full multiply.
            var translationOnly = localToWorld.m00 == 1f && localToWorld.m11 == 1f && localToWorld.m22 == 1f
                                  && localToWorld.m01 == 0f && localToWorld.m02 == 0f && localToWorld.m10 == 0f
                                  && localToWorld.m12 == 0f && localToWorld.m20 == 0f && localToWorld.m21 == 0f;
            var offset = new Vector3(localToWorld.m03, localToWorld.m13, localToWorld.m23);
            var sin = math.sin(math.radians(RiddenTiltDeg));
            var cos = math.cos(math.radians(RiddenTiltDeg));
            var up = Vector3.up;
            for (var i = 0; i < _lift.CarrierCount; i++)
            {
                var point = path.Evaluate(_lift.CarrierArcLength(i, alpha));
                Vector3 clamp = point.Position;

                // Yaw only: forward is the cable direction on the ground, right = up x forward.
                var fx = point.Tangent.x;
                var fz = point.Tangent.z;
                var lengthSq = fx * fx + fz * fz;
                Vector3 forward;
                if (lengthSq > 1e-6f)
                {
                    var inv = 1f / math.sqrt(lengthSq);
                    forward = new Vector3(fx * inv, 0f, fz * inv);
                    _lastForward = forward;
                }
                else
                {
                    forward = _lastForward;
                }

                var right = new Vector3(forward.z, 0f, -forward.x);
                var bucket = forceLod >= 0 ? forceLod : (clamp - cameraLocal).sqrMagnitude > Lod1Distance * Lod1Distance ? 1 : 0;
                _ridingHeights[i] = float.NaN;
                if (!(_lift.IsRidden(i) && point.Side == TowCableSide.Up))
                {
                    _empty[bucket][_emptyCount[bucket]++] = Place(right, up, forward, clamp);
                    continue;
                }

                // Leaning 20° back down the line: rotate about the carrier's right axis.
                var hangerUp = up * cos + forward * sin;
                var hangerForward = forward * cos - up * sin;
                var down = -hangerUp;
                var reach = HangerReach(clamp, down);
                var rod = math.max(MinRod, reach - _endDrop - SpringBoxBottom);
                var n = _riddenCount[bucket]++;
                _heads[bucket][n] = Place(right, hangerUp, hangerForward, clamp);
                _rods[bucket][n] = Place(right, hangerUp * rod, hangerForward, clamp + down * SpringBoxBottom);
                _ends[bucket][n] = Place(right, hangerUp, hangerForward, clamp + down * (SpringBoxBottom + rod));
                var riding = clamp + down * (SpringBoxBottom + rod + _endDrop);
                _ridingHeights[i] = riding.y - Ground(riding);
                _ridingPoints[i] = localToWorld.MultiplyPoint3x4(riding);
                _ridingForwards[i] = localToWorld.MultiplyVector(forward).normalized;
            }

            InstanceCount = _lift.CarrierCount;

            Matrix4x4 Place(Vector3 x, Vector3 y, Vector3 z, Vector3 p)
            {
                if (!translationOnly)
                {
                    return localToWorld * new Matrix4x4(x, y, z, new Vector4(p.x, p.y, p.z, 1f));
                }

                return new Matrix4x4(x, y, z, new Vector4(p.x + offset.x, p.y + offset.y, p.z + offset.z, 1f));
            }
        }

        /// <summary>Distance along the hanger from the clamp to the riding point that puts it RiderHeight above the ground.</summary>
        private float HangerReach(Vector3 clamp, Vector3 down)
        {
            if (_terrain == null)
            {
                return (6f - RiderHeight) / -down.y;
            }

            // The riding point trails behind the clamp, so the ground is read there; two passes settle it on a slope.
            var reach = (clamp.y - _terrain.AltitudeAt(clamp.x, clamp.z) - RiderHeight) / -down.y;
            for (var pass = 0; pass < 2; pass++)
            {
                var riding = clamp + down * reach;
                reach = (clamp.y - Ground(riding) - RiderHeight) / -down.y;
            }

            return reach;
        }

        private float Ground(Vector3 local) => _terrain != null ? _terrain.AltitudeAt(local.x, local.z) : local.y - RiderHeight;

        /// <summary>Queues the instanced draws: per bucket, one call for the empty pose and one per ridden piece.</summary>
        public void Draw(Bounds worldBounds)
        {
            DrawCalls = 0;
            Triangles = 0;
            for (var b = 0; b < Buckets; b++)
            {
                var rp = new RenderParams(_material)
                {
                    worldBounds = worldBounds,
                    shadowCastingMode = b == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = b == 0,
                };
                Submit(rp, _kit.CarrierEmpty[b], _empty[b], _emptyCount[b]);
                Submit(rp, _kit.CarrierHead[b], _heads[b], _riddenCount[b]);
                Submit(rp, _kit.CarrierRod[b], _rods[b], _riddenCount[b]);
                Submit(rp, _kit.CarrierEnd[b], _ends[b], _riddenCount[b]);
            }
        }

        private void Submit(in RenderParams rp, Mesh mesh, Matrix4x4[] matrices, int count)
        {
            if (count == 0)
            {
                return;
            }

            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                Graphics.RenderMeshInstanced(rp, mesh, s, matrices, count);
                DrawCalls++;
                Triangles += (int)mesh.GetIndexCount(s) / 3 * count;
            }
        }
    }
}
