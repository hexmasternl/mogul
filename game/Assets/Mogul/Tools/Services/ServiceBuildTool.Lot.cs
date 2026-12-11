using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.UI.Build;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Services
{
    /// <summary>
    /// The parking lot's resize handles (game-play-parking-roads-shuttle 6.1): four 44 × 44 handles at the corners of
    /// the lot preview. Dragging one (mouse or touch, through UI Toolkit pointer events) keeps the opposite corner where
    /// it is and snaps the sides to the 5 m step. The step bar shows the spaces, the price and whether a road reaches the
    /// lot's entrance.
    /// </summary>
    public sealed partial class ServiceBuildTool
    {
        public const float HandleSizePx = 44f;
        public const string HandleClass = "lot-handle";
        public const string NotConnectedText = "Not connected to a road";
        public const string ConnectsText = "Connects to road";

        /// <summary>The corner signs in the lot's own frame (x right, y forward), in handle order.</summary>
        public static readonly float2[] CornerSigns = { new float2(-1f, -1f), new float2(1f, -1f), new float2(1f, 1f), new float2(-1f, 1f) };

        private readonly VisualElement[] _handles = new VisualElement[4];
        private int _lotHandle = -1;

        /// <summary>The size of the lot being placed, in metres (sides snapped to 5 m, within the lot type's range).</summary>
        public float2 LotSize { get; private set; } = ParkingLotDesign.FootprintM;

        /// <summary>Whether the end of the entry road of the lot being placed is by a road reachable from the map edge.</summary>
        public bool LotConnected { get; private set; }

        /// <summary>The handles shown while placing a lot (null entries otherwise).</summary>
        public System.Collections.Generic.IReadOnlyList<VisualElement> LotHandles => _handles;

        /// <summary>The map position of a lot corner (0..3, see <see cref="CornerSigns"/>).</summary>
        public float2 LotCorner(int corner) =>
            ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, CornerSigns[corner] * LotSize * 0.5f);

        /// <summary>Sets the lot size directly (clamped and snapped) and checks the placement again.</summary>
        public void SetLotSize(float2 sizeM)
        {
            LotSize = LotType.ClampSize(sizeM);
            if (IsPlacingLot)
            {
                Recheck();
            }
        }

        /// <summary>Drags lot corner <paramref name="corner"/> to <paramref name="map"/>, keeping the opposite corner fixed.</summary>
        public void ResizeLot(int corner, float2 map)
        {
            if (!IsPlacingLot || corner < 0 || corner > 3)
            {
                return;
            }

            var sign = CornerSigns[corner];
            var opposite = ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, -sign * LotSize * 0.5f);
            var right = ServiceBuildingPlacement.ToWorld(float2.zero, YawDegrees, new float2(1f, 0f));
            var forward = ServiceBuildingPlacement.ToWorld(float2.zero, YawDegrees, new float2(0f, 1f));
            var d = map - opposite;
            var size = LotType.ClampSize(new float2(math.dot(d, right) * sign.x, math.dot(d, forward) * sign.y));
            LotSize = size;
            Centre = ServiceBuildingPlacement.ToWorld(opposite, YawDegrees, sign * size * 0.5f);
            Recheck();
        }

        private void ShowLot(GameSession session)
        {
            var roads = session.Roads;
            var end = ParkingLotDesign.EntryRoadEndOf(Centre, YawDegrees, LotSize);
            LotConnected = roads.IsReachable(end, InfrastructureTuning.LotConnectM);
            Preview.Lot?.SetEntryRoadConnected(LotConnected);
            var spaces = ParkingLotDesign.SpacesOf(LotSize);
            var connection = LotConnected ? ConnectsText : NotConnectedText;
            var figures = $"{LotSize.x:0} × {LotSize.y:0} m · {spaces} spaces · {ParkingLotDesign.CapacityOf(spaces)} visitors · {connection}";
            StepBar.SetFigures(figures);
            StepBar.SetState(Check.IsValid, Check.IsValid ? connection : UI.Build.Services.ServiceIssueText.Format(Check.Issue));
            var quote = Check.IsValid ? session.QuoteParkingLot(Check, LotSize, LotType.Id) : null;
            StepBar.SetPrice(quote, quote != null ? session.CanAfford(quote) : default);
            EnsureLotHandles();
        }

        private void EnsureLotHandles()
        {
            if (_layer == null || _handles[0] != null)
            {
                return;
            }

            for (var i = 0; i < 4; i++)
            {
                var corner = i;
                var handle = new VisualElement { name = "lot-handle-" + i, pickingMode = PickingMode.Position };
                handle.AddToClassList(HandleClass);
                handle.AddToClassList("panel"); // the pointer over a handle counts as over the UI
                handle.style.position = Position.Absolute;
                handle.style.width = HandleSizePx;
                handle.style.height = HandleSizePx;
                handle.style.backgroundColor = new Color(1f, 1f, 1f, 0.85f);
                handle.style.borderTopLeftRadius = handle.style.borderTopRightRadius =
                    handle.style.borderBottomLeftRadius = handle.style.borderBottomRightRadius = HandleSizePx * 0.5f;
                handle.RegisterCallback<PointerDownEvent>(e =>
                {
                    _lotHandle = corner;
                    handle.CapturePointer(e.pointerId);
                    e.StopPropagation();
                });
                handle.RegisterCallback<PointerMoveEvent>(e =>
                {
                    if (_lotHandle == corner && handle.HasPointerCapture(e.pointerId) && handle.panel != null)
                    {
                        var pointer = UnityEngine.InputSystem.Pointer.current;
                        if (pointer != null && ScreenToMap(pointer.position.ReadValue(), out var map))
                        {
                            ResizeLot(corner, map);
                        }

                        e.StopPropagation();
                    }
                });
                handle.RegisterCallback<PointerUpEvent>(e =>
                {
                    _lotHandle = -1;
                    handle.ReleasePointer(e.pointerId);
                    e.StopPropagation();
                });
                _handles[i] = handle;
                _layer.Add(handle);
            }
        }

        private void PlaceLotHandles()
        {
            if (!IsPlacingLot)
            {
                HideLotHandles();
                return;
            }

            var camera = Camera;
            var session = Session;
            if (camera == null || session?.Field == null || _handles[0] == null || _handles[0].panel == null)
            {
                return;
            }

            for (var i = 0; i < 4; i++)
            {
                var c = LotCorner(i);
                var world = new Vector3(c.x, Mogul.Simulation.Terrain.MapAltitude.ToWorldY(session.Field.AltitudeAt(c.x, c.y)), c.y);
                var screen = camera.WorldToScreenPoint(world);
                var handle = _handles[i];
                handle.style.display = screen.z > 0f ? DisplayStyle.Flex : DisplayStyle.None;
                var panel = RuntimePanelUtils.ScreenToPanel(handle.panel, new Vector2(screen.x, Screen.height - screen.y));
                handle.style.left = panel.x - HandleSizePx * 0.5f;
                handle.style.top = panel.y - HandleSizePx * 0.5f;
            }
        }

        private void HideLotHandles()
        {
            _lotHandle = -1;
            for (var i = 0; i < 4; i++)
            {
                _handles[i]?.RemoveFromHierarchy();
                _handles[i] = null;
            }
        }
    }
}
