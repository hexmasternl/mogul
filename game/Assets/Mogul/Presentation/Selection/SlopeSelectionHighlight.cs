using Mogul.Presentation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Selection
{
    /// <summary>
    /// Highlights the selected slope's outline (slope-details "Selecting a slope"): a bright line around its strip,
    /// draped on the ground, so the selection is marked by more than colour alone. Added by <see cref="WorldSelection"/>.
    /// </summary>
    public sealed class SlopeSelectionHighlight : MonoBehaviour
    {
        /// <summary>Line width (metres) and height above the ground.</summary>
        public const float LineWidthM = 1.6f;
        public const float LiftM = 0.6f;

        private LineRenderer _line;

        /// <summary>The slope drawn now; 0 when none.</summary>
        public int SlopeId { get; private set; }

        /// <summary>The number of points of the outline line (0 when hidden).</summary>
        public int PointCount => _line != null && _line.enabled ? _line.positionCount : 0;

        private void OnEnable()
        {
            WorldSelectionHub.Selected += OnSelected;
            WorldSelectionHub.Cleared += Hide;
        }

        private void OnDisable()
        {
            WorldSelectionHub.Selected -= OnSelected;
            WorldSelectionHub.Cleared -= Hide;
        }

        private void OnSelected(SelectionTarget target)
        {
            var slope = target.Kind == SelectionKind.Slope ? SimulationRunner.Current?.Session?.SlopeNetwork.FindSlope(target.Id) : null;
            if (slope == null)
            {
                Hide();
                return;
            }

            Show(slope);
        }

        /// <summary>Draws the outline of <paramref name="slope"/>: its left edge down, its right edge back up.</summary>
        public void Show(Slope slope)
        {
            if (_line == null)
            {
                var go = new GameObject("SlopeSelectionOutline");
                go.transform.SetParent(transform, false);
                _line = go.AddComponent<LineRenderer>();
                _line.loop = true;
                _line.useWorldSpace = true;
                _line.widthMultiplier = LineWidthM;
                _line.numCornerVertices = 2;
                _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _line.receiveShadows = false;
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                _line.sharedMaterial = new Material(shader) { color = new Color(1f, 0.85f, 0.2f) };
                _line.startColor = _line.endColor = new Color(1f, 0.85f, 0.2f);
            }

            var p = slope.Profile;
            var step = math.max(1, p.Points.Length / 64);
            var count = (p.Points.Length - 1) / step + 1;
            var positions = new Vector3[count * 2];
            for (var k = 0; k < count; k++)
            {
                var i = math.min(k * step, p.Points.Length - 1);
                var next = p.Points[math.min(i + 1, p.Points.Length - 1)];
                var prev = p.Points[math.max(i - 1, 0)];
                var dir = math.normalizesafe(next - prev, new float2(0f, 1f));
                var side = new float2(-dir.y, dir.x) * slope.HalfWidth;
                var y = p.Heights[i] + LiftM;
                var left = p.Points[i] + side;
                var right = p.Points[i] - side;
                positions[k] = new Vector3(left.x, y, left.y);
                positions[count * 2 - 1 - k] = new Vector3(right.x, y, right.y);
            }

            _line.positionCount = positions.Length;
            _line.SetPositions(positions);
            _line.enabled = true;
            SlopeId = slope.Id;
        }

        public void Hide()
        {
            if (_line != null)
            {
                _line.enabled = false;
            }

            SlopeId = 0;
        }
    }
}
