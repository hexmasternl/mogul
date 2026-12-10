using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Build;
using Mogul.UI.Build.Gondola;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tools.Lifts
{
    public enum GondolaToolState
    {
        Idle,
        PlaceBase,
        PlaceTowers,
        PlaceEnd,
    }

    /// <summary>What a gondola preview shows: the stations, towers and the line so far, and which parts are invalid.</summary>
    public interface IGondolaPreview : IDisposable
    {
        void Show(GondolaBuildTool tool);
    }

    /// <summary>
    /// The gondola build tool (gondola design §4, specs/gondola-build-tool): step 1 the base station with a rotate
    /// control, step 2 the towers one by one on a straight line (the first fixes the heading) with Confirm tower, Undo
    /// tower, Mid-station here and Next: end station, step 3 the end station with the whole line checked live, Fill in
    /// towers and Confirm. Back and Cancel in every step. Previews never touch the session; Confirm builds through
    /// <see cref="BuildGondolaLiftCommand"/>. Pointer and keyboard input end in the public methods, which the tests
    /// drive directly; the <see cref="TowLiftBuildTool"/> component owns this tool and forwards input to it.
    /// </summary>
    public sealed class GondolaBuildTool
    {
        public const string StepBaseTitle = "Place the base station";
        public const string StepTowersTitle = "Place the towers";
        public const string StepEndTitle = "Place the end station";
        public const string BaseValidText = "Good spot for the base station.";
        public const string TowerValidText = "Good spot for a tower.";
        public const string EndValidText = "Ready to build.";
        public const string MidValidText = "Mid-station placed.";

        /// <summary>How far the rotate control turns the base station (degrees).</summary>
        public const float RotateStep = 15f;

        /// <summary>The first tower preview stands this far up the line from the base station (m).</summary>
        public const float FirstTowerDistance = 250f;

        /// <summary>The end station preview first stands this far beyond the last support (m).</summary>
        public const float EndDistance = 300f;

        private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-GB");

        private readonly GameSession _session;
        private readonly VisualElement _layer;
        private readonly List<float> _towers = new List<float>();
        private readonly List<bool> _supportIsMid = new List<bool>();

        public GondolaBuildTool(GameSession session, VisualElement layer, VisualTreeAsset stepBarAsset, GondolaLiftType type, float2 start, Func<GondolaBuildTool, IGondolaPreview> preview = null)
        {
            _session = session;
            _layer = layer;
            Type = type;
            StepBar = new BuildStepBar(stepBarAsset);
            StepBar.Confirmed += Confirm;
            StepBar.Back += Back;
            StepBar.Cancelled += End;
            AddButtons();
            _layer?.Add(StepBar.Root);
            Preview = preview?.Invoke(this);
            State = GondolaToolState.PlaceBase;
            FacingDegrees = UphillYaw(start);
            PlaceBase(start);
        }

        public GondolaLiftType Type { get; }

        public GondolaToolState State { get; private set; }

        public bool IsActive => State != GondolaToolState.Idle;

        public event Action Ended;

        public BuildStepBar StepBar { get; private set; }

        public Button RotateButton { get; private set; }

        public Button ConfirmTowerButton { get; private set; }

        public Button UndoTowerButton { get; private set; }

        public Button MidStationButton { get; private set; }

        public Button NextButton { get; private set; }

        public Button FillInButton { get; private set; }

        public IGondolaPreview Preview { get; }

        /// <summary>The base station's planned levelling in step 1 (lift-station-levelling); empty when its ground passes.</summary>
        public List<StationLevellingPlan> BaseLevellings { get; } = new List<StationLevellingPlan>();

        /// <summary>The base station's refused levelling in step 1 (its issue says why).</summary>
        public List<StationLevellingPlan> BaseRefusedLevellings { get; } = new List<StationLevellingPlan>();

        public float2 BasePosition { get; private set; }

        /// <summary>The base station's facing (yaw, 0 = north), the suggested line direction until the first support fixes it.</summary>
        public float FacingDegrees { get; private set; }

        public IReadOnlyList<GondolaLineIssue> BaseIssues { get; private set; } = Array.Empty<GondolaLineIssue>();

        /// <summary>Unit direction of the line on the map; fixed once the first tower or the mid-station is placed.</summary>
        public float2 Direction { get; private set; }

        public bool HeadingFixed => _towers.Count > 0 || HasMidStation;

        /// <summary>Confirmed towers, distances along the line.</summary>
        public IReadOnlyList<float> Towers => _towers;

        public float MidAlong { get; private set; } = float.NaN;

        public bool HasMidStation => !float.IsNaN(MidAlong);

        /// <summary>The current preview point (tower, mid-station or end station) as a distance along the line.</summary>
        public float PreviewAlong { get; private set; }

        public float2 PreviewPosition => BasePosition + Direction * PreviewAlong;

        /// <summary>Whether the preview is a mid-station that could not be placed (shown invalid with its reason).</summary>
        public bool PreviewIsMidStation { get; private set; }

        /// <summary>The partial line with the preview tower (step 2) or the whole line (step 3).</summary>
        public GondolaLinePlan Plan { get; private set; }

        /// <summary>Issues of the current preview (tower or mid-station) in step 2.</summary>
        public IReadOnlyList<GondolaLineIssue> PreviewIssues { get; private set; } = Array.Empty<GondolaLineIssue>();

        public Quote Quote { get; private set; }

        public BuildGondolaLiftResult? LastResult { get; private set; }

        public GondolaLift Built { get; private set; }

        /// <summary>The distance along the line of the last confirmed support (tower or mid-station hall end; 0 = the base).</summary>
        public float LastSupportAlong
        {
            get
            {
                var last = 0f;
                foreach (var t in _towers)
                {
                    last = math.max(last, t);
                }

                return HasMidStation ? math.max(last, MidAlong) : last;
            }
        }

        public float2 EndPosition => BasePosition + Direction * EndAlong;

        public float EndAlong { get; private set; }

        private void AddButtons()
        {
            var row = StepBar.Root.Q("step-bar-buttons");
            RotateButton = MakeButton("gondola-rotate", "Rotate", () => Rotate(RotateStep));
            RotateButton.AddToClassList("step-bar__button--rotate");
            ConfirmTowerButton = MakeButton("gondola-confirm-tower", "Confirm tower", ConfirmTower);
            UndoTowerButton = MakeButton("gondola-undo-tower", "Undo tower", UndoTower);
            MidStationButton = MakeButton("gondola-mid-station", "Mid-station here", MidStationHere);
            NextButton = MakeButton("gondola-next", "Next: end station", NextToEnd);
            FillInButton = MakeButton("gondola-fill-in", "Fill in towers", FillInTowers);
            var at = 0;
            foreach (var b in new[] { RotateButton, UndoTowerButton, MidStationButton, FillInButton, NextButton, ConfirmTowerButton })
            {
                row.Insert(at++, b);
            }
        }

        private static Button MakeButton(string name, string text, Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("step-bar__button");
            return button;
        }

        private static void Show(VisualElement e, bool shown) => e.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        private void LayoutButtons()
        {
            Show(RotateButton, State == GondolaToolState.PlaceBase);
            Show(ConfirmTowerButton, State == GondolaToolState.PlaceTowers);
            Show(UndoTowerButton, State == GondolaToolState.PlaceTowers);
            Show(MidStationButton, State == GondolaToolState.PlaceTowers);
            Show(NextButton, State == GondolaToolState.PlaceTowers);
            Show(FillInButton, State == GondolaToolState.PlaceEnd);
            Show(StepBar.ConfirmButton, State != GondolaToolState.PlaceTowers);
            UndoTowerButton.SetEnabled(_supportIsMid.Count > 0);
            MidStationButton.SetEnabled(!HasMidStation);
            NextButton.SetEnabled(HeadingFixed || State == GondolaToolState.PlaceTowers);
        }

        // --- step 1 ---------------------------------------------------------------------------------------------

        /// <summary>Step 1: moves the base station preview and checks the spot facing the current direction.</summary>
        public void PlaceBase(float2 position)
        {
            if (State != GondolaToolState.PlaceBase)
            {
                return;
            }

            BasePosition = position;
            math.sincos(math.radians(FacingDegrees), out var s, out var c);
            Direction = new float2(s, c);
            BaseLevellings.Clear();
            BaseRefusedLevellings.Clear();
            BaseIssues = GondolaLineChecker.CheckBase(Type, position, FacingDegrees, _session.TowTerrain, _session.GondolaSite(), BaseLevellings, BaseRefusedLevellings);
            var valid = BaseIssues.Count == 0;
            StepBar.SetStep(StepBaseTitle, false);
            StepBar.SetFigures(null);
            Quote = null;
            StepBar.SetPrice(null, default);
            StepBar.SetState(valid, valid ? BaseValidText : GondolaLineIssueText.Format(BaseIssues[0], Type));
            LayoutButtons();
            Preview?.Show(this);
        }

        /// <summary>The rotate control: turns the base station by <paramref name="degrees"/>.</summary>
        public void Rotate(float degrees)
        {
            if (State != GondolaToolState.PlaceBase)
            {
                return;
            }

            FacingDegrees = (FacingDegrees + degrees) % 360f;
            PlaceBase(BasePosition);
        }

        // --- step 2 ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Step 2: moves the tower preview. Before the heading is fixed the line turns towards the point; after, the
        /// point is projected onto the line.
        /// </summary>
        public void PlaceTowerPreview(float2 position)
        {
            if (State != GondolaToolState.PlaceTowers)
            {
                return;
            }

            if (!HeadingFixed)
            {
                var d = position - BasePosition;
                if (math.lengthsq(d) > 1f)
                {
                    Direction = math.normalize(d);
                }

                PreviewAlong = math.length(d);
            }
            else
            {
                PreviewAlong = math.dot(position - BasePosition, Direction);
            }

            PreviewIsMidStation = false;
            CheckTowerPreview();
        }

        /// <summary>Checks the line with the preview tower added and shows its reason, figures and price.</summary>
        private void CheckTowerPreview()
        {
            var issues = new List<GondolaLineIssue>();
            var along = PreviewAlong;
            if (along <= LastSupportAlong + 1f)
            {
                issues.Add(new GondolaLineIssue(GondolaIssueKind.NotAlongLine, PreviewPosition, along));
            }

            var towers = new List<float>(_towers);
            if (issues.Count == 0)
            {
                towers.Add(along);
            }

            Plan = GondolaLineChecker.CheckPartial(Type, BasePosition, Direction, MidAlong, towers, _session.TowTerrain, _session.GondolaSite());
            issues.AddRange(Plan.Issues);
            issues.Sort(GondolaLineChecker.Compare);
            PreviewIssues = issues;
            var valid = issues.Count == 0;
            StepBar.SetStep(StepTowersTitle, true);
            ShowFiguresAndPrice();
            StepBar.SetState(valid, valid ? TowerValidText + " " + TowerText(along) : GondolaLineIssueText.Format(issues[0], Type));
            ConfirmTowerButton.SetEnabled(valid);
            LayoutButtons();
            Preview?.Show(this);
        }

        /// <summary>The preview tower's chosen height and the span and gradient from the previous support.</summary>
        private string TowerText(float along)
        {
            foreach (var t in Plan.Towers)
            {
                if (math.abs(t.DistanceAlong - along) < 0.01f)
                {
                    var span = along - (HasMidStation && MidAlong < along ? MidAlong : 0f);
                    foreach (var other in _towers)
                    {
                        if (other < along)
                        {
                            span = math.min(span, along - other);
                        }
                    }

                    return $"{t.Height} m tall, span {span.ToString("N0", Numbers)} m, steepest {Plan.SteepestGradientDeg:0}°.";
                }
            }

            return string.Empty;
        }

        /// <summary>The height the game chose for the preview tower (0 when there is none).</summary>
        public int PreviewTowerHeight
        {
            get
            {
                if (Plan == null)
                {
                    return 0;
                }

                foreach (var t in Plan.Towers)
                {
                    if (math.abs(t.DistanceAlong - PreviewAlong) < 0.01f)
                    {
                        return t.Height;
                    }
                }

                return 0;
            }
        }

        /// <summary>Confirm tower: keeps the preview tower on the line; the next preview continues further along it.</summary>
        public void ConfirmTower()
        {
            if (State != GondolaToolState.PlaceTowers || PreviewIsMidStation || PreviewIssues.Count > 0)
            {
                return;
            }

            _towers.Add(PreviewAlong);
            _supportIsMid.Add(false);
            var next = PreviewAlong + FirstTowerDistance;
            PlaceTowerPreview(BasePosition + Direction * next);
        }

        /// <summary>Undo tower: removes the last support (tower or mid-station); the preview continues from the one before.</summary>
        public void UndoTower()
        {
            if (State != GondolaToolState.PlaceTowers || _supportIsMid.Count == 0)
            {
                return;
            }

            var mid = _supportIsMid[_supportIsMid.Count - 1];
            _supportIsMid.RemoveAt(_supportIsMid.Count - 1);
            if (mid)
            {
                MidAlong = float.NaN;
            }
            else
            {
                _towers.RemoveAt(_towers.Count - 1);
            }

            PlaceTowerPreview(BasePosition + Direction * (LastSupportAlong + FirstTowerDistance));
        }

        /// <summary>
        /// Mid-station here: puts the mid-station at the preview point instead of a tower when the spot and the section
        /// from the base are valid; otherwise the preview shows as an invalid mid-station with the reason.
        /// </summary>
        public void MidStationHere()
        {
            if (State != GondolaToolState.PlaceTowers || HasMidStation)
            {
                return;
            }

            var along = PreviewAlong;
            var frame = new LineFrame(BasePosition, BasePosition + Direction);
            var issues = GondolaLineChecker.CheckMidStation(Type, BasePosition, frame, along, _session.TowTerrain, _session.GondolaSite());
            if (along < LastSupportAlong + GondolaTrackLayout.MidHalfLength + 1f)
            {
                issues.Add(new GondolaLineIssue(GondolaIssueKind.NotAlongLine, PreviewPosition, along));
            }

            if (issues.Count > 0)
            {
                PreviewIsMidStation = true;
                PreviewIssues = issues;
                StepBar.SetState(false, GondolaLineIssueText.Format(issues[0], Type));
                ConfirmTowerButton.SetEnabled(false);
                Preview?.Show(this);
                return;
            }

            MidAlong = along;
            _supportIsMid.Add(true);
            PreviewIsMidStation = false;
            PlaceTowerPreview(BasePosition + Direction * (along + FirstTowerDistance));
            StepBar.SetState(PreviewIssues.Count == 0, PreviewIssues.Count == 0 ? MidValidText : GondolaLineIssueText.Format(PreviewIssues[0], Type));
        }

        /// <summary>Next: end station (step 3), the end station preview beyond the last support.</summary>
        public void NextToEnd()
        {
            if (State != GondolaToolState.PlaceTowers)
            {
                return;
            }

            State = GondolaToolState.PlaceEnd;
            PreviewIsMidStation = false;
            PlaceEnd(BasePosition + Direction * (LastSupportAlong + EndDistance));
        }

        // --- step 3 ---------------------------------------------------------------------------------------------

        /// <summary>Step 3: moves the end station preview, projected onto the line beyond the last support, and checks the whole line.</summary>
        public void PlaceEnd(float2 position)
        {
            if (State != GondolaToolState.PlaceEnd)
            {
                return;
            }

            if (!HeadingFixed)
            {
                var d = position - BasePosition;
                if (math.lengthsq(d) > 1f)
                {
                    Direction = math.normalize(d);
                }
            }

            var minimum = LastSupportAlong + (HasMidStation && LastSupportAlong == MidAlong ? GondolaTrackLayout.MidHalfLength : 0f) + GondolaTrackLayout.TerminalLength + 2f;
            EndAlong = math.max(math.dot(position - BasePosition, Direction), minimum);
            CheckLine();
        }

        private void CheckLine()
        {
            Plan = _session.PlanGondolaLine(Type, BasePosition, EndPosition, MidAlong, _towers);
            StepBar.SetStep(StepEndTitle, true);
            ShowFiguresAndPrice();
            StepBar.SetState(Plan.IsValid, Plan.IsValid ? EndValidText : GondolaLineIssueText.Format(Plan.Issues[0], Type));
            FillInButton.SetEnabled(Plan.Issues.Exists(i => i.Kind == GondolaIssueKind.SpanTooLong || i.Kind == GondolaIssueKind.Clearance));
            LayoutButtons();
            Preview?.Show(this);
        }

        /// <summary>Fill in towers: adds the fewest towers that fix the spans that are too long or too low.</summary>
        public void FillInTowers()
        {
            if (State != GondolaToolState.PlaceEnd)
            {
                return;
            }

            var filled = GondolaLineChecker.FillInTowers(Type, BasePosition, EndPosition, MidAlong, _towers, _session.TowTerrain, _session.GondolaSite());
            if (filled == null)
            {
                return;
            }

            foreach (var t in filled)
            {
                if (!_towers.Contains(t))
                {
                    _towers.Add(t);
                    _supportIsMid.Add(false);
                }
            }

            _towers.Sort();
            CheckLine();
        }

        // --- figures and price ------------------------------------------------------------------------------------

        private void ShowFiguresAndPrice()
        {
            StepBar.SetFigures(FiguresText(Plan, State == GondolaToolState.PlaceEnd ? Plan.Length : PartialLength()));
            var stations = HasMidStation ? 3 : 2;
            Quote = _session.Costs.QuoteLine(Type.Id, State == GondolaToolState.PlaceEnd ? Plan.Length : PartialLength(), Plan.ClearedTrees.Length, stations, Plan.Levellings);
            StepBar.SetPrice(Quote, _session.CanAfford(Quote));
        }

        /// <summary>The line length so far in step 2: base station to the preview point.</summary>
        private float PartialLength()
        {
            var t = _session.TowTerrain;
            var p = PreviewPosition;
            var rise = t.AltitudeAt(p.x, p.y) - t.AltitudeAt(BasePosition.x, BasePosition.y);
            return math.sqrt(PreviewAlong * PreviewAlong + rise * rise);
        }

        public string FiguresText(GondolaLinePlan plan, float length)
        {
            var sections = plan.HasMidStation && plan.Sections.Length == 2
                ? $"sections {plan.Sections[0].ToString("N0", Numbers)} m + {plan.Sections[1].ToString("N0", Numbers)} m · "
                : string.Empty;
            return $"{length.ToString("N0", Numbers)} m long · {sections}rises {plan.Rise.ToString("N0", Numbers)} m · steepest {plan.SteepestGradientDeg:0}° · "
                   + $"{_towers.Count + (State == GondolaToolState.PlaceTowers && PreviewIssues.Count == 0 && !PreviewIsMidStation ? 1 : 0)} towers · "
                   + (HasMidStation ? "with mid-station · " : "no mid-station · ")
                   + $"{plan.Capacity.ToString("N0", Numbers)} skiers per hour each way";
        }

        // --- Confirm, Back, Cancel, keyboard ------------------------------------------------------------------------

        /// <summary>The step's Confirm: step 1 to step 2, step 3 builds the gondola.</summary>
        public void Confirm()
        {
            if (State == GondolaToolState.PlaceBase && BaseIssues.Count == 0)
            {
                State = GondolaToolState.PlaceTowers;
                PlaceTowerPreview(BasePosition + Direction * FirstTowerDistance);
            }
            else if (State == GondolaToolState.PlaceEnd)
            {
                CheckLine(); // build exactly what is shown
                if (!Plan.IsValid || !StepBar.IsValid)
                {
                    return;
                }

                var result = new BuildGondolaLiftCommand(Type.Id, BasePosition, EndPosition, MidAlong, _towers.ToArray(), Quote).Execute(_session);
                LastResult = result;
                Built = result.Lift;
                if (result.Built)
                {
                    End();
                }
            }
        }

        /// <summary>Back: step 2 to step 1 with every tower removed; step 3 to step 2 keeping towers and the mid-station.</summary>
        public void Back()
        {
            if (State == GondolaToolState.PlaceTowers)
            {
                _towers.Clear();
                _supportIsMid.Clear();
                MidAlong = float.NaN;
                Plan = null;
                Quote = null;
                State = GondolaToolState.PlaceBase;
                PlaceBase(BasePosition);
            }
            else if (State == GondolaToolState.PlaceEnd)
            {
                State = GondolaToolState.PlaceTowers;
                PlaceTowerPreview(BasePosition + Direction * (LastSupportAlong + FirstTowerDistance));
            }
        }

        /// <summary>Keyboard submit: presses the step's Confirm (Confirm tower in step 2) when it is enabled.</summary>
        public void Submit()
        {
            if (State == GondolaToolState.PlaceTowers)
            {
                if (ConfirmTowerButton.enabledSelf)
                {
                    ConfirmTower();
                }
            }
            else
            {
                StepBar.Submit();
            }
        }

        /// <summary>Keyboard cancel: Back in steps 2 and 3, Cancel in step 1.</summary>
        public void CancelAction()
        {
            if (State == GondolaToolState.PlaceBase)
            {
                End();
            }
            else
            {
                Back();
            }
        }

        /// <summary>A tap or drag on the terrain moves the active preview.</summary>
        public void MoveActive(float2 map)
        {
            switch (State)
            {
                case GondolaToolState.PlaceBase:
                    PlaceBase(map);
                    break;
                case GondolaToolState.PlaceTowers:
                    PlaceTowerPreview(map);
                    break;
                case GondolaToolState.PlaceEnd:
                    PlaceEnd(map);
                    break;
            }
        }

        /// <summary>The active preview's map position (base, tower or end station).</summary>
        public float2 ActivePosition => State == GondolaToolState.PlaceBase ? BasePosition : State == GondolaToolState.PlaceEnd ? EndPosition : PreviewPosition;

        /// <summary>Cancel: ends the tool with nothing built (unless Confirm built it just before).</summary>
        public void End()
        {
            if (State == GondolaToolState.Idle)
            {
                return;
            }

            State = GondolaToolState.Idle;
            Preview?.Dispose();
            StepBar?.Root.RemoveFromHierarchy();
            Ended?.Invoke();
        }

        /// <summary>The steepest uphill direction of the ground at a point, as a yaw (degrees, 0 = north).</summary>
        public float UphillYaw(float2 at)
        {
            const float h = 4f;
            var t = _session.TowTerrain;
            var dx = t.AltitudeAt(at.x + h, at.y) - t.AltitudeAt(at.x - h, at.y);
            var dz = t.AltitudeAt(at.x, at.y + h) - t.AltitudeAt(at.x, at.y - h);
            return math.lengthsq(new float2(dx, dz)) < 1e-8f ? 0f : math.degrees(math.atan2(dx, dz));
        }

        /// <summary>The towers of the line as built (with heights), for previews.</summary>
        public IReadOnlyList<ChairTower> PlannedTowers => Plan != null ? (IReadOnlyList<ChairTower>)Plan.Towers : Array.Empty<ChairTower>();
    }
}
