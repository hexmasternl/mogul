using System;
using System.Collections.Generic;
using Mogul.Presentation.Slopes;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.UI.Build.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Terrain
{
    /// <summary>
    /// Draw slope (spec slope-creator, design §1): 1. start zone, 2. end zone, 3. shape. In steps 1 and 2 a round
    /// zone follows the pointer (the screen centre on touch), snaps to existing zones and shows its lift connection;
    /// a tap places it. In step 3 the slope is previewed as a white strip with a blue mask and centre line; dragging
    /// the line adds a bend point, dragging a bend point moves it, a tap selects one for Remove point; the size
    /// control sets the width. Confirm builds through <see cref="GameSession.BuildSlope"/> and starts again at step 1.
    /// </summary>
    public sealed class DrawSlopeOption : IStepwiseTerrainOption
    {
        public const string OptionId = "slope";

        /// <summary>While dragging, the line is planned every this many metres (full detail after release; design Risks).</summary>
        public const float DragSampleStep = 5f;

        private readonly Func<GameSession> _session;
        private readonly Func<BaseMapLoader> _loader;
        private readonly Transform _parent;
        private readonly Material _marker;
        private readonly Material _translucent;
        private readonly Func<VisualElement> _layer;
        private readonly Func<Camera> _camera;
        private readonly List<float2> _bends = new List<float2>();
        private readonly Stack<Memento> _undo = new Stack<Memento>();
        private readonly List<FloatingSpentAmount> _floating = new List<FloatingSpentAmount>();
        private readonly List<StepAction> _actions;

        private int _grab = -1;
        private int _insertAt = -1;
        private bool _grabZone;
        private bool _dragMoved;
        private float _handleRadius = 4f;
        private SlopePlan _dragPlan;

        public DrawSlopeOption(Func<GameSession> session, Func<BaseMapLoader> loader, Transform parent, Material marker, Material translucent,
            Func<VisualElement> layer = null, Func<Camera> camera = null)
        {
            _session = session;
            _loader = loader;
            _parent = parent;
            _marker = marker;
            _translucent = translucent;
            _layer = layer;
            _camera = camera;
            _actions = new List<StepAction>
            {
                new StepAction("slope-undo", SlopeEditText.Undo, () => CanUndo, Undo),
                new StepAction("slope-remove-point", SlopeEditText.RemovePoint, () => Step == 3 && Selected >= 0, RemoveSelectedPoint),
                new StepAction(MergeActionId, SlopeEditText.MergeInto(0), () => MergeCandidate != null && !MergeConfirmOpen, RequestMerge,
                    () => MergeCandidate != null && !MergeConfirmOpen, () => SlopeEditText.MergeInto(MergeCandidate?.Host.Id ?? 0)),
                new StepAction(MergeConfirmActionId, SlopeEditText.MergeConfirm, () => MergeConfirmOpen, ConfirmMerge, () => MergeConfirmOpen),
                new StepAction(MergeCancelActionId, SlopeEditText.MergeCancel, () => MergeConfirmOpen, CancelMerge, () => MergeConfirmOpen),
            };
            Reset();
        }

        /// <summary>A zone as placed or previewed: centre, diameter and the existing zone it joins (0: a new zone).</summary>
        public readonly struct ZoneChoice
        {
            public ZoneChoice(float2 centre, float diameter, int zoneId, int hostSlopeId = 0, float hostDistance = 0f)
            {
                Centre = centre;
                Diameter = diameter;
                ZoneId = zoneId;
                HostSlopeId = hostSlopeId;
                HostDistance = hostDistance;
            }

            /// <summary>The slope a junction zone lies on (0: not a junction zone; game-play-slope-merging).</summary>
            public int HostSlopeId { get; }

            /// <summary>Metres along the host's run of a junction zone.</summary>
            public float HostDistance { get; }

            /// <summary>Whether the zone is a junction zone on a built slope: shared, never moved or resized.</summary>
            public bool IsJunction => HostSlopeId > 0;

            public float2 Centre { get; }

            public float Diameter { get; }

            public int ZoneId { get; }

            public bool Joins => ZoneId > 0;
        }

        private readonly struct Memento
        {
            public Memento(DrawSlopeOption o)
            {
                Step = o.Step;
                ZoneDiameter = o.ZoneDiameter;
                StartZone = o.StartZone;
                EndZone = o.EndZone;
                Bends = o._bends.ToArray();
                Width = o.Width;
                Selected = o.Selected;
                SelectedZone = o.SelectedZone;
            }

            public int Step { get; }
            public float ZoneDiameter { get; }
            public ZoneChoice StartZone { get; }
            public ZoneChoice EndZone { get; }
            public float2[] Bends { get; }
            public float Width { get; }
            public int Selected { get; }
            public int SelectedZone { get; }
        }

        public string Id => OptionId;

        public string Label => SlopeEditText.DrawSlope;

        public int Step { get; private set; } = 1;

        public string StepTitle => SlopeEditText.StepTitle(Step);

        public bool ShowBack => Step > 1;

        /// <summary>The size new zones get (m); a snapped preview shows the existing zone's size instead.</summary>
        public float ZoneDiameter { get; private set; }

        public float Width { get; private set; }

        /// <summary>The zone size in steps 1–2, the width in step 3.</summary>
        public float Side => Step == 3 ? (SelectedZone != 0 ? SelectedZoneChoice.Diameter : Width) : Preview.Diameter;

        /// <summary>The zone under the pointer in steps 1–2 (snapped to an existing zone when its centre is inside one).</summary>
        public ZoneChoice Preview { get; private set; }

        public ZoneChoice StartZone { get; private set; }

        public ZoneChoice EndZone { get; private set; }

        public IReadOnlyList<float2> Bends => _bends;

        /// <summary>The selected bend point, or −1.</summary>
        public int Selected { get; private set; } = -1;

        /// <summary>The placed zone selected in step 3: 0 none, 1 the start zone, 2 the end zone (slope-creator "Select and move a placed zone").</summary>
        public int SelectedZone { get; private set; }

        /// <summary>The selected placed zone, or default.</summary>
        public ZoneChoice SelectedZoneChoice => SelectedZone == 1 ? StartZone : SelectedZone == 2 ? EndZone : default;

        /// <summary>Whether the selected zone can be moved and resized (a zone joined from an existing slope cannot).</summary>
        public bool SelectedZoneEditable => SelectedZone != 0 && !SelectedZoneChoice.Joins && !SelectedZoneChoice.IsJunction;

        /// <summary>The built slope the slope being drawn joins (its end zone is a junction zone on it), or 0.</summary>
        public int JoinsSlopeId => Step == 3 ? EndZone.HostSlopeId : 0;

        /// <summary>Whether the last zone drag stopped because the end would have come above the start.</summary>
        public bool ZoneMoveBlocked { get; private set; }

        public bool CanUndo => _undo.Count > 0;

        public bool IsPinned => Step == 3;

        /// <summary>The figures of the slope on show (null outside step 3 and while dragging).</summary>
        public SlopeEstimate Estimate { get; private set; }

        /// <summary>
        /// The built slope the slope on show can merge into, with its merge point (slope-creator "Merge button"); found
        /// after every step-3 change, null while dragging or without a candidate.
        /// </summary>
        public SlopeMergeCandidate MergeCandidate => Step == 3 && _dragPlan == null ? Estimate?.Merge : null;

        /// <summary>The plan on show: the full estimate's or the coarse one while dragging.</summary>
        public SlopePlan Plan => _dragPlan ?? Estimate?.Plan;

        /// <summary>The names of the lifts the zone preview connects to (top exits in step 1, base entrances in step 2).</summary>
        public IReadOnlyList<string> PreviewConnections { get; private set; } = Array.Empty<string>();

        /// <summary>In step 2: whether the end preview lies lower than the start.</summary>
        public bool PreviewValid { get; private set; } = true;

        public bool IsValidPlacement => Step == 3 ? Plan != null && Plan.IsValid : PreviewValid;

        public bool CanConfirm => Step == 3 && Estimate != null && Estimate.Plan.IsValid && Affordability.IsOk && _dragPlan == null && !MergeConfirmOpen;

        public Mogul.Simulation.Economy.Quote Quote => Step == 3 && Estimate != null && Estimate.Plan.IsValid ? Estimate.Quote : null;

        public Mogul.Simulation.Economy.Affordability Affordability =>
            Quote != null && Session != null ? Session.CanAfford(Quote) : default;

        public string Figures
        {
            get
            {
                if (Step == 3)
                {
                    var shape = Estimate != null ? SlopeEditText.ShapeFigures(Estimate, Colour, JoinsSlopeId) : Plan != null ? SlopeEditText.LengthText(Plan.Length) : string.Empty;
                    shape = Plan != null ? shape + " · " + SlopeEditText.SectionLegend : shape;
                    if (SelectedZone == 0)
                    {
                        return shape;
                    }

                    var zone = SelectedZoneChoice;
                    var head = SlopeEditText.ZoneText(zone.Diameter);
                    foreach (var name in ConnectionsOf(zone, SelectedZone == 1))
                    {
                        head += " · " + SlopeEditText.ConnectedText(name);
                    }

                    if (zone.Joins || zone.IsJunction)
                    {
                        head += " · " + SlopeEditText.SharedZone;
                    }

                    return head + " · " + shape;
                }

                var text = SlopeEditText.ZoneText(Preview.Diameter);
                foreach (var name in PreviewConnections)
                {
                    text += " · " + SlopeEditText.ConnectedText(name);
                }

                if (Preview.Joins)
                {
                    text += " · " + SlopeEditText.JoinedZone;
                }

                return text;
            }
        }

        public string Reason => Step switch
        {
            1 => SlopeEditText.PlaceStart,
            2 => PreviewValid ? SlopeEditText.PlaceEnd : SlopeTexts.Issue(SlopeIssueKind.EndNotLower),
            _ => MergeConfirmOpen ? MergeQuestion : ZoneMoveBlocked ? SlopeTexts.Issue(SlopeIssueKind.EndNotLower) : Plan != null ? SlopeEditText.ShapeReason(Plan) : string.Empty,
        };

        public string SizeText => Step == 3 && SelectedZone == 0 ? SlopeEditText.WidthText(Width) : SlopeEditText.ZoneText(Side);

        public string SmallerLabel => Step == 3 && SelectedZone == 0 ? SlopeEditText.Narrower : SlopeEditText.Smaller;

        public string LargerLabel => Step == 3 && SelectedZone == 0 ? SlopeEditText.Wider : SlopeEditText.Larger;

        public bool CapturesWheel => Step < 3 || SelectedZone != 0;

        public IReadOnlyList<StepAction> Actions => _actions;

        public SlopePreviewView View { get; private set; }

        /// <summary>
        /// Whether the map's steepness overlay is on (slope-creator "Steepness overlay while drawing"): Draw slope forces it
        /// through <see cref="Mogul.Simulation.Viewing.MapOverlayService.PushOverride"/> and restores the player's overlay when it ends.
        /// </summary>
        public bool ShowsSteepness => Mogul.Simulation.Viewing.MapOverlayService.HasCurrent
                                      && Mogul.Simulation.Viewing.MapOverlayService.Current.IsActive(Mogul.Simulation.Viewing.MapOverlayIds.Steepness);

        private bool _overriding;

        /// <summary>The floating spent amounts still on screen.</summary>
        public IReadOnlyList<FloatingSpentAmount> Floating => _floating;

        /// <summary>The result of the last Confirm that reached the session.</summary>
        public SlopeBuildResult LastResult { get; private set; }

        private GameSession Session => _session();

        // --- lifecycle -------------------------------------------------------------------------------------------

        public void Begin()
        {
            Reset();
            View = SlopePreviewView.Create(_parent, _marker, _translucent);
            _overriding = Mogul.Simulation.Viewing.MapOverlayService.Current.PushOverride(Mogul.Simulation.Viewing.MapOverlayIds.Steepness);
            BuildPointer.ScrollClaimed = true;
        }

        public void End()
        {
            BuildPointer.ScrollClaimed = false;
            ClearHighlight();
            View?.Dispose();
            if (_overriding && Mogul.Simulation.Viewing.MapOverlayService.HasCurrent)
            {
                Mogul.Simulation.Viewing.MapOverlayService.Current.PopOverride();
            }

            _overriding = false;
            View = null;
            foreach (var f in _floating)
            {
                f.Label.RemoveFromHierarchy();
            }

            _floating.Clear();
            Reset();
        }

        private void Reset()
        {
            Step = 1;
            ZoneDiameter = SlopeLimits.ZoneDefault;
            Width = SlopeLimits.WidthDefault;
            Preview = new ZoneChoice(Preview.Centre, ZoneDiameter, 0);
            StartZone = default;
            EndZone = default;
            _bends.Clear();
            Selected = -1;
            SelectedZone = 0;
            ZoneMoveBlocked = false;
            MergeConfirmOpen = false;
            _grabZone = false;
            Estimate = null;
            _dragPlan = null;
            _undo.Clear();
            PreviewConnections = Array.Empty<string>();
            PreviewValid = true;
            _grab = -1;
            _insertAt = -1;
        }

        // --- steps 1 and 2: zones --------------------------------------------------------------------------------

        public void Follow(float2 map)
        {
            if (Step == 3)
            {
                return;
            }

            UpdatePreview(map);
            Draw();
        }

        public void Pin(float2 map) => Tap(map, _handleRadius);

        public void Tap(float2 map, float radius)
        {
            switch (Step)
            {
                case 1:
                    UpdatePreview(map);
                    Push();
                    StartZone = Preview;
                    Step = 2;
                    UpdatePreview(map);
                    Draw();
                    break;
                case 2:
                    UpdatePreview(map);
                    if (!PreviewValid)
                    {
                        Draw();
                        return;
                    }

                    Push();
                    EndZone = Preview;
                    Step = 3;
                    Replan();
                    break;
                default:
                    ZoneMoveBlocked = false;
                    Selected = NearestBend(map, math.max(radius, _handleRadius));
                    if (Selected >= 0)
                    {
                        SelectedZone = 0;
                    }
                    else if (SelectedZoneEditable && math.distance(map, SelectedZoneChoice.Centre) <= math.max(radius, _handleRadius))
                    {
                        // A tap on the selected zone's handle keeps it selected.
                    }
                    else if (Plan != null && Plan.Outline.Nearest(map).Distance <= radius)
                    {
                        SelectedZone = 0; // on the centre line: that is for bending, not for zones
                    }
                    else
                    {
                        SelectedZone = ZoneAt(map);
                    }

                    Draw();
                    break;
            }
        }

        /// <summary>The placed zone holding <paramref name="map"/> in step 3 (1 start, 2 end, the nearer centre when both do), or 0.</summary>
        private int ZoneAt(float2 map)
        {
            var inStart = math.distance(map, StartZone.Centre) <= StartZone.Diameter * 0.5f;
            var inEnd = math.distance(map, EndZone.Centre) <= EndZone.Diameter * 0.5f;
            if (inStart && inEnd)
            {
                return math.distance(map, StartZone.Centre) <= math.distance(map, EndZone.Centre) ? 1 : 2;
            }

            return inStart ? 1 : inEnd ? 2 : 0;
        }

        /// <summary>Selects a placed zone in step 3 (1 start, 2 end, 0 none), as a tap inside it does.</summary>
        public void SelectZone(int zone)
        {
            if (Step != 3)
            {
                return;
            }

            SelectedZone = zone == 1 || zone == 2 ? zone : 0;
            if (SelectedZone != 0)
            {
                Selected = -1;
            }

            Draw();
        }

        /// <summary>Cancel: the slope being drawn is discarded and drawing starts again at step 1.</summary>
        public void Unpin()
        {
            var at = Preview.Centre;
            ClearHighlight();
            Reset();
            View?.HideAll();
            UpdatePreview(at);
            Draw();
        }

        public void Back()
        {
            MergeConfirmOpen = false;
            if (Step == 3)
            {
                Step = 2;
                EndZone = default;
                _bends.Clear();
                Selected = -1;
                SelectedZone = 0;
                Estimate = null;
                _dragPlan = null;
                ClearHighlight();
                View?.HideSlope();
                UpdatePreview(Preview.Centre);
                Draw();
            }
            else if (Step == 2)
            {
                Step = 1;
                StartZone = default;
                View?.HideZone(false);
                UpdatePreview(Preview.Centre);
                Draw();
            }
        }

        public void Resize(int steps)
        {
            if (steps == 0)
            {
                return;
            }

            if (Step == 3)
            {
                if (SelectedZone != 0)
                {
                    ResizeSelectedZone(steps);
                }
                else
                {
                    ChangeWidth(steps);
                }

                return;
            }

            if (Preview.Joins)
            {
                return; // a joined zone keeps its size
            }

            var next = SlopeLimits.StepZone(ZoneDiameter, steps);
            if (next == ZoneDiameter)
            {
                return;
            }

            Push();
            ZoneDiameter = next;
            UpdatePreview(Preview.Centre);
            Draw();
        }

        /// <summary>Narrower/Wider (and - / =): the slope's one width, in 5 m steps from 15 to 80 m.</summary>
        public void ChangeWidth(int steps)
        {
            var next = SlopeLimits.StepWidth(Width, steps);
            if (next == Width)
            {
                return;
            }

            Push();
            Width = next;
            if (Step == 3)
            {
                Replan();
            }
        }

        /// <summary>Smaller/Larger (wheel, [ and ]) on the zone selected in step 3; a joined zone keeps its size.</summary>
        private void ResizeSelectedZone(int steps)
        {
            if (!SelectedZoneEditable)
            {
                return;
            }

            var zone = SelectedZoneChoice;
            var next = SlopeLimits.StepZone(zone.Diameter, steps);
            if (next == zone.Diameter)
            {
                return;
            }

            Push();
            ZoneMoveBlocked = false;
            SetSelectedZone(new ZoneChoice(zone.Centre, next, 0));
            Replan();
        }

        private void SetSelectedZone(ZoneChoice zone)
        {
            if (SelectedZone == 1)
            {
                StartZone = zone;
            }
            else if (SelectedZone == 2)
            {
                EndZone = zone;
            }
        }

        /// <summary>Whether a new place for the selected zone keeps the end lower than the start.</summary>
        private bool ZonePlaceValid(float2 centre)
        {
            var field = Session?.Field;
            if (field == null)
            {
                return true;
            }

            return SelectedZone == 2
                ? field.AltitudeAt(centre.x, centre.y) < field.AltitudeAt(StartZone.Centre.x, StartZone.Centre.y)
                : field.AltitudeAt(centre.x, centre.y) > field.AltitudeAt(EndZone.Centre.x, EndZone.Centre.y);
        }

        /// <summary>The lifts a zone connects to: top exits for a start zone, base entrances for an end zone.</summary>
        private IReadOnlyList<string> ConnectionsOf(ZoneChoice zone, bool start)
        {
            var names = new List<string>();
            var session = Session;
            if (session == null)
            {
                return names;
            }

            var r = zone.Diameter * 0.5f;
            foreach (var ends in session.LiftEnds())
            {
                var point = start ? ends.Exit : ends.Entrance;
                if (math.distancesq(point, zone.Centre) <= r * r && !names.Contains(ends.Name))
                {
                    names.Add(ends.Name);
                }
            }

            return names;
        }

        public bool IsOnPinned(float2 map) => false;

        private void UpdatePreview(float2 map)
        {
            var session = Session;
            var zone = session?.SlopeNetwork.ZoneAt(map);
            Preview = zone != null ? new ZoneChoice(zone.Centre, zone.Diameter, zone.Id, zone.HostSlopeId, zone.HostDistance) : new ZoneChoice(map, ZoneDiameter, 0);
            var names = new List<string>();
            if (session != null)
            {
                var r = Preview.Diameter * 0.5f;
                foreach (var ends in session.LiftEnds())
                {
                    var point = Step == 1 ? ends.Exit : ends.Entrance;
                    if (math.distancesq(point, Preview.Centre) <= r * r && !names.Contains(ends.Name))
                    {
                        names.Add(ends.Name);
                    }
                }
            }

            PreviewConnections = names;
            PreviewValid = Step != 2 || session?.Field == null
                                     || session.Field.AltitudeAt(Preview.Centre.x, Preview.Centre.y) < session.Field.AltitudeAt(StartZone.Centre.x, StartZone.Centre.y);
        }

        // --- step 3: shape ---------------------------------------------------------------------------------------

        public bool TryGrab(float2 map, float radius)
        {
            _grab = -1;
            _insertAt = -1;
            _grabZone = false;
            _dragMoved = false;
            if (Step != 3 || Plan == null)
            {
                return false;
            }

            var bend = NearestBend(map, math.max(radius, _handleRadius));
            if (bend >= 0)
            {
                _grab = bend;
                return true;
            }

            // The selected zone's centre handle comes before the centre line, which starts or ends under it.
            if (SelectedZoneEditable && math.distance(map, SelectedZoneChoice.Centre) <= math.max(radius, _handleRadius))
            {
                _grabZone = true;
                ZoneMoveBlocked = false;
                return true;
            }

            var (distance, along) = Plan.Outline.Nearest(map);
            if (distance > radius)
            {
                return false;
            }

            _insertAt = 0;
            foreach (var b in _bends)
            {
                if (Plan.Outline.Nearest(b).Along < along)
                {
                    _insertAt++;
                }
            }

            return true;
        }

        public void Drag(float2 map)
        {
            if (_grabZone)
            {
                DragZone(map);
                return;
            }

            if (_grab < 0 && _insertAt < 0)
            {
                return;
            }

            if (!_dragMoved)
            {
                Push();
                _dragMoved = true;
                if (_grab < 0)
                {
                    _bends.Insert(_insertAt, map);
                    _grab = _insertAt;
                }
            }

            _bends[_grab] = map;
            Selected = _grab;
            var session = Session;
            if (session?.Field != null)
            {
                _dragPlan = session.PlanSlope(Request(), DragSampleStep);
                Estimate = null;
                Draw();
            }
        }

        /// <summary>
        /// Moves the selected zone with its handle; the centre line's end follows. The end zone stops at its last place
        /// lower than the start (and the start at its last place higher than the end), with the reason in the step bar.
        /// </summary>
        private void DragZone(float2 map)
        {
            if (!ZonePlaceValid(map))
            {
                ZoneMoveBlocked = true;
                Draw();
                return;
            }

            if (!_dragMoved)
            {
                Push();
                _dragMoved = true;
            }

            ZoneMoveBlocked = false;
            SetSelectedZone(new ZoneChoice(map, SelectedZoneChoice.Diameter, 0));
            var session = Session;
            if (session?.Field != null)
            {
                _dragPlan = session.PlanSlope(Request(), DragSampleStep);
                Estimate = null;
                Draw();
            }
        }

        public void Release(float2 map)
        {
            var moved = _dragMoved;
            var grabbedBend = _grab;
            var blocked = ZoneMoveBlocked;
            _grab = -1;
            _insertAt = -1;
            _grabZone = false;
            _dragMoved = false;
            if (moved)
            {
                Replan();
                ZoneMoveBlocked = blocked;
            }
            else if (grabbedBend >= 0)
            {
                Selected = grabbedBend;
                Draw();
            }
        }

        public void RemoveSelectedPoint()
        {
            if (Step != 3 || Selected < 0 || Selected >= _bends.Count)
            {
                return;
            }

            Push();
            _bends.RemoveAt(Selected);
            Selected = -1;
            Replan();
        }

        public void Undo()
        {
            if (_undo.Count == 0)
            {
                return;
            }

            var m = _undo.Pop();
            MergeConfirmOpen = false;
            Step = m.Step;
            ZoneDiameter = m.ZoneDiameter;
            StartZone = m.StartZone;
            EndZone = m.EndZone;
            _bends.Clear();
            _bends.AddRange(m.Bends);
            Width = m.Width;
            Selected = m.Selected;
            SelectedZone = m.SelectedZone;
            ZoneMoveBlocked = false;
            _dragPlan = null;
            if (Step == 3)
            {
                Replan();
            }
            else
            {
                Estimate = null;
                ClearHighlight();
                View?.HideSlope();
                if (Step == 1)
                {
                    View?.HideZone(false);
                }

                UpdatePreview(Preview.Centre);
                Draw();
            }
        }

        public bool Confirm()
        {
            if (Step != 3)
            {
                return false;
            }

            if (Estimate == null || _dragPlan != null)
            {
                Replan();
            }

            if (!CanConfirm)
            {
                return false;
            }

            var session = Session;
            LastResult = session.BuildSlope(Request(), Estimate.Quote);
            if (!LastResult.Built)
            {
                Estimate = LastResult.Estimate;
                Draw();
                return false;
            }

            var profile = LastResult.Slope.Profile;
            var middle = SlopeMeshes.OnGround(session.Field, session.Profile, profile.PointAt(profile.Length * 0.5f), 4f);
            var layer = _layer?.Invoke();
            if (layer != null)
            {
                _floating.Add(FloatingSpentAmount.Show(layer, LastResult.Estimate.Quote.TotalTaler, middle));
            }

            var at = EndZone.Centre;
            ClearHighlight();
            Reset();
            View?.HideAll(); // the steepness overlay follows the edit itself (GameSession.TerrainEdited)
            UpdatePreview(at);
            Draw();
            return true;
        }

        public void Tick(float deltaSeconds, float handleRadius)
        {
            var camera = _camera?.Invoke();
            for (var i = _floating.Count - 1; i >= 0; i--)
            {
                if (!_floating[i].Tick(deltaSeconds, camera))
                {
                    _floating.RemoveAt(i);
                }
            }

            if (handleRadius > 0f && math.abs(handleRadius - _handleRadius) > _handleRadius * 0.15f)
            {
                _handleRadius = handleRadius;
                if (Step == 3)
                {
                    Draw();
                }
            }
        }

        /// <summary>The request for the slope as it stands.</summary>
        public SlopeRequest Request() =>
            new SlopeRequest(StartZone.Centre, StartZone.Diameter, EndZone.Centre, EndZone.Diameter, _bends.ToArray(), Width, StartZone.ZoneId, EndZone.ZoneId,
                EndZone.ZoneId > 0 ? 0 : EndZone.HostSlopeId, EndZone.ZoneId > 0 ? 0f : EndZone.HostDistance);

        /// <summary>The step-bar action ids of merging (slope-creator "Merge button", "Confirm a raised colour").</summary>
        public const string MergeActionId = "slope-merge";

        public const string MergeConfirmActionId = "slope-merge-confirm";
        public const string MergeCancelActionId = "slope-merge-cancel";

        /// <summary>Whether the confirmation of a merge that raises the colour is open (Merge / Cancel in the step bar).</summary>
        public bool MergeConfirmOpen { get; private set; }

        /// <summary>The colour the open confirmation names.</summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour MergeConfirmColour { get; private set; }

        /// <summary>The question the open confirmation asks, or null.</summary>
        public string MergeQuestion => MergeConfirmOpen ? SlopeEditText.MergeQuestion(MergeConfirmColour) : null;

        /// <summary>
        /// The colour of the slope on show (slope-network): its steepness colour, raised to the way-on colour when it
        /// ends on a host.
        /// </summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour Colour =>
            Plan == null ? default : Session != null ? SlopeMerging.ColourOf(Session.SlopeNetwork, Plan) : Plan.Profile.Colour;

        /// <summary>The step bar's difficulty: "■ Blue", or "◆ Red (joins Slope 3)" when the colour is raised by the way on.</summary>
        public string DifficultyText
        {
            get
            {
                var colour = Colour;
                return JoinsSlopeId > 0 && Plan != null && colour > Plan.Profile.Colour
                    ? SlopeEditText.RaisedDifficultyText(colour, JoinsSlopeId)
                    : SlopeEditText.DifficultyText(colour);
            }
        }

        /// <summary>
        /// The step bar's Merge into Slope N: merges at once, or first opens the confirmation when the merged slope's own
        /// steepness colour is easier than the way-on colour (slope-creator "Confirm a raised colour").
        /// </summary>
        public void RequestMerge()
        {
            var candidate = MergeCandidate;
            var session = Session;
            if (candidate == null || Estimate == null || session?.Field == null || MergeConfirmOpen)
            {
                return;
            }

            var cut = session.PlanSlope(SlopeMerging.Cut(Request(), Estimate.Plan, candidate));
            if (candidate.WayOnColour > cut.Profile.Colour)
            {
                MergeConfirmOpen = true;
                MergeConfirmColour = candidate.WayOnColour;
                Draw();
                return;
            }

            Merge();
        }

        /// <summary>Merge in the confirmation: applies the merge.</summary>
        public void ConfirmMerge()
        {
            if (!MergeConfirmOpen)
            {
                return;
            }

            MergeConfirmOpen = false;
            Merge();
        }

        /// <summary>Cancel in the confirmation: the slope stays as it was, unmerged.</summary>
        public void CancelMerge()
        {
            MergeConfirmOpen = false;
            Draw();
        }

        /// <summary>
        /// Merge into Slope N (slope-creator "Merge button", design D2): cuts the line at the merge point, drops the bend
        /// points below it and ends the slope in the junction zone (new, or the existing one it falls in). An undoable
        /// edit; false without a candidate.
        /// </summary>
        public bool Merge()
        {
            var candidate = MergeCandidate;
            if (candidate == null || Estimate == null)
            {
                return false;
            }

            var cut = SlopeMerging.Cut(Request(), Estimate.Plan, candidate);
            Push();
            _bends.Clear();
            _bends.AddRange(cut.BendPoints);
            EndZone = new ZoneChoice(candidate.JunctionCentre, candidate.JunctionDiameter, candidate.JunctionZoneId, candidate.Host.Id, candidate.HostDistance);
            Selected = -1;
            SelectedZone = 0;
            ZoneMoveBlocked = false;
            Replan();
            return true;
        }

        private void Replan()
        {
            _dragPlan = null;
            var session = Session;
            if (session?.Field == null)
            {
                return;
            }

            Estimate = session.EstimateSlope(Request());
            if (Selected >= _bends.Count)
            {
                Selected = -1;
            }

            Draw();
        }

        private int NearestBend(float2 map, float radius)
        {
            var best = -1;
            var bestDistance = radius;
            for (var i = 0; i < _bends.Count; i++)
            {
                var d = math.distance(map, _bends[i]);
                if (d <= bestDistance)
                {
                    best = i;
                    bestDistance = d;
                }
            }

            return best;
        }

        private void Push()
        {
            MergeConfirmOpen = false;
            _undo.Push(new Memento(this));
        }

        // --- drawing ---------------------------------------------------------------------------------------------

        private void Draw()
        {
            var session = Session;
            var field = session?.Field;
            if (View == null || field == null)
            {
                return;
            }

            if (Step == 1)
            {
                View.ShowZone(true, Preview.Centre, Preview.Diameter, PreviewConnections.Count > 0, true, field, session.Profile);
                View.HideZone(false);
            }
            else
            {
                View.ShowZone(true, StartZone.Centre, StartZone.Diameter, HasLift(session, StartZone, true), true, field, session.Profile);
                var end = Step == 2 ? Preview : EndZone;
                View.ShowZone(false, end.Centre, end.Diameter, Step == 2 ? PreviewConnections.Count > 0 : HasLift(session, EndZone, false),
                    Step != 2 || PreviewValid, field, session.Profile);
            }

            if (Step == 3 && Plan != null)
            {
                View.ShowSlope(Plan, _bends, Selected, _handleRadius, field, session.Profile);
                var zone = SelectedZoneChoice;
                View.ShowSelectedZone(SelectedZone != 0 ? zone.Centre : (float2?)null, zone.Diameter, SelectedZoneEditable, _handleRadius, field, session.Profile);
                var merge = MergeCandidate;
                View.ShowMergePoint(merge?.MergePoint, math.max(_handleRadius * 1.5f, Width * 0.25f), field, session.Profile);
                Highlight();
            }
            else
            {
                View.ShowMergePoint(null, 0f, field, session.Profile);
            }
        }

        private static bool HasLift(GameSession session, ZoneChoice zone, bool exit)
        {
            var r = zone.Diameter * 0.5f;
            foreach (var ends in session.LiftEnds())
            {
                if (math.distancesq(exit ? ends.Exit : ends.Entrance, zone.Centre) <= r * r)
                {
                    return true;
                }
            }

            return false;
        }

        private void Highlight()
        {
            var loader = _loader?.Invoke();
            if (loader != null && loader.IsLoaded)
            {
                if (Estimate != null && Estimate.Plan.IsValid)
                {
                    loader.HighlightCover(Estimate.Trees, Estimate.Rocks);
                }
                else
                {
                    loader.HighlightCover(null, null);
                }
            }
        }

        private void ClearHighlight()
        {
            var loader = _loader?.Invoke();
            if (loader != null && loader.IsLoaded)
            {
                loader.HighlightCover(null, null);
            }
        }
    }
}
