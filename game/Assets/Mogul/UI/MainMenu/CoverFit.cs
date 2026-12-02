using System;

namespace Mogul.UI.MainMenu
{
    /// <summary>An axis-aligned rectangle (x, y = top-left), in whatever units the caller uses.</summary>
    public readonly struct Box
    {
        public Box(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }
        public float Right => X + Width;
        public float Bottom => Y + Height;

        public bool Contains(Box other, float tolerance = 0.01f) =>
            other.X >= X - tolerance && other.Y >= Y - tolerance &&
            other.Right <= Right + tolerance && other.Bottom <= Bottom + tolerance;

        public override string ToString() => $"({X:0.#}, {Y:0.#}, {Width:0.#}×{Height:0.#})";
    }

    /// <summary>
    /// Fits the shared background artboard over a screen: scaled to cover the screen plus an overscan margin
    /// on every side, and centred. The margin is larger than the largest layer displacement, so a moving layer
    /// never shows an edge. Plain C#; the controller applies the result to every layer element.
    /// </summary>
    public readonly struct CoverFit
    {
        public const float ArtboardWidth = 2560f;
        public const float ArtboardHeight = 1280f;

        /// <summary>Margin per side, as a fraction of screen width: the 2% maximum displacement plus 1%.</summary>
        public const float Overscan = ParallaxMotion.MaxDisplacement + 0.01f;

        /// <summary>Artboard region that must always stay visible (hero peak, village, lift).</summary>
        public static readonly Box CompositionSafeBox = new(540f, 190f, 2020f - 540f, 1090f - 190f);

        private CoverFit(float screenWidth, float screenHeight, float scale)
        {
            ScreenWidth = screenWidth;
            ScreenHeight = screenHeight;
            Scale = scale;
            Width = ArtboardWidth * scale;
            Height = ArtboardHeight * scale;
            X = (screenWidth - Width) / 2f;
            Y = (screenHeight - Height) / 2f;
        }

        public float ScreenWidth { get; }
        public float ScreenHeight { get; }

        /// <summary>Screen pixels per artboard unit.</summary>
        public float Scale { get; }

        /// <summary>Layer position (top-left) and size in screen pixels, before any parallax offset.</summary>
        public float X { get; }

        public float Y { get; }
        public float Width { get; }
        public float Height { get; }

        public bool IsValid => Scale > 0f;

        public static CoverFit For(float screenWidth, float screenHeight)
        {
            if (!(screenWidth > 0f) || !(screenHeight > 0f))
            {
                return default;
            }

            var margin = Overscan * screenWidth;
            var scale = MathF.Max((screenWidth + 2f * margin) / ArtboardWidth, (screenHeight + 2f * margin) / ArtboardHeight);
            return new CoverFit(screenWidth, screenHeight, scale);
        }

        /// <summary>Where a layer moved by the offset lies, in screen pixels.</summary>
        public Box LayerOnScreen(LayerOffset offset) => new(X + offset.X, Y + offset.Y, Width, Height);

        /// <summary>The part of the artboard on screen when the layer is moved by the offset, in artboard units.</summary>
        public Box VisibleArtboard(LayerOffset offset) =>
            new((-X - offset.X) / Scale, (-Y - offset.Y) / Scale, ScreenWidth / Scale, ScreenHeight / Scale);
    }
}
