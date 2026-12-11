using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// Where the camera may look in the current stage of a level: a rectangle the focus point stays in (map metres,
    /// x east, y = map z north) and a heading arc, clockwise from <see cref="HeadingFrom"/> to <see cref="HeadingTo"/>.
    /// A new game starts with the settings' start bounds; progression can widen them. They apply on top of the play area.
    /// </summary>
    [Serializable]
    public struct CameraBounds
    {
        /// <summary>The south-west corner of the focus rectangle.</summary>
        public float2 FocusMin;

        /// <summary>The north-east corner of the focus rectangle.</summary>
        public float2 FocusMax;

        /// <summary>The start of the heading arc (°, clockwise to <see cref="HeadingTo"/>).</summary>
        public float HeadingFrom;

        /// <summary>The end of the heading arc (°). Equal to <see cref="HeadingFrom"/> allows every heading.</summary>
        public float HeadingTo;

        /// <summary>The initial level setup: x 1800–2200, z 800–1350, heading 340°–20° (north ± 20°).</summary>
        public static CameraBounds Start => new CameraBounds
        {
            FocusMin = new float2(1800f, 420f), // z 420: the main road along z 465 is reachable (game-play-main-road-cars)
            FocusMax = new float2(2200f, 1350f),
            HeadingFrom = 340f,
            HeadingTo = 20f,
        };

        /// <summary>No limit on the focus or the heading.</summary>
        public static CameraBounds Unbounded => new CameraBounds
        {
            FocusMin = new float2(float.MinValue, float.MinValue),
            FocusMax = new float2(float.MaxValue, float.MaxValue),
            HeadingFrom = 0f,
            HeadingTo = 0f,
        };

        /// <summary>True when every heading is allowed.</summary>
        public bool AnyHeading => math.abs(CameraRigMath.DeltaHeading(HeadingFrom, HeadingTo)) < 1e-4f;

        /// <summary>The width of the heading arc (°, 0–360).</summary>
        public float HeadingArc => AnyHeading ? 360f : CameraRigMath.WrapHeading(HeadingTo - HeadingFrom);

        public bool ContainsFocus(float2 focus) => math.all(focus >= FocusMin) && math.all(focus <= FocusMax);

        public bool ContainsHeading(float heading) => AnyHeading || CameraRigMath.WrapHeading(heading - HeadingFrom) <= HeadingArc + 1e-4f;

        /// <summary>The focus moved into the rectangle.</summary>
        public float2 ClampFocus(float2 focus) => math.clamp(focus, math.min(FocusMin, FocusMax), math.max(FocusMin, FocusMax));

        /// <summary>The heading itself when it is on the arc, else the nearer end of the arc (wrapped, 0–360).</summary>
        public float ClampHeading(float heading)
        {
            var wrapped = CameraRigMath.WrapHeading(heading);
            if (ContainsHeading(wrapped))
            {
                return wrapped;
            }

            var past = CameraRigMath.WrapHeading(wrapped - HeadingTo);
            var before = CameraRigMath.WrapHeading(HeadingFrom - wrapped);
            return CameraRigMath.WrapHeading(past <= before ? HeadingTo : HeadingFrom);
        }
    }
}
