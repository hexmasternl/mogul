using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    public enum CameraIconKind
    {
        Compass,
        ZoomIn,
        ZoomOut,
        RotateLeft,
        RotateRight,
        TiltUp,
        TiltDown,
        North,
    }

    /// <summary>
    /// The camera control icons (navigation design §10), drawn as vectors to the design system's icon rule: 2 px
    /// lines on a 24 px grid, round caps, in the element's text colour (set by USS from a colour token).
    /// </summary>
    public sealed class CameraIcon : VisualElement
    {
        public const string ClassName = "camera-icon";

        private CameraIconKind _kind;

        public CameraIcon(CameraIconKind kind)
        {
            _kind = kind;
            AddToClassList(ClassName);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public CameraIconKind Kind
        {
            get => _kind;
            set
            {
                _kind = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            var scale = Mathf.Min(rect.width, rect.height) / 24f;
            if (scale <= 0f)
            {
                return;
            }

            var origin = rect.center - new Vector2(12f, 12f) * scale;
            Vector2 P(float x, float y) => origin + new Vector2(x, y) * scale;

            var p = context.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.fillColor = resolvedStyle.color;
            p.lineWidth = 2f * scale;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            void Line(params Vector2[] points)
            {
                p.BeginPath();
                p.MoveTo(points[0]);
                for (var i = 1; i < points.Length; i++)
                {
                    p.LineTo(points[i]);
                }

                p.Stroke();
            }

            void Arc(float cx, float cy, float r, float from, float to, bool clockwise)
            {
                p.BeginPath();
                p.Arc(P(cx, cy), r * scale, from, to, clockwise ? ArcDirection.Clockwise : ArcDirection.CounterClockwise);
                p.Stroke();
            }

            switch (_kind)
            {
                case CameraIconKind.Compass:
                    // A ring, a filled north needle and an open south needle.
                    Arc(12f, 12f, 10f, 0f, 360f, true);
                    p.BeginPath();
                    p.MoveTo(P(12f, 4f));
                    p.LineTo(P(15f, 12f));
                    p.LineTo(P(9f, 12f));
                    p.ClosePath();
                    p.Fill();
                    Line(P(9f, 12f), P(12f, 20f), P(15f, 12f));
                    break;
                case CameraIconKind.ZoomIn:
                    Line(P(5f, 12f), P(19f, 12f));
                    Line(P(12f, 5f), P(12f, 19f));
                    break;
                case CameraIconKind.ZoomOut:
                    Line(P(5f, 12f), P(19f, 12f));
                    break;
                case CameraIconKind.RotateLeft:
                    // An arc turning anticlockwise with its arrow head at the top left.
                    Arc(12f, 13f, 7f, 200f, 470f, true);
                    Line(P(3f, 8f), P(5f, 12f), P(9f, 10f));
                    break;
                case CameraIconKind.RotateRight:
                    Arc(12f, 13f, 7f, 340f, 70f, false);
                    Line(P(21f, 8f), P(19f, 12f), P(15f, 10f));
                    break;
                case CameraIconKind.TiltUp:
                    // The ground plane seen at an angle, and an arrow up.
                    Line(P(3f, 20f), P(7f, 15f), P(17f, 15f), P(21f, 20f), P(3f, 20f));
                    Line(P(12f, 12f), P(12f, 3f));
                    Line(P(8f, 7f), P(12f, 3f), P(16f, 7f));
                    break;
                case CameraIconKind.TiltDown:
                    Line(P(3f, 20f), P(7f, 15f), P(17f, 15f), P(21f, 20f), P(3f, 20f));
                    Line(P(12f, 3f), P(12f, 12f));
                    Line(P(8f, 8f), P(12f, 12f), P(16f, 8f));
                    break;
                case CameraIconKind.North:
                    // An arrow up over an N: turn the view to north.
                    Line(P(8f, 7f), P(12f, 3f), P(16f, 7f));
                    Line(P(12f, 3f), P(12f, 10f));
                    Line(P(8f, 21f), P(8f, 13f), P(16f, 21f), P(16f, 13f));
                    break;
            }
        }
    }
}
