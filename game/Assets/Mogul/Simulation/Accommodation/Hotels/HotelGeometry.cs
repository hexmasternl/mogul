using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Hotels
{
    public enum HotelModuleKind
    {
        EndCap,
        Section,
        EntranceStraight,
        EntranceAngled,
    }

    /// <summary>
    /// One module of a laid-out hotel in the hotel's local frame (origin at the centre of the entrance block's
    /// front edge, front +Z, X to the right). Its pieces have their pivot at <see cref="Position"/> (the front-left
    /// joint corner), local +X along the building to the right and the depth running to local −Z.
    /// </summary>
    public readonly struct HotelModule
    {
        public HotelModule(HotelModuleKind kind, HotelSide side, float2 position, float yawDegrees, float width,
            float2 frontLeft, float2 frontRight, float2 backRight, float2 backLeft)
        {
            Kind = kind;
            Side = side;
            Position = position;
            YawDegrees = yawDegrees;
            Width = width;
            FrontLeft = frontLeft;
            FrontRight = frontRight;
            BackRight = backRight;
            BackLeft = backLeft;
        }

        public HotelModuleKind Kind { get; }

        /// <summary>Which wing the module belongs to; the entrance block is <see cref="HotelSide.Centre"/>.</summary>
        public HotelSide Side { get; }

        /// <summary>The front-left joint corner, where the module's pieces have their pivot.</summary>
        public float2 Position { get; }

        /// <summary>Turn of the module about Y, clockwise seen from above (Unity Y rotation).</summary>
        public float YawDegrees { get; }

        /// <summary>Front edge length (12 m for an entrance, 8 m otherwise).</summary>
        public float Width { get; }

        public float2 FrontLeft { get; }
        public float2 FrontRight { get; }
        public float2 BackRight { get; }
        public float2 BackLeft { get; }

        public override string ToString() => $"{Kind} {Side} at {Position} yaw {YawDegrees}";
    }

    /// <summary>A layout's modules, left to right, and its outer outline (counter-clockwise is not guaranteed).</summary>
    public sealed class HotelLayoutGeometry
    {
        public HotelLayoutGeometry(HotelModule[] modules, float2[] outline)
        {
            Modules = modules;
            Outline = outline;
        }

        /// <summary>Left end cap, left sections (outermost first), entrance, right sections, right end cap.</summary>
        public HotelModule[] Modules { get; }

        /// <summary>Closed outline (the last point joins the first): the front from left to right, then the back from right to left.</summary>
        public float2[] Outline { get; }
    }

    /// <summary>Module positions and outline from a layout (design §2). Pure; the same layout always gives the same result.</summary>
    public static class HotelGeometry
    {
        public const float Depth = 16f;
        public const float EndCapWidth = 8f;
        public const float SectionWidth = 8f;
        public const float EntranceWidth = 12f;

        /// <summary>Each wing of an Angled hotel turns this far toward the front, so the wings are 30° apart.</summary>
        public const float AngledWingTurnDegrees = 15f;

        /// <summary>Local point to the hotel frame: yaw turns clockwise seen from above (Unity Y rotation).</summary>
        public static float2 Rotate(float yawDegrees, float2 local)
        {
            math.sincos(math.radians(yawDegrees), out var s, out var c);
            return new float2(local.x * c + local.y * s, -local.x * s + local.y * c);
        }

        public static HotelLayoutGeometry Build(in HotelLayout layout)
        {
            var modules = new List<HotelModule>(layout.LeftSections + layout.RightSections + 3);
            var angled = layout.Shape == HotelShape.Angled;
            var leftYaw = angled ? AngledWingTurnDegrees : 0f;
            var rightYaw = angled ? -AngledWingTurnDegrees : 0f;
            var halfEntrance = EntranceWidth * 0.5f;
            var leftJoint = new float2(-halfEntrance, 0f);
            var rightJoint = new float2(halfEntrance, 0f);

            // Left wing, outermost first: the k-th module out from the entrance has its right front corner k widths
            // out along the wing.
            var outward = -Rotate(leftYaw, new float2(1f, 0f));
            var leftCount = layout.LeftSections + 1;
            for (var k = leftCount - 1; k >= 0; k--)
            {
                var isCap = k == leftCount - 1;
                var width = isCap ? EndCapWidth : SectionWidth;
                var right = leftJoint + outward * (SectionWidth * k);
                var pivot = right + outward * width;
                modules.Add(Rect(isCap ? HotelModuleKind.EndCap : HotelModuleKind.Section, HotelSide.Left, pivot, leftYaw, width));
            }

            // Entrance block: a plain rectangle, or a wedge whose side joint faces are square to each wing.
            if (angled)
            {
                var backLeft = leftJoint + Rotate(leftYaw, new float2(0f, -Depth));
                var backRight = rightJoint + Rotate(rightYaw, new float2(0f, -Depth));
                modules.Add(new HotelModule(HotelModuleKind.EntranceAngled, HotelSide.Centre, leftJoint, 0f, EntranceWidth,
                    leftJoint, rightJoint, backRight, backLeft));
            }
            else
            {
                modules.Add(Rect(HotelModuleKind.EntranceStraight, HotelSide.Centre, leftJoint, 0f, EntranceWidth));
            }

            // Right wing, from the entrance outward.
            var along = Rotate(rightYaw, new float2(1f, 0f));
            for (var k = 0; k <= layout.RightSections; k++)
            {
                var isCap = k == layout.RightSections;
                var pivot = rightJoint + along * (SectionWidth * k);
                modules.Add(Rect(isCap ? HotelModuleKind.EndCap : HotelModuleKind.Section, HotelSide.Right, pivot, rightYaw,
                    isCap ? EndCapWidth : SectionWidth));
            }

            var array = modules.ToArray();
            return new HotelLayoutGeometry(array, Outline(array));
        }

        private static HotelModule Rect(HotelModuleKind kind, HotelSide side, float2 pivot, float yaw, float width)
        {
            var x = Rotate(yaw, new float2(width, 0f));
            var back = Rotate(yaw, new float2(0f, -Depth));
            return new HotelModule(kind, side, pivot, yaw, width, pivot, pivot + x, pivot + x + back, pivot + back);
        }

        private static float2[] Outline(HotelModule[] modules)
        {
            var points = new List<float2>(2 * modules.Length + 2);
            foreach (var m in modules)
            {
                points.Add(m.FrontLeft);
            }

            points.Add(modules[modules.Length - 1].FrontRight);
            points.Add(modules[modules.Length - 1].BackRight);
            for (var i = modules.Length - 1; i >= 0; i--)
            {
                points.Add(modules[i].BackLeft);
            }

            return points.ToArray();
        }
    }
}
