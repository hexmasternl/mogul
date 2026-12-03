using Unity.Mathematics;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// A rectangle on the map (X/Z) turned to any heading: the footprint of a station or the corridor of a line.
    /// Built from a line frame so asymmetric extents (a corridor 4 m right and 3 m left of the line) stay exact.
    /// </summary>
    public readonly struct OrientedRect
    {
        public OrientedRect(float2 centre, float2 axisZ, float halfLength, float halfWidth)
        {
            Centre = centre;
            AxisZ = math.normalizesafe(axisZ, new float2(0f, 1f));
            HalfLength = halfLength;
            HalfWidth = halfWidth;
        }

        public float2 Centre { get; }

        /// <summary>Unit direction of the rectangle's length (the line direction).</summary>
        public float2 AxisZ { get; }

        /// <summary>Unit direction of its width: to the right of <see cref="AxisZ"/>.</summary>
        public float2 AxisX => new float2(AxisZ.y, -AxisZ.x);

        public float HalfLength { get; }

        public float HalfWidth { get; }

        /// <summary>The rectangle z ∈ [zMin, zMax], x ∈ [xMin, xMax] of a line frame.</summary>
        public static OrientedRect FromFrame(in LineFrame frame, float zMin, float zMax, float xMin, float xMax)
        {
            var centre = frame.ToMap(new float2((xMin + xMax) * 0.5f, (zMin + zMax) * 0.5f));
            return new OrientedRect(centre, frame.Forward, (zMax - zMin) * 0.5f, (xMax - xMin) * 0.5f);
        }

        /// <summary>Local coordinates (x right, z along) of a map point relative to the centre.</summary>
        public float2 ToLocal(float2 p)
        {
            var d = p - Centre;
            return new float2(math.dot(d, AxisX), math.dot(d, AxisZ));
        }

        public bool Contains(float2 p)
        {
            var l = ToLocal(p);
            return math.abs(l.x) <= HalfWidth && math.abs(l.y) <= HalfLength;
        }

        /// <summary>Whether a disc of <paramref name="radius"/> at <paramref name="p"/> touches the rectangle.</summary>
        public bool Overlaps(float2 p, float radius)
        {
            var l = ToLocal(p);
            var q = math.max(math.abs(l) - new float2(HalfWidth, HalfLength), 0f);
            return math.lengthsq(q) <= radius * radius;
        }

        /// <summary>Separating-axis test against another oriented rectangle.</summary>
        public bool Overlaps(in OrientedRect other)
        {
            return !Separated(this, other, AxisX) && !Separated(this, other, AxisZ)
                && !Separated(this, other, other.AxisX) && !Separated(this, other, other.AxisZ);
        }

        private static bool Separated(in OrientedRect a, in OrientedRect b, float2 axis)
        {
            var ra = a.HalfWidth * math.abs(math.dot(a.AxisX, axis)) + a.HalfLength * math.abs(math.dot(a.AxisZ, axis));
            var rb = b.HalfWidth * math.abs(math.dot(b.AxisX, axis)) + b.HalfLength * math.abs(math.dot(b.AxisZ, axis));
            return math.abs(math.dot(b.Centre - a.Centre, axis)) > ra + rb;
        }

        /// <summary>Map-space bounds (min, max) of the rectangle.</summary>
        public (float2 Min, float2 Max) Bounds()
        {
            var e = math.abs(AxisX) * HalfWidth + math.abs(AxisZ) * HalfLength;
            return (Centre - e, Centre + e);
        }

        public float2 Corner(int i)
        {
            var sx = (i & 1) == 0 ? -1f : 1f;
            var sz = (i & 2) == 0 ? -1f : 1f;
            return Centre + AxisX * (sx * HalfWidth) + AxisZ * (sz * HalfLength);
        }
    }

    /// <summary>
    /// The frame of a lift line (design §2): origin at the base bullwheel centre on the ground, +Z along the line
    /// (horizontal) towards the top, +X to the right looking uphill.
    /// </summary>
    public readonly struct LineFrame
    {
        public LineFrame(float2 origin, float2 towards)
        {
            Origin = origin;
            var d = towards - origin;
            HorizontalLength = math.length(d);
            Forward = HorizontalLength > 1e-4f ? d / HorizontalLength : new float2(0f, 1f);
        }

        public float2 Origin { get; }

        public float2 Forward { get; }

        public float2 Right => new float2(Forward.y, -Forward.x);

        /// <summary>Horizontal distance from the origin to the point the frame was built towards.</summary>
        public float HorizontalLength { get; }

        /// <summary>Heading in degrees, clockwise from north (+Z), as Unity's Y rotation.</summary>
        public float YawDegrees => math.degrees(math.atan2(Forward.x, Forward.y));

        /// <summary>Map position of a frame point (x right, z along).</summary>
        public float2 ToMap(float2 local) => Origin + Right * local.x + Forward * local.y;

        public float2 ToLocal(float2 map)
        {
            var d = map - Origin;
            return new float2(math.dot(d, Right), math.dot(d, Forward));
        }
    }
}
