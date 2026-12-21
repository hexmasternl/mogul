using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Mogul.Tools.Services
{
    public enum InfrastructureKind
    {
        None,
        Road,
        BusStop,
        ShuttleLine,
    }

    /// <summary>
    /// The road, bus stop and shuttle line placement mode of the Services tool (game-play-parking-roads-shuttle 6.2,
    /// 6.3). Road: tap or click a point on a road to start, then tap or click to add points; every segment is checked
    /// and coloured, the step bar shows the length, the price and the first reason; Undo last point, Confirm and Cancel
    /// (Backspace, Enter and Escape as optional extras). Bus stop: the preview snaps beside the nearest road; mouse hover
    /// moves it, a click places, a touch tap only moves it and Confirm places. Shuttle line: the built stops are shown,
    /// those that can come next highlighted; tap or click one to add it; Undo last stop, Confirm (one bus is bought with
    /// the line) and Cancel. Previews are placeholder lines and boxes in the marker material.
    /// </summary>
    [DefaultExecutionOrder(103)]
    public sealed class InfrastructureBuildMode : MonoBehaviour, IServicePlacementMode
    {
        public const string RoadKey = "infrastructure-road";
        public const string BusStopKey = "infrastructure-bus-stop";
        public const string ShuttleLineKey = "infrastructure-shuttle-line";
        public const string UndoPointText = "Undo last point";
        public const string UndoStopText = "Undo last stop";
        public const string ConfirmText = "Confirm";
        public const string NeedsShuttleResearch = "Research Shuttle bus first";
        public const string NeedsRoadResearch = "Research roads first";
        public const string AddPointText = "Tap a road to start";
        public const string ShowRoadText = "Show road";

        /// <summary>Length of the highlight pieces roads are cut into (only pieces inside the play area are shown).</summary>
        public const float HighlightPieceM = 20f;
        public const string AddStopText = "Pick at least two stops";
        public const float PickStopM = 20f;
        public const float StartSnapM = 12f;

        private static readonly Color Valid = new Color(0.25f, 0.8f, 0.35f, 0.9f);
        private static readonly Color Invalid = new Color(0.9f, 0.25f, 0.2f, 0.9f);
        private static readonly Color Chosen = new Color(0.2f, 0.45f, 0.95f, 0.9f);
        private static readonly Color Idle = new Color(0.6f, 0.6f, 0.6f, 0.7f);

        /// <summary>The design system's selection colour (`brand`, #1f5fa8), pulsing over the roads to start from.</summary>
        private static readonly Color Highlight = new Color(0x1f / 255f, 0x5f / 255f, 0xa8 / 255f, 0.85f);

        private readonly List<GameObject> _highlights = new List<GameObject>();

        [SerializeField] private ServiceBuildTool _tool;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<float2> _points = new List<float2>();
        private readonly List<int> _stops = new List<int>();
        private readonly List<GameObject> _shapes = new List<GameObject>();
        private VisualElement _layer;
        private GameObject _root;

        private bool _pressing;
        private bool _pressOverUi;
        private bool _pressTouch;
        private Vector2 _pressStart;
        private Vector2 _lastHover = new Vector2(float.NaN, float.NaN);

        public ServiceBuildTool Tool
        {
            get => _tool;
            set => _tool = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public VisualTreeAsset StepBarAsset
        {
            get => _stepBarAsset != null ? _stepBarAsset : _tool != null ? _tool.StepBarAsset : null;
            set => _stepBarAsset = value;
        }

        public InfrastructureKind Kind { get; private set; }

        public bool IsPlacing => Kind != InfrastructureKind.None;

        /// <summary>The road points so far (the first on a road).</summary>
        public IReadOnlyList<float2> Points => _points;

        /// <summary>The checked road (null with fewer than two points).</summary>
        public RoadPlan Plan { get; private set; }

        /// <summary>The checked bus stop preview.</summary>
        public BusStopPlan StopPlan { get; private set; }

        /// <summary>The stops chosen for the line, in order.</summary>
        public IReadOnlyList<int> LineStops => _stops;

        /// <summary>Why the line cannot be created yet (null when it can).</summary>
        public string LineIssue { get; private set; }

        public Quote Quote { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button UndoButton { get; private set; }

        /// <summary>The Show road button (road tool, before the first point; 44 × 44 reference pixels at least).</summary>
        public Button ShowRoadButton { get; private set; }

        /// <summary>Road pieces highlighted while the road tool waits for its first point (inside the play area only).</summary>
        public int HighlightedPieces => _highlights.Count;

        /// <summary>Where the last Show road moved the camera to.</summary>
        public float2? ShowRoadTarget { get; private set; }

        public Road BuiltRoad { get; private set; }

        public BusStop BuiltStop { get; private set; }

        public ShuttleLine BuiltLine { get; private set; }

        /// <summary>How many shapes the preview draws (segments, stop boxes and stop markers).</summary>
        public int PreviewShapes => _shapes.Count;

        /// <summary>A session to use instead of the runner's (tests).</summary>
        public GameSession SessionOverride { get; set; }

        private GameSession Session => SessionOverride ?? (_runner != null ? _runner.EnsureSession() : null);

        private static float UiScale => Mathf.Max(1f, Screen.height / 1080f);

        // --- registration -----------------------------------------------------------------------------------------

        private void Start()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            if (_tool == null)
            {
                _tool = FindFirstObjectByType<ServiceBuildTool>();
            }

            _tool?.AddMode(this);
        }

        private void OnDestroy()
        {
            if (IsPlacing)
            {
                EndPlacement();
            }

            _tool?.RemoveMode(this);
        }

        // --- IServicePlacementMode ---------------------------------------------------------------------------------

        public IEnumerable<ServiceCard> Cards
        {
            get
            {
                var session = Session;
                var prices = session?.Prices.Infrastructure ?? InfrastructurePrices.Default;
                bool Open(string id) => session == null || session.IsUnlocked(id);
                yield return new ServiceCard(RoadKey, "Road",
                        new ServiceCardLine("footprint", $"{RoadNetwork.Width:0} m wide, valley only"),
                        new ServiceCardLine("capacity", $"{prices.RoadPerMetreTaler:N0} T per metre"))
                    .WithPrice(new CardPrice(prices.RoadPerMetreTaler, true))
                    .WithLock(Open(InfrastructureItems.Road) ? null : NeedsRoadResearch);
                yield return new ServiceCard(BusStopKey, "Bus stop",
                        new ServiceCardLine("footprint", $"{InfrastructureTuning.StopSizeM.x:0} × {InfrastructureTuning.StopSizeM.y:0} m, beside a road"))
                    .WithPrice(new CardPrice(prices.BusStopTaler, false))
                    .WithLock(Open(InfrastructureItems.BusStop) ? null : NeedsShuttleResearch);
                yield return new ServiceCard(ShuttleLineKey, "Shuttle line",
                        new ServiceCardLine("footprint", "A loop of bus stops"),
                        new ServiceCardLine("capacity", $"{InfrastructureTuning.BusSeats} seats per bus"))
                    .WithPrice(new CardPrice(prices.BusTaler, true))
                    .WithLock(Open(InfrastructureItems.ShuttleLine) ? null : NeedsShuttleResearch);
            }
        }

        public static InfrastructureKind KindOf(string cardKey) => cardKey switch
        {
            RoadKey => InfrastructureKind.Road,
            BusStopKey => InfrastructureKind.BusStop,
            ShuttleLineKey => InfrastructureKind.ShuttleLine,
            _ => InfrastructureKind.None,
        };

        public void BeginPlacement(ServiceBuildTool tool, string cardKey, VisualElement layer)
        {
            var kind = KindOf(cardKey);
            if (kind == InfrastructureKind.None)
            {
                throw new ArgumentException($"'{cardKey}' is not an infrastructure card.", nameof(cardKey));
            }

            _tool = tool;
            _layer = layer;
            Kind = kind;
            BuiltRoad = null;
            BuiltStop = null;
            BuiltLine = null;
            ShowRoadTarget = null;
            _points.Clear();
            _stops.Clear();
            Plan = null;
            Quote = null;
            _root = new GameObject("Infrastructure preview");
            _root.transform.SetParent(transform, false);

            StepBar = new BuildStepBar(StepBarAsset);
            StepBar.ConfirmButton.text = kind == InfrastructureKind.BusStop ? ServiceBuildTool.PlaceText : ConfirmText;
            StepBar.Confirmed += Confirm;
            StepBar.Back += Back;
            StepBar.Cancelled += Cancel;
            if (kind != InfrastructureKind.BusStop)
            {
                UndoButton = new Button(Undo) { name = "step-bar-undo", text = kind == InfrastructureKind.Road ? UndoPointText : UndoStopText };
                UndoButton.AddToClassList("mogul-button");
                UndoButton.AddToClassList("step-bar__button");
                StepBar.Root.Q("step-bar-buttons")?.Insert(0, UndoButton);
                if (kind == InfrastructureKind.Road)
                {
                    ShowRoadButton = new Button(ShowRoad) { name = "step-bar-show-road", text = ShowRoadText };
                    ShowRoadButton.AddToClassList("mogul-button");
                    ShowRoadButton.AddToClassList("step-bar__button");
                    ShowRoadButton.style.minWidth = 44f;
                    ShowRoadButton.style.minHeight = 44f;
                    StepBar.Root.Q("step-bar-buttons")?.Insert(0, ShowRoadButton);
                }
            }

            _layer?.Add(StepBar.Root);
            if (kind == InfrastructureKind.BusStop)
            {
                var field = Session.Field;
                var start = tool.ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit)
                    ? hit
                    : new float2(field.WidthMetres, field.DepthMetres) * 0.5f;
                MoveStop(start);
            }
            else
            {
                Refresh();
            }

            ResetPointer();
        }

        public void EndPlacement()
        {
            if (!IsPlacing)
            {
                return;
            }

            Kind = InfrastructureKind.None;
            StepBar?.Root.RemoveFromHierarchy();
            StepBar = null;
            UndoButton = null;
            ShowRoadButton = null;
            ClearShapes();
            if (_root != null)
            {
                Discard(_root);
            }

            _root = null;
            _pressing = false;
            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = false;
        }

        // --- actions (the tests drive these) ---------------------------------------------------------------------

        /// <summary>A tap or click on the map at <paramref name="map"/>: adds a road point, moves the stop or picks a stop.</summary>
        public void TapMap(float2 map)
        {
            switch (Kind)
            {
                case InfrastructureKind.Road:
                    AddPoint(map);
                    break;
                case InfrastructureKind.BusStop:
                    MoveStop(map);
                    break;
                case InfrastructureKind.ShuttleLine:
                    PickStopNear(map);
                    break;
            }
        }

        /// <summary>Adds a road point; the first snaps onto the nearest road within 12 m (else "Start on a road").</summary>
        public void AddPoint(float2 map)
        {
            if (Kind != InfrastructureKind.Road)
            {
                return;
            }

            var session = Session;
            if (_points.Count == 0 && session.Roads.Nearest(map, out var onRoad, out _, out var d) && d <= StartSnapM)
            {
                map = onRoad;
            }

            if (_points.Count > 0 && math.distance(_points[_points.Count - 1], map) < 1f)
            {
                return;
            }

            _points.Add(map);
            Refresh();
        }

        /// <summary>Moves the bus stop preview; it snaps beside the nearest road.</summary>
        public void MoveStop(float2 map)
        {
            if (Kind != InfrastructureKind.BusStop)
            {
                return;
            }

            StopPlan = Session.CheckBusStop(map);
            Refresh();
        }

        /// <summary>Adds the built stop nearest <paramref name="map"/> (within 20 m) when it can come next.</summary>
        public bool PickStopNear(float2 map)
        {
            if (Kind != InfrastructureKind.ShuttleLine)
            {
                return false;
            }

            var session = Session;
            var stop = session.Shuttle.Stops.Where(s => math.distance(s.Centre, map) <= PickStopM)
                .OrderBy(s => math.distance(s.Centre, map)).FirstOrDefault();
            return stop != null && PickStop(stop.Id);
        }

        /// <summary>Adds stop <paramref name="stopId"/> to the line when it can come next.</summary>
        public bool PickStop(int stopId)
        {
            if (Kind != InfrastructureKind.ShuttleLine || !CanComeNext(stopId))
            {
                return false;
            }

            _stops.Add(stopId);
            Refresh();
            return true;
        }

        /// <summary>Whether stop <paramref name="stopId"/> can be the next stop of the line being drawn.</summary>
        public bool CanComeNext(int stopId)
        {
            if (_stops.Contains(stopId) || Session.Shuttle.FindStop(stopId) == null)
            {
                return false;
            }

            return _stops.Count == 0 || Session.CheckLineStop(_stops[_stops.Count - 1], stopId) == null;
        }

        /// <summary>Undo last point (road) or last stop (line).</summary>
        public void Undo()
        {
            if (Kind == InfrastructureKind.Road && _points.Count > 0)
            {
                _points.RemoveAt(_points.Count - 1);
                Refresh();
            }
            else if (Kind == InfrastructureKind.ShuttleLine && _stops.Count > 0)
            {
                _stops.RemoveAt(_stops.Count - 1);
                Refresh();
            }
        }

        /// <summary>Builds what is shown when it is valid and affordable, then ends the tool.</summary>
        public void Confirm()
        {
            var session = Session;
            switch (Kind)
            {
                case InfrastructureKind.Road when Plan != null && Plan.IsValid:
                    var road = new BuildRoadCommand(_points.ToList(), Quote).Execute(session);
                    if (road.Built)
                    {
                        BuiltRoad = road.Road;
                        _tool.End();
                        return;
                    }

                    break;
                case InfrastructureKind.BusStop when StopPlan.IsValid:
                    var stop = new BuildBusStopCommand(StopPlan.Centre, Quote).Execute(session);
                    if (stop.Built)
                    {
                        BuiltStop = stop.Stop;
                        _tool.End();
                        return;
                    }

                    break;
                case InfrastructureKind.ShuttleLine when LineIssue == null:
                    var line = new CreateShuttleLineCommand(_stops.ToList(), Quote).Execute(session);
                    if (line.Built)
                    {
                        BuiltLine = line.Line;
                        _tool.End();
                        return;
                    }

                    LineIssue = line.Issue;
                    break;
                default:
                    return;
            }

            if (IsPlacing)
            {
                Refresh();
            }
        }

        public void Back()
        {
            if (IsPlacing)
            {
                _tool.ReturnToPicker();
            }
        }

        public void Cancel()
        {
            if (IsPlacing)
            {
                _tool.End();
            }
        }

        // --- checking and showing ----------------------------------------------------------------------------------

        private void Refresh()
        {
            var session = Session;
            ClearShapes();
            switch (Kind)
            {
                case InfrastructureKind.Road:
                    RefreshRoad(session);
                    break;
                case InfrastructureKind.BusStop:
                    RefreshStop(session);
                    break;
                case InfrastructureKind.ShuttleLine:
                    RefreshLine(session);
                    break;
            }

            if (UndoButton != null)
            {
                UndoButton.SetEnabled(Kind == InfrastructureKind.Road ? _points.Count > 0 : _stops.Count > 0);
            }

            if (ShowRoadButton != null)
            {
                ShowRoadButton.style.display = _points.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void RefreshRoad(GameSession session)
        {
            StepBar?.SetStep("Draw the road", true);
            if (_points.Count == 0)
            {
                Plan = null;
                Quote = null;
                HighlightRoads(session);
                StepBar?.SetFigures(AddPointText);
                StepBar?.SetState(false, AddPointText);
                StepBar?.SetPrice(null, default);
                return;
            }

            var start = session.CheckRoadStart(_points[0]);
            Box(_points[0], new float2(3f, 3f), 0f, start == RoadIssue.None ? Valid : Invalid);
            if (_points.Count < 2)
            {
                Plan = null;
                Quote = null;
                StepBar?.SetFigures("Tap to add the next point");
                StepBar?.SetState(false, start == RoadIssue.None ? "Add a point" : RoadIssueText.Format(start));
                StepBar?.SetPrice(null, default);
                return;
            }

            Plan = session.CheckRoad(_points);
            for (var i = 0; i + 1 < _points.Count; i++)
            {
                var ok = Plan.SegmentIssues[i] == RoadIssue.None;
                Segment(_points[i], _points[i + 1], ok ? Valid : Invalid);
            }

            Quote = Plan.IsValid ? session.QuoteRoad(Plan.LengthM) : null;
            StepBar?.SetFigures($"{Plan.LengthM:0} m · {_points.Count} points");
            StepBar?.SetState(Plan.IsValid, Plan.IsValid ? "Ready to build" : RoadIssueText.Format(Plan.FirstIssue));
            StepBar?.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
        }

        /// <summary>
        /// Show road (game-play-main-road-cars D7): moves the camera, with the focus-move Show me uses, to the main road
        /// point inside the play area nearest the current focus.
        /// </summary>
        public void ShowRoad()
        {
            var session = Session;
            if (session == null)
            {
                return;
            }

            var controls = Mogul.Simulation.Viewing.CameraControls.Current;
            var focus = controls != null ? controls.FocusPosition.xz : session.StartAreaCentre();
            ShowRoadTarget = session.MainRoadPointNear(focus);
            controls?.FocusOn(ShowRoadTarget.Value);
        }

        /// <summary>Highlights every road inside the play area, cut into pieces of about <see cref="HighlightPieceM"/>.</summary>
        private void HighlightRoads(GameSession session)
        {
            var roads = session.Roads;
            var inside = session.InPlayArea;
            foreach (var e in roads.Edges)
            {
                var a = roads.Nodes[e.A].Position;
                var b = roads.Nodes[e.B].Position;
                var pieces = math.max(1, (int)math.ceil(math.distance(a, b) / HighlightPieceM));
                for (var i = 0; i < pieces; i++)
                {
                    var p0 = math.lerp(a, b, i / (float)pieces);
                    var p1 = math.lerp(a, b, (i + 1) / (float)pieces);
                    if (!inside((p0 + p1) * 0.5f))
                    {
                        continue;
                    }

                    var shape = Segment(p0, p1, Highlight);
                    if (shape != null)
                    {
                        _highlights.Add(shape);
                    }
                }
            }
        }

        /// <summary>Pulses the road highlight between faint and strong, about once a second.</summary>
        private void PulseHighlight()
        {
            if (_highlights.Count == 0)
            {
                return;
            }

            var colour = Highlight;
            colour.a = 0.45f + 0.4f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f));
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_Color", colour);
            foreach (var shape in _highlights)
            {
                if (shape != null)
                {
                    shape.GetComponent<MeshRenderer>().SetPropertyBlock(block);
                }
            }
        }

        private void RefreshStop(GameSession session)
        {
            StepBar?.SetStep("Place the bus stop", true);
            Box(StopPlan.Centre, InfrastructureTuning.StopSizeM, StopPlan.YawDegrees, StopPlan.IsValid ? Valid : Invalid);
            Quote = StopPlan.IsValid ? session.QuoteBusStop() : null;
            StepBar?.SetFigures($"{InfrastructureTuning.StopSizeM.x:0} × {InfrastructureTuning.StopSizeM.y:0} m");
            StepBar?.SetState(StopPlan.IsValid, StopPlan.IsValid ? "Ready to place" : BusStopIssueText.Format(StopPlan.Issue));
            StepBar?.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
        }

        private void RefreshLine(GameSession session)
        {
            StepBar?.SetStep("Pick the stops", true);
            foreach (var stop in session.Shuttle.Stops)
            {
                var colour = _stops.Contains(stop.Id) ? Chosen : CanComeNext(stop.Id) ? Valid : Idle;
                Box(stop.Centre, InfrastructureTuning.StopSizeM + 2f, stop.YawDegrees, colour);
            }

            for (var i = 0; i + 1 < _stops.Count; i++)
            {
                Segment(session.Shuttle.FindStop(_stops[i]).Centre, session.Shuttle.FindStop(_stops[i + 1]).Centre, Chosen);
            }

            LineIssue = _stops.Count < 2 ? AddStopText : session.CheckLineStop(_stops[_stops.Count - 1], _stops[0]);
            Quote = LineIssue == null ? session.QuoteBus() : null;
            var names = _stops.Select(id => session.Shuttle.FindStop(id)?.Name ?? id.ToString());
            StepBar?.SetFigures(_stops.Count == 0 ? "Tap a stop to start" : string.Join(" → ", names));
            StepBar?.SetState(LineIssue == null, LineIssue ?? "Ready: one bus comes with the line");
            StepBar?.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
        }

        private void ClearShapes()
        {
            foreach (var shape in _shapes)
            {
                if (shape != null)
                {
                    Discard(shape);
                }
            }

            _shapes.Clear();
            _highlights.Clear();
        }

        private static void Discard(GameObject o)
        {
            if (Application.isPlaying)
            {
                Destroy(o);
            }
            else
            {
                DestroyImmediate(o);
            }
        }

        private Vector3 World(float2 p)
        {
            var field = Session.Field;
            return new Vector3(p.x, Session.Profile.ToWorldY(field.AltitudeAt(p.x, p.y)) + 0.4f, p.y);
        }

        private GameObject Segment(float2 a, float2 b, Color colour)
        {
            var length = math.distance(a, b);
            if (length < 0.01f)
            {
                return null;
            }

            var shape = Shape("segment", colour);
            var wa = World(a);
            var wb = World(b);
            shape.transform.position = (wa + wb) * 0.5f;
            shape.transform.rotation = Quaternion.LookRotation(wb - wa);
            shape.transform.localScale = new Vector3(RoadNetwork.Width, 0.3f, Vector3.Distance(wa, wb));
            return shape;
        }

        private void Box(float2 centre, float2 size, float yawDegrees, Color colour)
        {
            var shape = Shape("box", colour);
            shape.transform.position = World(centre);
            // BuildingFootprint yaw is clockwise from +Z with local X across; Unity's Y rotation matches.
            shape.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            shape.transform.localScale = new Vector3(size.x, 0.6f, size.y);
        }

        private GameObject Shape(string name, Color colour)
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shape.name = name;
            var collider = shape.GetComponent<Collider>();
            if (collider != null)
            {
                DestroyImmediate(collider); // never in the way of the terrain ray
            }

            shape.transform.SetParent(_root != null ? _root.transform : transform, false);
            var renderer = shape.GetComponent<MeshRenderer>();
            if (_tool != null && _tool.Marker != null)
            {
                renderer.sharedMaterial = _tool.Marker;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_Color", colour);
            renderer.SetPropertyBlock(block);
            _shapes.Add(shape);
            return shape;
        }

        // --- input -------------------------------------------------------------------------------------------------

        private void Update()
        {
            if (!IsPlacing)
            {
                return;
            }

            PulseHighlight();
            BuildPointer.RotateKeysClaimed = true;
            ReadKeyboard();
            if (IsPlacing)
            {
                ReadPointer();
            }
        }

        private void ResetPointer()
        {
            _pressing = false;
            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = IsPlacing;
            var pointer = Pointer.current;
            _lastHover = pointer != null ? pointer.position.ReadValue() : new Vector2(float.NaN, float.NaN);
        }

        private void ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Mogul.Simulation.Viewing.TextInputFocus.Active)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Back();
                return;
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                Undo();
            }

            var focused = _layer?.panel?.focusController?.focusedElement as VisualElement;
            var onToolButton = focused is Button && _layer.Contains(focused);
            if (!onToolButton && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                StepBar?.Submit();
            }
        }

        private void ReadPointer()
        {
            var screen = Touchscreen.current;
            Pointer pointer = screen != null && (screen.press.isPressed || screen.press.wasPressedThisFrame || screen.press.wasReleasedThisFrame
                                                 || (_pressing && _pressTouch))
                ? screen
                : Pointer.current;
            if (pointer == null)
            {
                return;
            }

            var position = pointer.position.ReadValue();
            var touch = pointer is Touchscreen;
            if (pointer.press.wasPressedThisFrame)
            {
                _pressing = true;
                _pressStart = position;
                _pressTouch = touch;
                _pressOverUi = IsOverUi(position);
            }

            if (!_pressing)
            {
                // Mouse hover moves the bus stop preview (taps and clicks do it for touch).
                if (!touch && Kind == InfrastructureKind.BusStop && position != _lastHover)
                {
                    _lastHover = position;
                    if (!IsOverUi(position) && _tool.ScreenToMap(position, out var hover))
                    {
                        MoveStop(hover);
                    }
                }

                return;
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                var tap = !_pressOverUi && Vector2.Distance(position, _pressStart) <= ServiceBuildTool.TapSlopPixels * UiScale;
                var wasTouch = _pressTouch;
                _pressing = false;
                _lastHover = position;
                if (tap && _tool.ScreenToMap(position, out var map))
                {
                    TapMap(map);
                    if (!wasTouch && Kind == InfrastructureKind.BusStop && StopPlan.IsValid)
                    {
                        Confirm(); // a mouse click places the stop; a tap only moves it
                    }
                }
            }
        }

        private bool IsOverUi(Vector2 screen)
        {
            var panel = _layer?.panel;
            if (panel == null)
            {
                return false;
            }

            var picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
            for (var e = picked; e != null; e = e.parent)
            {
                if (e is Button || e.ClassListContains("panel"))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
