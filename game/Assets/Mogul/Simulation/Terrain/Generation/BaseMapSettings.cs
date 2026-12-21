using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// One cone-shaped part of the massif. Height is relative to the 1,600 m rise above the valley;
    /// the profile <c>(1 − t)^Exponent</c> is gentle at the foot and steep near the top.
    /// </summary>
    [Serializable]
    public struct MassifElement
    {
        public float2 Centre;
        public float2 Radius;
        public float RotationDegrees;
        public float RelativeHeight;
        public float Exponent;

        public MassifElement(float2 centre, float2 radius, float rotationDegrees, float relativeHeight, float exponent)
        {
            Centre = centre;
            Radius = radius;
            RotationDegrees = rotationDegrees;
            RelativeHeight = relativeHeight;
            Exponent = exponent;
        }
    }

    /// <summary>
    /// Everything the base-map generator needs besides code: the seed and the shape parameters.
    /// The same settings always produce the same map (spec base-terrain, "Generated once and committed").
    /// Distances in metres, X east, Z north, valley along the south edge.
    /// </summary>
    [Serializable]
    public sealed class BaseMapSettings
    {
        /// <summary>Bumped whenever generator code changes its output for the same settings.</summary>
        public const int GeneratorVersion = 2;

        public int Seed = 20261202;

        /// <summary>Sample spacing of the generated height field (2 m for the real map, 8 m in fast tests).</summary>
        public float Spacing = 2f;

        public float MapSize = MapAltitude.MapSize;

        /// <summary>
        /// The map's altitude profile (game-play-map-selection design §1, §4): every altitude the passes and the audit use
        /// (valley floor, treeline, summit, stored range) comes from here. Settings written before it existed load the
        /// base map's profile.
        /// </summary>
        public MapProfile Profile = MapProfile.Base;

        public float EdgeMargin = 300f;
        public float ValleyDepth = 560f;
        public float ValleyEdgeWobble = 50f;
        public float ValleyEdgeWavelength = 900f;
        public float ApronDepth = 320f;
        public float ApronBlend = 320f;
        public float ApronGradeDegrees = 5f;
        public float ApronRampLength = 700f;
        public float ValleyMicroRelief = 0.8f;

        // Foot reshaping (game-terrain-gentler-mountain-foot). With FootTopZ and FootValleyShift at 0 the step
        // changes nothing; the committed BaseMapSettings.asset sets the real values.

        /// <summary>West and east edge of the reshaped band (the start area's width), in metres.</summary>
        public float FootMinX = 1448f;
        public float FootMaxX = 2648f;

        /// <summary>Width over which the band and the valley edge shift ease in and out at its east and west sides.</summary>
        public float FootSideBlend = 200f;

        /// <summary>Top line of the band (z, metres); ground from here north keeps its height. 0 turns the step off.</summary>
        public float FootTopZ = 0f;

        /// <summary>Distance below the top line over which the new foot joins the unchanged ground.</summary>
        public float FootTopBlend = 60f;

        /// <summary>How far south the valley edge moves across the band, in metres (at most 80).</summary>
        public float FootValleyShift = 0f;

        /// <summary>
        /// The shift never moves the valley edge south of this z (metres), so a valley-floor strip stays free for the
        /// main road along the foot (game-play-main-road-cars, z 465 m). 0: no limit.
        /// </summary>
        public float FootValleyEdgeMinZ = 0f;

        /// <summary>Steepest grade of the new climb from the apron up to the top line.</summary>
        public float FootTargetGradeDegrees = 22f;

        /// <summary>Rounding where the apron meets the climb (smooth max width, metres of height).</summary>
        public float FootJoinBlend = 12f;

        /// <summary>Amplitude and wavelength of the low detail noise that keeps the new foot from looking planed.</summary>
        public float FootDetailAmplitude = 0f;
        public float FootDetailWavelength = 160f;

        public MassifElement[] Massif =
        {
            new MassifElement(new float2(2300f, 3350f), new float2(2800f, 2700f), 0f, 1.0f, 1.4f),
            new MassifElement(new float2(3350f, 2450f), new float2(1100f, 1650f), -35f, 0.60f, 1.7f),
            new MassifElement(new float2(1050f, 2600f), new float2(1150f, 1500f), 30f, 0.55f, 1.7f),
        };

        public float MassifBlend = 80f;
        public float SideRidgeHeight = 300f;
        public float SideRidgeWidth = 700f;
        public float SideRidgeVariation = 120f;

        public float RollingAmplitude = 110f;
        public float RollingWavelength = 1500f;
        public float DetailAmplitude = 100f;
        public float DetailWavelength = 850f;
        public int DetailOctaves = 5;
        public float DetailGain = 0.42f;
        public float WarpAmplitude = 220f;
        public float WarpWavelength = 1300f;

        public float CliffMinAltitude = 1950f;
        public float CliffFullAltitude = 2150f;
        public float CliffWavelength = 650f;
        public float CliffCoverage = 0.22f;
        public float CliffStep = 115f;
        public float CliffSharpness = 0.78f;
        public float CliffStrength = 0.85f;

        public int ErosionIterations = 12;
        public float TalusDegrees = 38f;

        public float2 CorridorStart = new float2(1700f, 0f);
        public float CorridorTopAltitude = 2245f;
        public float CorridorMaxGradeDegrees = 19f;
        public float CorridorHalfWidth = 36f;
        public float CorridorBlend = 55f;
        public float CorridorTurnPenalty = 25f;

        public float RoadStartX = 2650f;
        public float RoadTopAltitude = 2240f;
        public float RoadMaxGround = 50f;
        public float RoadWidth = 5.5f;
        public float RoadEmbankment = 6f;
        public float RoadMaxGrade = 0.115f;
        public float RoadPlanGrade = 0.10f;
        public float RoadHardGrade = 0.35f;
        public float RoadTurnPenalty = 60f;
        public float RoadPlanSpacing = 24f;

        public float PathWidth = 2f;
        public float PathPlanGrade = 0.25f;
        public float PathHardGrade = 0.7f;

        /// <summary>How far short of a shack a road branch or path ends (its door), in metres.</summary>
        public float ShackSetback = 9f;

        /// <summary>Grid spacing used for route planning, independent of the output resolution.</summary>
        public float PlanSpacing = 8f;

        // Pass 12: splat
        public float RockMixStart = 35f;
        public float RockFull = 40f;

        // Pass 13: trees
        public float TreeCell = 9.5f;
        public float TreeJitter = 0.35f;
        public float StandWavelength = 320f;

        /// <summary>Share of the forest belt's ground that lies in a stand; the rest are clearings.</summary>
        public float StandCoverage = 0.7f;
        public float StandDensity = 0.85f;
        public float TreeFadeStart = 1900f;

        /// <summary>How far below 2,200 m the noisy treeline may end, which makes its edge ragged.</summary>
        public float TreelineRaggedness = 90f;
        public float TreeMaxSteepness = 38f;
        public float TreeRoadClearance = 3f;
        public float TreePathClearance = 1.5f;

        /// <summary>Centre distance kept clear around a shack: its half-size plus the spec's 6 m.</summary>
        public float ShackClearance = 11f;

        // Pass 13: rocks
        public float BoulderCell = 18f;
        public float BoulderDensityLow = 0.04f;
        public float BoulderDensityHigh = 0.3f;
        public float BoulderMaxSteepness = 38f;
        public float OutcropCell = 30f;
        public float OutcropCliffSteepness = 48f;
        public float OutcropChance = 0.6f;

        public int SamplesPerSide => (int)math.round(MapSize / Spacing) + 1;

        public BaseMapSettings Clone()
        {
            var copy = (BaseMapSettings)MemberwiseClone();
            copy.Massif = (MassifElement[])Massif.Clone();
            copy.Profile = Profile.Clone();
            return copy;
        }
    }

}
