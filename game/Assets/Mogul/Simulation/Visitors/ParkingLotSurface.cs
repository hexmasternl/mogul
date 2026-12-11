using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The raised surface of a parking lot (game-play-parking-lot-upgrade design D3). The lot is a grid of cells of at
    /// most 5 m (at least 8 × 5). Each vertex lies 0.5 m above the highest ground of the cells around it, where a cell's
    /// ground is sampled every metre or closer, so the surface (a convex mix of its corners inside each cell) is at least
    /// 0.5 m above every sampled ground point. The inner 4 m of the entry road is a ramp from the ground up to the
    /// surface at the front edge. Altitudes are map altitudes; the simulation keeps them only for presentation.
    /// </summary>
    public sealed class ParkingLotSurface
    {
        public const float MaxCellM = 5f;
        public const int MinCellsX = 8;
        public const int MinCellsZ = 5;

        private readonly HeightField _field;
        private readonly float[] _vertices;

        private ParkingLotSurface(HeightField field, float2 centre, float yawDegrees, float2 sizeM)
        {
            _field = field;
            Centre = centre;
            YawDegrees = yawDegrees;
            SizeM = sizeM;
            CellsX = math.max(MinCellsX, (int)math.ceil(sizeM.x / MaxCellM - 1e-4f));
            CellsZ = math.max(MinCellsZ, (int)math.ceil(sizeM.y / MaxCellM - 1e-4f));
            var cellMax = new float[CellsX * CellsZ];
            var cw = sizeM.x / CellsX;
            var cd = sizeM.y / CellsZ;
            var nx = (int)math.ceil(cw) + 1;
            var nz = (int)math.ceil(cd) + 1;
            for (var cj = 0; cj < CellsZ; cj++)
            {
                for (var ci = 0; ci < CellsX; ci++)
                {
                    var max = float.MinValue;
                    for (var sj = 0; sj < nz; sj++)
                    {
                        for (var si = 0; si < nx; si++)
                        {
                            var local = new float2(-sizeM.x * 0.5f + (ci + si / (float)(nx - 1)) * cw, -sizeM.y * 0.5f + (cj + sj / (float)(nz - 1)) * cd);
                            max = math.max(max, GroundAltitudeAt(ToWorld(local)));
                        }
                    }

                    cellMax[cj * CellsX + ci] = max;
                }
            }

            _vertices = new float[(CellsX + 1) * (CellsZ + 1)];
            for (var j = 0; j <= CellsZ; j++)
            {
                for (var i = 0; i <= CellsX; i++)
                {
                    var max = float.MinValue;
                    for (var dj = -1; dj <= 0; dj++)
                    {
                        for (var di = -1; di <= 0; di++)
                        {
                            var ci = i + di;
                            var cj = j + dj;
                            if (ci >= 0 && ci < CellsX && cj >= 0 && cj < CellsZ)
                            {
                                max = math.max(max, cellMax[cj * CellsX + ci]);
                            }
                        }
                    }

                    _vertices[j * (CellsX + 1) + i] = max + InfrastructureTuning.LotRaiseM;
                }
            }
        }

        /// <summary>The surface of a lot at <paramref name="centre"/> over <paramref name="field"/> (flat ground at 0 when null).</summary>
        public static ParkingLotSurface Of(HeightField field, float2 centre, float yawDegrees, float2 sizeM) =>
            new ParkingLotSurface(field, centre, yawDegrees, sizeM);

        /// <summary>The surface of a built lot.</summary>
        public static ParkingLotSurface Of(HeightField field, BuiltParkingLot lot) => Of(field, lot.Centre, lot.YawDegrees, lot.SizeM);

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 SizeM { get; }

        public int CellsX { get; }

        public int CellsZ { get; }

        /// <summary>The map altitude of grid vertex (<paramref name="i"/>, <paramref name="j"/>), i along x, j along z.</summary>
        public float VertexAltitude(int i, int j) => _vertices[j * (CellsX + 1) + i];

        /// <summary>The lot frame position of grid vertex (<paramref name="i"/>, <paramref name="j"/>).</summary>
        public float2 VertexLocal(int i, int j) => new float2((i / (float)CellsX - 0.5f) * SizeM.x, (j / (float)CellsZ - 0.5f) * SizeM.y);

        /// <summary>The ground's map altitude at a map point (0 without a field).</summary>
        public float GroundAltitudeAt(float2 world) => _field != null ? _field.AltitudeAt(world.x, world.y) : 0f;

        /// <summary>The map point of a point in the lot's frame.</summary>
        public float2 ToWorld(float2 local) => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, local);

        /// <summary>The surface altitude at a point in the lot's frame (clamped to the lot), as the mesh's triangles draw it.</summary>
        public float SurfaceAltitudeAtLocal(float2 local)
        {
            var u = math.clamp((local.x / SizeM.x + 0.5f) * CellsX, 0f, CellsX);
            var v = math.clamp((local.y / SizeM.y + 0.5f) * CellsZ, 0f, CellsZ);
            var i = math.min((int)math.floor(u), CellsX - 1);
            var j = math.min((int)math.floor(v), CellsZ - 1);
            var fu = u - i;
            var fv = v - j;
            var a = VertexAltitude(i, j);
            var b = VertexAltitude(i + 1, j);
            var c = VertexAltitude(i, j + 1);
            var d = VertexAltitude(i + 1, j + 1);
            // Triangles (a, c, b) and (b, c, d), split along the b–c diagonal.
            return fu + fv <= 1f
                ? a + (b - a) * fu + (c - a) * fv
                : d + (c - d) * (1f - fu) + (b - d) * (1f - fv);
        }

        /// <summary>The surface altitude at a map point on the lot.</summary>
        public float SurfaceAltitudeAt(float2 world) => SurfaceAltitudeAtLocal(ToLocal(world));

        /// <summary>The surface altitude at the middle of the front edge, where the ramp meets the lot.</summary>
        public float FrontAltitude => SurfaceAltitudeAtLocal(new float2(0f, SizeM.y * 0.5f));

        /// <summary>
        /// Where a car drives: the surface on the lot, the ramp on the inner 4 m of the entry road (from the ground at its
        /// foot up to the surface at the front edge), and the ground elsewhere.
        /// </summary>
        public float DriveAltitudeAt(float2 world)
        {
            var local = ToLocal(world);
            var half = SizeM * 0.5f;
            if (math.abs(local.x) <= half.x + 1e-3f && math.abs(local.y) <= half.y + 1e-3f)
            {
                return SurfaceAltitudeAtLocal(local);
            }

            var ramp = InfrastructureTuning.LotRampM;
            var along = local.y - half.y;
            if (math.abs(local.x) <= RoadNetwork.Width * 0.5f + 1e-3f && along >= 0f && along <= ramp)
            {
                return RampAltitude(along / ramp);
            }

            return GroundAltitudeAt(world);
        }

        /// <summary>The ramp's altitude at <paramref name="t"/> (0 at the front edge, 1 at its foot), never below the ground.</summary>
        public float RampAltitude(float t)
        {
            var half = SizeM.y * 0.5f;
            var ramp = InfrastructureTuning.LotRampM;
            var foot = GroundAltitudeAt(ToWorld(new float2(0f, half + ramp)));
            var line = math.lerp(FrontAltitude, foot, math.saturate(t));
            var ground = GroundAltitudeAt(ToWorld(new float2(0f, half + ramp * math.saturate(t))));
            return math.max(line, ground);
        }

        private float2 ToLocal(float2 world)
        {
            var d = world - Centre;
            var yaw = math.radians(YawDegrees);
            var right = new float2(math.cos(yaw), -math.sin(yaw));
            var forward = new float2(math.sin(yaw), math.cos(yaw));
            return new float2(math.dot(d, right), math.dot(d, forward));
        }
    }
}
