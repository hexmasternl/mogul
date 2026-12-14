using System;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>Why a venue placement is refused, in order of priority; the build tool turns it into text.</summary>
    public enum VenuePlacementIssue
    {
        None,
        OutsideMap,
        OutsideValley,
        TooSteep,
        TooUneven,

        /// <summary>The full footprint overlaps a built slope's path (game-play-food-drink-catalogue-expansion design §6).</summary>
        OnSlope,

        /// <summary>A slopeside design without a slope that runs to the valley within 30 m (design §6).</summary>
        NoValleySlopeNearby,

        /// <summary>The full footprint overlaps another building (the session's check).</summary>
        SpaceTaken,

        /// <summary>Part of the footprint lies outside the play area (the session's check).</summary>
        OutsidePlayArea,
    }

    /// <summary>
    /// One support pole under a mountain venue (design §3). The top is the underside of the floor and terrace deck
    /// (<see cref="VenuePlacementResult.FloorAltitude"/>); the foot is embedded below the terrain.
    /// </summary>
    public readonly struct VenuePole
    {
        public VenuePole(float2 localPosition, float2 position, float groundAltitude, float topAltitude, float footAltitude, bool hidden, int braceTo)
        {
            LocalPosition = localPosition;
            Position = position;
            GroundAltitude = groundAltitude;
            TopAltitude = topAltitude;
            FootAltitude = footAltitude;
            Hidden = hidden;
            BraceTo = braceTo;
        }

        /// <summary>Position in the venue's local frame (origin at the full footprint centre, front +Z).</summary>
        public float2 LocalPosition { get; }

        /// <summary>Position on the map (X, Z).</summary>
        public float2 Position { get; }

        /// <summary>Terrain altitude directly under the pole.</summary>
        public float GroundAltitude { get; }

        public float TopAltitude { get; }

        /// <summary>Ground altitude minus <see cref="VenuePlacement.PoleEmbedM"/>.</summary>
        public float FootAltitude { get; }

        /// <summary>True when the ground nearly reaches the floor, so no pole shows.</summary>
        public bool Hidden { get; }

        /// <summary>Index of the neighbouring pole this one is cross-braced to, or -1 (only poles over 4 m visible are braced).</summary>
        public int BraceTo { get; }

        /// <summary>Length of pole above the terrain.</summary>
        public float VisibleLength => TopAltitude - GroundAltitude;

        public float Length => TopAltitude - FootAltitude;
    }

    public readonly struct VenuePlacementResult
    {
        public VenuePlacementResult(VenuePlacementIssue issue, VenuePlacementClass placementClass, float floorAltitude, float minGroundAltitude,
            float2[] outline, VenuePole[] poles, int[] trees = null)
        {
            Trees = trees ?? Array.Empty<int>();
            Issue = issue;
            PlacementClass = placementClass;
            FloorAltitude = floorAltitude;
            MinGroundAltitude = minGroundAltitude;
            Outline = outline ?? Array.Empty<float2>();
            Poles = poles ?? Array.Empty<VenuePole>();
        }

        public bool IsValid => Issue == VenuePlacementIssue.None;

        /// <summary>Indices (ascending) of the standing trees inside the full footprint; building removes them (the session's check fills it).</summary>
        public int[] Trees { get; }

        /// <summary>The same result with another issue.</summary>
        public VenuePlacementResult WithIssue(VenuePlacementIssue issue) =>
            new VenuePlacementResult(issue, PlacementClass, FloorAltitude, MinGroundAltitude, Outline, Poles, Trees);

        /// <summary>The same result with the trees inside the footprint.</summary>
        public VenuePlacementResult WithTrees(int[] trees) =>
            new VenuePlacementResult(Issue, PlacementClass, FloorAltitude, MinGroundAltitude, Outline, Poles, trees);

        public VenuePlacementIssue Issue { get; }

        public VenuePlacementClass PlacementClass { get; }

        /// <summary>Altitude of the building floor and terrace deck: the highest terrain sample under the full footprint.</summary>
        public float FloorAltitude { get; }

        /// <summary>The lowest terrain sample under the full footprint.</summary>
        public float MinGroundAltitude { get; }

        /// <summary>Bottom of the stone plinth of a valley venue: <see cref="VenuePlacement.PlinthEmbedM"/> below the lowest sample.</summary>
        public float PlinthBottomAltitude => MinGroundAltitude - VenuePlacement.PlinthEmbedM;

        /// <summary>
        /// The full footprint's 4 corners on the map (X, Z): front-left, front-right, back-right, back-left. The plinth
        /// of a valley venue runs along it. Also returned for invalid placements so a preview can show it.
        /// </summary>
        public float2[] Outline { get; }

        /// <summary>Support poles of a mountain venue (empty for valley venues and off-map placements).</summary>
        public VenuePole[] Poles { get; }
    }

    /// <summary>
    /// Where a food and drink building may stand (assets-restaurants-and-bars design §2–3). One solver for both
    /// placement classes: the full footprint (building and terrace) on the map, valley designs wholly in the valley,
    /// every 1 m sample no steeper than the class limit over a 2 m baseline, and no more than the class drop between
    /// the highest and lowest sample. The floor sits at the highest sample; valley venues stand on a plinth, mountain
    /// venues on a braced pole grid. Pure and deterministic; allocates only the result.
    /// </summary>
    public static class VenuePlacement
    {
        public const float SampleStepM = 1f;

        /// <summary>Steepness is measured between the neighbouring samples on either side: 2 sample steps.</summary>
        public const float SteepnessBaselineM = 2f * SampleStepM;

        public const float ValleyMaxSteepnessDegrees = 5f;
        public const float ValleyMaxDropM = 1.5f;
        public const float MountainMaxSteepnessDegrees = 35f;
        public const float MountainMaxDropM = 15f;

        /// <summary>The valley plinth reaches this far below the lowest terrain sample.</summary>
        public const float PlinthEmbedM = 0.3f;

        public const float PoleMaxSpacingM = 4f;
        public const float PoleInsetM = 0.3f;
        public const float PoleEmbedM = 0.5f;
        public const float PoleHiddenBelowM = 0.05f;

        /// <summary>Poles with more visible length than this are cross-braced to a neighbour.</summary>
        public const float BraceAboveM = 4f;

        [ThreadStatic] private static float[] _scratch;

        public static float MaxSteepnessDegrees(VenuePlacementClass placementClass) =>
            placementClass == VenuePlacementClass.Valley ? ValleyMaxSteepnessDegrees : MountainMaxSteepnessDegrees;

        public static float MaxDropM(VenuePlacementClass placementClass) =>
            placementClass == VenuePlacementClass.Valley ? ValleyMaxDropM : MountainMaxDropM;

        /// <summary>Venue-frame point to the map: yaw turns clockwise seen from above (Unity Y rotation).</summary>
        public static float2 ToWorld(float2 centre, float yawDegrees, float2 local) => ApartmentPlacement.ToWorld(centre, yawDegrees, local);

        /// <summary>
        /// Checks a placement against the terrain and the built slopes (game-play-food-drink-catalogue-expansion design
        /// §6); changes nothing. One reason, in this order: outside the map, on a slope, outside the valley, too steep,
        /// too uneven, no slope to the valley nearby. <paramref name="slopes"/> may be null (no slopes built): then a
        /// slopeside design has no party slope.
        /// </summary>
        public static VenuePlacementResult Evaluate(HeightField field, IMapRegions regions, in VenueDesign design, float2 centre, float yawDegrees,
            Slopes.SlopeNetwork slopes)
        {
            var result = Evaluate(field, regions, design, centre, yawDegrees);
            if (result.Issue == VenuePlacementIssue.OutsideMap)
            {
                return result;
            }

            var rect = VenueFootprint.Rect(design, centre, yawDegrees);
            var issue = result.Issue;
            if (Slopes.SlopeValleyConnection.Overlapping(slopes, rect) != null)
            {
                issue = VenuePlacementIssue.OnSlope;
            }
            else if (issue == VenuePlacementIssue.None && design.PlacementClass == VenuePlacementClass.Slopeside
                     && (regions == null || Slopes.SlopeValleyConnection.SlopesNear(slopes, regions, rect, VenuePartySlopes.MaxDistanceM).Count == 0))
            {
                issue = VenuePlacementIssue.NoValleySlopeNearby;
            }

            return issue == result.Issue
                ? result
                : new VenuePlacementResult(issue, result.PlacementClass, result.FloorAltitude, result.MinGroundAltitude, result.Outline, result.Poles);
        }

        /// <summary>
        /// Checks a placement against the terrain only (the slope rules are in the overload that takes the slopes);
        /// changes nothing. Placed venues use it to stand where they are, so old venues on a slope stay put.
        /// </summary>
        public static VenuePlacementResult Evaluate(HeightField field, IMapRegions regions, in VenueDesign design, float2 centre, float yawDegrees)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var cls = design.PlacementClass;
            if (cls == VenuePlacementClass.Valley && regions == null)
            {
                throw new ArgumentNullException(nameof(regions));
            }

            var size = design.FullFootprint;
            var half = size * 0.5f;
            math.sincos(math.radians(yawDegrees), out var sin, out var cos);
            var outline = new[]
            {
                World(new float2(-half.x, half.y)),
                World(new float2(half.x, half.y)),
                World(new float2(half.x, -half.y)),
                World(new float2(-half.x, -half.y)),
            };

            var maxX = field.WidthMetres;
            var maxZ = field.DepthMetres;
            foreach (var p in outline)
            {
                if (!Inside(p))
                {
                    return new VenuePlacementResult(VenuePlacementIssue.OutsideMap, cls, 0f, 0f, outline, null);
                }
            }

            // Altitudes on the 1 m sample grid plus one ring outside it, so each sample's gradient comes from its
            // neighbours on either side (the 2 m baseline). Ring points off the map are NaN: one-sided difference.
            var nx = (int)math.ceil(size.x / SampleStepM) + 1;
            var nz = (int)math.ceil(size.y / SampleStepM) + 1;
            var stepX = size.x / (nx - 1);
            var stepZ = size.y / (nz - 1);
            var rx = nx + 2;
            var rz = nz + 2;
            var heights = _scratch;
            if (heights == null || heights.Length < rx * rz)
            {
                heights = _scratch = new float[math.max(rx * rz, 1024)];
            }

            var outsideValley = false;
            var max = float.MinValue;
            var min = float.MaxValue;
            for (var iz = 0; iz < rz; iz++)
            {
                for (var ix = 0; ix < rx; ix++)
                {
                    var p = World(new float2(-half.x + (ix - 1) * stepX, -half.y + (iz - 1) * stepZ));
                    var ring = ix == 0 || iz == 0 || ix == rx - 1 || iz == rz - 1;
                    if (ring)
                    {
                        heights[iz * rx + ix] = Inside(p) ? field.AltitudeAt(p.x, p.y) : float.NaN;
                        continue;
                    }

                    var a = field.AltitudeAt(p.x, p.y);
                    heights[iz * rx + ix] = a;
                    max = math.max(max, a);
                    min = math.min(min, a);
                    if (cls == VenuePlacementClass.Valley && !outsideValley && regions.Classify(p.x, p.y) != MapRegion.Valley)
                    {
                        outsideValley = true;
                    }
                }
            }

            var issue = VenuePlacementIssue.None;
            if (outsideValley)
            {
                issue = VenuePlacementIssue.OutsideValley;
            }
            else if (AnyTooSteep(heights, rx, nx, nz, stepX, stepZ, math.tan(math.radians(MaxSteepnessDegrees(cls)))))
            {
                issue = VenuePlacementIssue.TooSteep;
            }
            else if (max - min > MaxDropM(cls))
            {
                issue = VenuePlacementIssue.TooUneven;
            }

            var poles = cls != VenuePlacementClass.Valley ? Poles(field, design, centre, yawDegrees, max) : null;
            return new VenuePlacementResult(issue, cls, max, min, outline, poles);

            float2 World(float2 local) => centre + new float2(local.x * cos + local.y * sin, -local.x * sin + local.y * cos);

            bool Inside(float2 p) => p.x >= 0f && p.y >= 0f && p.x <= maxX && p.y <= maxZ;
        }

        private static bool AnyTooSteep(float[] h, int rx, int nx, int nz, float stepX, float stepZ, float maxGradient)
        {
            var limitSq = maxGradient * maxGradient;
            for (var iz = 1; iz <= nz; iz++)
            {
                for (var ix = 1; ix <= nx; ix++)
                {
                    var i = iz * rx + ix;
                    var gu = Slope(h[i - 1], h[i], h[i + 1], stepX);
                    var gv = Slope(h[i - rx], h[i], h[i + rx], stepZ);
                    if (gu * gu + gv * gv > limitSq)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Centred difference over two steps; one-sided where a neighbour is off the map.</summary>
        private static float Slope(float before, float at, float after, float step)
        {
            var b = float.IsNaN(before);
            var a = float.IsNaN(after);
            if (b && a)
            {
                return 0f;
            }

            return ((a ? at : after) - (b ? at : before)) / (step * (a || b ? 1f : 2f));
        }

        /// <summary>
        /// The pole grid (design §3): one grid under the building and one under the terrace, each inset
        /// <see cref="PoleInsetM"/> from its edges with rows and columns at most <see cref="PoleMaxSpacingM"/> apart,
        /// so every corner of both has a pole. Poles over <see cref="BraceAboveM"/> are braced to the grid neighbour
        /// with the lowest ground (downhill along the fall line), or along the row when none is lower.
        /// </summary>
        private static VenuePole[] Poles(HeightField field, in VenueDesign design, float2 centre, float yawDegrees, float floor)
        {
            if (design.TerraceShape == VenueTerraceShape.WrapAround)
            {
                // A wrap-around terrace surrounds the building: one grid under the whole footprint carries both.
                GridSize(design.FullFootprint, out var fCols, out var fRows);
                var all = new VenuePole[fCols * fRows];
                Fill(field, all, 0, float2.zero, design.FullFootprint, fCols, fRows, centre, yawDegrees, floor);
                return all;
            }

            GridSize(design.BuildingSize, out var bCols, out var bRows);
            var terraceCount = 0;
            int tCols = 0, tRows = 0;
            if (design.HasTerrace)
            {
                GridSize(design.TerraceSize, out tCols, out tRows);
                terraceCount = tCols * tRows;
            }

            var poles = new VenuePole[bCols * bRows + terraceCount];
            Fill(field, poles, 0, design.BuildingCentre, design.BuildingSize, bCols, bRows, centre, yawDegrees, floor);
            if (terraceCount > 0)
            {
                Fill(field, poles, bCols * bRows, design.TerraceCentre, design.TerraceSize, tCols, tRows, centre, yawDegrees, floor);
            }

            return poles;
        }

        private static void GridSize(float2 size, out int cols, out int rows)
        {
            cols = (int)math.ceil((size.x - 2f * PoleInsetM) / PoleMaxSpacingM) + 1;
            rows = (int)math.ceil((size.y - 2f * PoleInsetM) / PoleMaxSpacingM) + 1;
        }

        private static void Fill(HeightField field, VenuePole[] poles, int start, float2 rectCentre, float2 rectSize, int cols, int rows,
            float2 centre, float yawDegrees, float floor)
        {
            var min = rectCentre - rectSize * 0.5f + PoleInsetM;
            var span = rectSize - 2f * PoleInsetM;
            var step = new float2(span.x / (cols - 1), span.y / (rows - 1));
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < cols; c++)
                {
                    var local = min + new float2(c, r) * step;
                    var world = ToWorld(centre, yawDegrees, local);
                    var ground = field.AltitudeAt(world.x, world.y);
                    poles[start + r * cols + c] = new VenuePole(local, world, ground, floor, ground - PoleEmbedM, floor - ground < PoleHiddenBelowM, -1);
                }
            }

            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < cols; c++)
                {
                    var i = start + r * cols + c;
                    var p = poles[i];
                    if (p.VisibleLength <= BraceAboveM)
                    {
                        continue;
                    }

                    var best = -1;
                    var bestGround = p.GroundAltitude - 1e-4f;
                    Consider(c - 1, r);
                    Consider(c + 1, r);
                    Consider(c, r - 1);
                    Consider(c, r + 1);
                    if (best < 0)
                    {
                        best = start + r * cols + (c + 1 < cols ? c + 1 : c - 1);
                    }

                    poles[i] = new VenuePole(p.LocalPosition, p.Position, p.GroundAltitude, p.TopAltitude, p.FootAltitude, p.Hidden, best);

                    void Consider(int cc, int rr)
                    {
                        if (cc < 0 || rr < 0 || cc >= cols || rr >= rows)
                        {
                            return;
                        }

                        var j = start + rr * cols + cc;
                        if (poles[j].GroundAltitude < bestGround)
                        {
                            bestGround = poles[j].GroundAltitude;
                            best = j;
                        }
                    }
                }
            }
        }
    }
}
