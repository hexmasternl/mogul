using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// What the game camera shows (navigation design §1): it looks at <see cref="Focus"/> on the ground from
    /// <see cref="Heading"/> (° clockwise from north, 0 = looking north), <see cref="Pitch"/> (° below the horizon)
    /// and <see cref="Distance"/> (m). A plain serialisable struct, so the camera settings asset can store one.
    /// </summary>
    [Serializable]
    public struct CameraView : IEquatable<CameraView>
    {
        /// <summary>The focus point's map position (x east, y = map z north), in metres.</summary>
        public float2 Focus;

        public float Heading;

        public float Pitch;

        public float Distance;

        public CameraView(float2 focus, float heading, float pitch, float distance)
        {
            Focus = focus;
            Heading = heading;
            Pitch = pitch;
            Distance = distance;
        }

        public bool Equals(CameraView other) =>
            Focus.Equals(other.Focus) && Heading.Equals(other.Heading) && Pitch.Equals(other.Pitch) && Distance.Equals(other.Distance);

        public override bool Equals(object obj) => obj is CameraView other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Focus, Heading, Pitch, Distance);

        public override string ToString() => CameraViewText.Format(this);
    }

    /// <summary>
    /// The camera's limits (navigation design §6–7): the zoom distance range, the pitch range, the pitch-follows-zoom
    /// curve and the terrain clearance. Every value is a placeholder until it is tuned with the camera read-out.
    /// </summary>
    [Serializable]
    public struct CameraLimits
    {
        public float MinDistance;
        public float MaxDistance;

        /// <summary>The flattest pitch (°).</summary>
        public float MinPitch;

        /// <summary>The steepest pitch (°).</summary>
        public float MaxPitch;

        /// <summary>When on, the pitch is a base from the zoom plus the player's tilt offset.</summary>
        public bool PitchFollowsZoom;

        public float PitchAtMinDistance;
        public float PitchAtMaxDistance;

        /// <summary>How far the camera stays above the ground straight below it (m).</summary>
        public float Clearance;

        /// <summary>The placeholder limits from the navigation design.</summary>
        public static CameraLimits Default => new CameraLimits
        {
            MinDistance = 40f,
            MaxDistance = 1800f,
            MinPitch = 15f,
            MaxPitch = 80f,
            PitchFollowsZoom = true,
            PitchAtMinDistance = 25f,
            PitchAtMaxDistance = 55f,
            Clearance = 12f,
        };

        // While Ignore limits is on (design §13) only these wide bounds and the clearance apply.
        public const float FreeMinDistance = 5f;
        public const float FreeMaxDistance = 20000f;
        public const float FreeMinPitch = -30f;
        public const float FreeMaxPitch = 89f;
    }
}
