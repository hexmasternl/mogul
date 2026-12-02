using System;
using System.Collections.Generic;

namespace Mogul.UI.MainMenu
{
    /// <summary>One background layer: its file name (without extension) and how near it is (0 = sky, 1 = foreground).</summary>
    public readonly struct ParallaxLayer
    {
        public ParallaxLayer(string name, float depth)
        {
            Name = name;
            Depth = depth;
        }

        public string Name { get; }
        public float Depth { get; }
    }

    /// <summary>A layer offset in panel pixels.</summary>
    public readonly struct LayerOffset
    {
        public LayerOffset(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
        public float Length => MathF.Sqrt(X * X + Y * Y);
    }

    /// <summary>
    /// Depth motion for the main-menu background: a slow ambient drift plus an eased pointer offset,
    /// both scaled by each layer's depth. Plain C# (no UnityEngine), so every limit in the spec is unit-tested.
    /// The same constants drive the browser preview in <c>design-system/main-menu-background.html</c>.
    /// </summary>
    public sealed class ParallaxMotion
    {
        /// <summary>Ambient drift amplitude on x, as a fraction of screen width (y uses half).</summary>
        public const float DriftAmplitude = 0.012f;

        /// <summary>Pointer parallax amplitude, as a fraction of screen width.</summary>
        public const float PointerAmplitude = 0.008f;

        /// <summary>Largest displacement of any layer, as a fraction of screen width (spec: within 2%).</summary>
        public const float MaxDisplacement = 0.02f;

        public const float PeriodX = 47f;
        public const float PeriodY = 31f;
        public const float PhaseY = 0.7f;

        /// <summary>Time constant of the pointer easing; the offset is within 2% of its target after 0.5 s.</summary>
        public const float EaseTimeConstant = 0.12f;

        /// <summary>The layers, back to front. Names match the SVG files; depths match generate.mjs.</summary>
        public static readonly IReadOnlyList<ParallaxLayer> Layers = new[]
        {
            new ParallaxLayer("10-sky", 0f),
            new ParallaxLayer("20-far-range", 0.15f),
            new ParallaxLayer("30-hero-peak", 0.3f),
            new ParallaxLayer("40-clouds", 0.42f),
            new ParallaxLayer("50-mid-ridge-forest", 0.55f),
            new ParallaxLayer("60-village-lift", 0.7f),
            new ParallaxLayer("70-near-pines", 0.85f),
            new ParallaxLayer("80-foreground-snow", 1f),
        };

        private float _targetX;
        private float _targetY;

        /// <summary>Current eased pointer position, each axis in [-1, 1] (0 = centre).</summary>
        public float PointerX { get; private set; }

        public float PointerY { get; private set; }

        /// <summary>Points the eased pointer at a normalised position: -1 = left/top edge, 1 = right/bottom edge.</summary>
        public void SetPointerTarget(float x, float y)
        {
            _targetX = Clamp(x);
            _targetY = Clamp(y);
        }

        /// <summary>No mouse (touch, keyboard, pointer outside the window): the offset eases back to zero.</summary>
        public void ClearPointerTarget() => SetPointerTarget(0f, 0f);

        /// <summary>Moves the eased pointer toward its target by <paramref name="deltaTime"/> seconds.</summary>
        public void Advance(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            var k = 1f - MathF.Exp(-deltaTime / EaseTimeConstant);
            PointerX += (_targetX - PointerX) * k;
            PointerY += (_targetY - PointerY) * k;
        }

        /// <summary>Offset of the nearest layer (depth 1) at <paramref name="time"/> seconds, in pixels.</summary>
        public LayerOffset Foreground(float time, float screenWidth)
        {
            var driftX = DriftAmplitude * MathF.Sin(2f * MathF.PI * time / PeriodX);
            var driftY = DriftAmplitude * 0.5f * MathF.Sin(2f * MathF.PI * time / PeriodY + PhaseY);

            // The scene leans away from the pointer: mouse on the right moves the layers left.
            var x = driftX - PointerAmplitude * PointerX;
            var y = driftY - PointerAmplitude * PointerY;

            var length = MathF.Sqrt(x * x + y * y);
            if (length > MaxDisplacement)
            {
                x *= MaxDisplacement / length;
                y *= MaxDisplacement / length;
            }

            return new LayerOffset(x * screenWidth, y * screenWidth);
        }

        /// <summary>Offset of a layer at the given depth: the foreground offset scaled by depth.</summary>
        public LayerOffset Offset(float depth, float time, float screenWidth)
        {
            var f = Foreground(time, screenWidth);
            return new LayerOffset(f.X * depth, f.Y * depth);
        }

        private static float Clamp(float v) => float.IsNaN(v) ? 0f : MathF.Max(-1f, MathF.Min(1f, v));
    }
}
