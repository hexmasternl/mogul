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
        public const int GeneratorVersion = 1;

        public int Seed = 20261202;

        /// <summary>Sample spacing of the generated height field (2 m for the real map, 8 m in fast tests).</summary>
        public float Spacing = 2f;

        public float MapSize = MapAltitude.MapSize;

        public float EdgeMargin = 300f;
        public float ValleyDepth = 560f;
        public float ValleyEdgeWobble = 50f;
        public float ValleyEdgeWavelength = 900f;
        public float ApronDepth = 320f;
        public float ApronBlend = 320f;
        public float ApronGradeDegrees = 5f;
        public float ApronRampLength = 700f;
        public float ValleyMicroRelief = 0.8f;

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

        public int SamplesPerSide => (int)math.round(MapSize / Spacing) + 1;

        public BaseMapSettings Clone()
        {
            var copy = (BaseMapSettings)MemberwiseClone();
            copy.Massif = (MassifElement[])Massif.Clone();
            return copy;
        }
    }

}
