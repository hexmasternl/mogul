using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Build;
using Mogul.UI.Build.Chair;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tools.Lifts
{
    public enum ChairToolState
    {
        Idle,
        PlaceBase,
        PlaceTowers,
        PlaceEnd,
    }

    /// <summary>What a chairlift preview shows: the stations, towers and the line so far, and which parts are invalid.</summary>
    public interface IChairLiftPreview : IDisposable
    {
        void Show(ChairLiftBuildTool tool);
    }

    /// <summary>
    /// The chairlift build tool for fixed-grip and detachable chairlifts (chair-lift-build-tool, following the
    /// gondola tool without the mid-station): step 1 the base station with a rotate control, step 2 the towers one by
    /// one on a straight line (the first fixes the heading) with Confirm tower, Undo tower and Next: end station, step 3
    /// the end station with the whole line checked live, Fill in towers and Confirm. Back and Cancel in every step.
    /// Previews never touch the session; Confirm builds through <see cref="BuildChairLiftCommandBase"/>. Pointer and
    /// keyboard input end in the public methods, which the tests drive directly; <see cref="TowLiftBuildTool"/> owns
    /// this tool and forwards input to it.
    /// </summary>
    public sealed class ChairLiftBuildTool
    {
        public const string StepBaseTitle = "Place the base station";
        public const string StepTowersTitle = "Place the towers";
        public const string StepEndTitle = "Place the end station";
        public const string BaseValidText = "Good spot for the base station.";
        public const string TowerValidText = "Good spot for a tower.";
        public const string EndValidText = "Ready to build.";

        /// <summary>How far the rotate control turns the base station (degrees).</summary>
        public const float RotateStep = 15f;

        /// <summary>The next tower preview stands this far up the line from the last confirmed tower (m).</summary>
        public const float NextTowerDistance = 150f;

        /// <summary>The end station preview first stands this far beyond the last tower (m).</summary>
        public const float EndDistance = 150f;

        private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-GB");

        private readonly GameSession _session;
        private readonly List<float> _towers = new List<float>();

        public ChairLiftBuildTool(GameSession session, VisualElement layer, VisualTreeAsset stepBarAsset, IChairLineSpec spec, float2 start,
            Func<ChairLiftBuildTool, IChairLiftPreview> preview = null)
        {
            _session = session;
            Spec = spec;
            StepBar = new BuildStepBar(stepBarAsset);
            StepBar.Confirmed += Confirm;
            StepBar.Back += Back;
            StepBar.Cancelled += End;
            AddButtons();
            layer?.Add(StepBar.Root);
            Preview = preview?.Invoke(this);
            State = ChairToolState.PlaceBase;
            FacingDegrees = UphillYaw(start);
            PlaceBase(start);
        }

        public IChairLineSpec Spec { get; }

        public ChairToolState State { get; private set; }

        public bool IsActive => State != ChairToolState.Idle;

        public event Action Ended;

        public BuildStepBar StepBar { get; }

        public Button RotateButton { get; private set; }

        public Button ConfirmTowerButton { get; private set; }

        public Button UndoTowerButton { get; private set; }

        public Button NextButton { get; private set; }

        public Button FillInButton { get; private set; }

        public IChairLiftPreview Preview { get; }

        /// <summary>The base station's planned levelling in step 1 (lift-station-levelling); empty when its ground passes.</summary>
        public List<StationLevellingPlan> BaseLevellings { get; } = new List<StationLevellingPlan>();

        /// <summary>The base station's refused levelling in step 1 (its issue says why).</summary>
        public List<StationLevellingPlan> BaseRefusedLevellings { get; } = new List<StationLevellingPlan>();

        public float2 BasePosition { get; private set; }

        /// <summary>The base station's facing (yaw, 0 = north), the suggested line direction until the first tower fixes it.</summary>
        public float FacingDegrees { get; private set; }

        public IReadOnlyList<GondolaLineIssue> BaseIssues { get; private set; } = Array.Empty<GondolaLineIssue>();

        /// <summary>Unit direction of the line on the map; fixed once the first tower is placed.</summary>
        public float2 Direction { get; private set; }

        public bool HeadingFixed => _towers.Count > 0;

        /// <summary>Confirmed towers, distances along the line.</summary>
        public IReadOnlyList<float> Towers => _towers;

        /// <summary>The current tower preview as a distance along the line.</summary>
        public float PreviewAlong { get; private set; }

        public float2 PreviewPosition => BasePosition + Direction * PreviewAlong;

        /// <summary>The partial line with the preview tower (step 2) or the whole line (step 3).</summary>
        public ChairLinePlan Plan { get; private set; }

        /// <summary>Issues of the tower preview in step 2.</summary>
        public IReadOnlyList<GondolaLineIssue> PreviewIssues { get; private set; } = Array.Empty<GondolaLineIssue>();

        public Quote Quote { get; private set; }

        public BuildChairLiftResult? LastResult { get; private set; }

        /// <summary>The id of the chairlift Confirm built (0 while none).</summary>
        public int BuiltLiftId { get; private set; }

        public float LastTowerAlong => _towers.Count == 0 ? 0f : _towers[_towers.Count - 1];

        public float EndAlong { get; private set; }

        public float2 EndPosition => BasePosition + Direction * EndAlong;

        /// <summary>The active preview's map position (base, tower or end station).</summary>
        public float2 ActivePosition => State == ChairToolState.PlaceBase ? BasePosition : State == ChairToolState.PlaceEnd ? EndPosition : PreviewPosition;

        /// <summary>The towers of the line with their chosen heights and heads, for previews.</summary>
        public IReadOnlyList<ChairTower> PlannedTowers => Plan != null ? (IReadOnlyList<ChairTower>)Plan.Towers : Array.Empty<ChairTower>();

        /// <summary>The reason text of an issue for this type.</summary>
        public string Reason(in GondolaLineIssue issue) => ChairLineIssueText.Format(issue, Spec);

        private void AddButtons()
        {
            var row = StepBar.Root.Q("step-bar-buttons");
            RotateButton = MakeButton("chair-rotate", "Rotate", () => Rotate(RotateStep));
            RotateButton.AddToClassList("step-bar__button--rotate");
            ConfirmTowerButton = MakeButton("chair-confirm-tower", "Confirm tower", ConfirmTower);
            UndoTowerButton = MakeButton("chair-undo-tower", "Undo tower", UndoTower);
            NextButton = MakeButton("chair-next", "Next: end station", NextToEnd);
            FillInButton = MakeButton("chair-fill-in", "Fill in towers", FillInTowers);
            var at = 0;
            foreach (var b in new[] { RotateButton, UndoTowerButton, FillInButton, NextButton, ConfirmTowerButton })
            {
                row?.Insert(at++, b);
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
            Show(RotateButton, State == ChairToolState.PlaceBase);
            Show(ConfirmTowerButton, State == ChairToolState.PlaceTowers);
            Show(UndoTowerButton, State == ChairToolState.PlaceTowers);
            Show(NextButton, State == ChairToolState.PlaceTowers);
            Show(FillInButton, State == ChairToolState.PlaceEnd);
            Show(StepBar.ConfirmButton, State != ChairToolState.PlaceTowers);
            UndoTowerButton.SetEnabled(_towers.Count > 0);
        }

        // --- step 1 ---------------------------------------------------------------------------------------------

        /// <summary>Step 1: moves the base station preview and checks the spot facing the current direction.</summary>
        public void PlaceBase(float2 position)
        {
            if (State != ChairToolState.PlaceBase)
            {
                return;
            }

            BasePosition = position;
            math.sincos(math.radians(FacingDegrees), out var s, out var c);
            Direction = new float2(s, c);
            BaseLevellings.Clear();
            BaseRefusedLevellings.Clear();
            BaseIssues = ChairLineChecker.CheckBase(Spec, position, FacingDegrees, _session.TowTerrain, _session.GondolaSite(), BaseLevellings, BaseRefusedLevellings);
            var valid = BaseIssues.Count == 0;
            StepBar.SetStep(StepBaseTitle, false);
            StepBar.SetFigures(null);
            Quote = null;
            StepBar.SetPrice(null, default);
            StepBar.SetState(valid, valid ? BaseValidText : Reason(BaseIssues[0]));
            LayoutButtons();
            Preview?.Show(this);
        }

        /// <summary>The rotate control: turns the base station by <paramref name="degrees"/>.</summary>
        public void Rotate(float degrees)
        {
            if (State != ChairToolState.PlaceBase)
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
            if (State != ChairToolState.PlaceTowers)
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

            CheckTowerPreview();
        }

        private void CheckTowerPreview()
        {
            var issues = new List<GondolaLineIssue>();
            var along = PreviewAlong;
            if (along <= LastTowerAlong + 1f)
            {
                issues.Add(new GondolaLineIssue(GondolaIssueKind.NotAlongLine, PreviewPosition, along));
            }

            var towers = new List<float>(_towers);
            if (issues.Count == 0)
            {
                towers.Add(along);
            }

            Plan = ChairLineChecker.CheckPartial(Spec, BasePosition, Direction, towers, _session.TowTerrain, _session.GondolaSite());
            issues.AddRange(Plan.Issues);
            issues.Sort(GondolaLineChecker.Compare);
            PreviewIssues = issues;
            var valid = issues.Count == 0;
            StepBar.SetStep(StepTowersTitle, true);
            ShowFiguresAndPrice();
            StepBar.SetState(valid, valid ? TowerValidText + " " + TowerText(along) : Reason(issues[0]));
            ConfirmTowerButton.SetEnabled(valid);
            LayoutButtons();
            Preview?.Show(this);
        }

        /// <summary>The preview tower's chosen height and head, and the span and gradient from the previous support.</summary>
        private string TowerText(float along)
        {
            foreach (var t in Plan.Towers)
            {
                if (math.abs(t.DistanceAlong - along) < 0.01f)
                {
                    var span = along - LastTowerAlong;
                    var head = t.Head == ChairTowerHead.Compression ? "compression head" : "support head";
                    return $"{t.Height} m tall, {head}, span {span.ToString("N0", Numbers)} m, steepest {Plan.SteepestGradientDeg:0}°.";
                }
            }

            return string.Empty;
        }

        /// <summary>The height the game chose for the preview tower (0 when there is none).</summary>
        public int PreviewTowerHeight
        {
            get
            {
                foreach (var t in PlannedTowers)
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
            if (State != ChairToolState.PlaceTowers || PreviewIssues.Count > 0)
            {
                return;
            }

            _towers.Add(PreviewAlong);
            PlaceTowerPreview(BasePosition + Direction * (PreviewAlong + NextTowerDistance));
        }

        /// <summary>Undo tower: removes the last tower; the preview continues from the one before.</summary>
        public void UndoTower()
        {
            if (State != ChairToolState.PlaceTowers || _towers.Count == 0)
            {
                return;
            }

            _towers.RemoveAt(_towers.Count - 1);
            PlaceTowerPreview(BasePosition + Direction * (LastTowerAlong + (_towers.Count == 0 ? Spec.EndTowerDistance : NextTowerDistance)));
        }

        /// <summary>Next: end station (step 3), the end station preview beyond the last tower.</summary>
        public void NextToEnd()
        {
            if (State != ChairToolState.PlaceTowers)
            {
                return;
            }

            State = ChairToolState.PlaceEnd;
            PlaceEnd(BasePosition + Direction * math.max(LastTowerAlong + EndDistance, Spec.MinLength));
        }

        // --- step 3 ---------------------------------------------------------------------------------------------

        /// <summary>Step 3: moves the end station preview, projected onto the line beyond the last tower, and checks the whole line.</summary>
        public void PlaceEnd(float2 position)
        {
            if (State != ChairToolState.PlaceEnd)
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

            EndAlong = math.max(math.dot(position - BasePosition, Direction), LastTowerAlong + Spec.HallBeyond + 2f);
            CheckLine();
        }

        private void CheckLine()
        {
            Plan = _session.PlanChairLine(Spec, BasePosition, EndPosition, _towers);
            StepBar.SetStep(StepEndTitle, true);
            ShowFiguresAndPrice();
            StepBar.SetState(Plan.IsValid, Plan.IsValid ? EndValidText : Reason(Plan.Issues[0]));
            FillInButton.SetEnabled(Plan.Issues.Exists(i => i.Kind == GondolaIssueKind.SpanTooLong || i.Kind == GondolaIssueKind.Clearance));
            LayoutButtons();
            Preview?.Show(this);
        }

        /// <summary>Fill in towers: adds the fewest towers that fix the spans that are too long or too low.</summary>
        public void FillInTowers()
        {
            if (State != ChairToolState.PlaceEnd)
            {
                return;
            }

            var filled = ChairLineChecker.FillInTowers(Spec, BasePosition, EndPosition, _towers, _session.TowTerrain, _session.GondolaSite());
            if (filled == null)
            {
                return;
            }

            foreach (var t in filled)
            {
                if (!_towers.Contains(t))
                {
                    _towers.Add(t);
                }
            }

            _towers.Sort();
            CheckLine();
        }

        // --- figures and price ------------------------------------------------------------------------------------

        private void ShowFiguresAndPrice()
        {
            var length = State == ChairToolState.PlaceEnd ? Plan.Length : PartialLength();
            StepBar.SetFigures(FiguresText(Plan, length));
            Quote = _session.Costs.QuoteLine(Spec.TypeId, length, Plan.ClearedTrees.Length, 2, Plan.Levellings);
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

        /// <summary>Length, rise, steepest gradient, towers, chairs, capacity at full speed and ride time.</summary>
        public string FiguresText(ChairLinePlan plan, float length)
        {
            var towers = _towers.Count + (State == ChairToolState.PlaceTowers && PreviewIssues.Count == 0 ? 1 : 0);
            var chairs = new Mogul.Simulation.Lifts.Cable.CarrierRing(2.0 * math.max(length, 1f) + math.PI * Spec.Gauge, Spec.Spacing).Count;
            var ride = length / Spec.MaxSpeed;
            return $"{length.ToString("N0", Numbers)} m long · rises {plan.Rise.ToString("N0", Numbers)} m · steepest {plan.SteepestGradientDeg:0}° · "
                   + $"{towers} towers · {chairs} chairs · {plan.Capacity.ToString("N0", Numbers)} skiers per hour · "
                   + $"ride {(int)(ride / 60f)}:{(int)(ride % 60f):00}";
        }

        // --- Confirm, Back, Cancel, keyboard ------------------------------------------------------------------------

        /// <summary>The step's Confirm: step 1 to step 2, step 3 builds the chairlift.</summary>
        public void Confirm()
        {
            if (State == ChairToolState.PlaceBase && BaseIssues.Count == 0)
            {
                State = ChairToolState.PlaceTowers;
                PlaceTowerPreview(BasePosition + Direction * Spec.EndTowerDistance);
            }
            else if (State == ChairToolState.PlaceEnd)
            {
                CheckLine(); // build exactly what is shown
                if (!Plan.IsValid || !StepBar.IsValid)
                {
                    return;
                }

                var command = Spec.IsDetachable
                    ? (BuildChairLiftCommandBase)new Mogul.Simulation.Lifts.Detachable.BuildDetachableLiftCommand(Spec.TypeId, BasePosition, EndPosition, _towers.ToArray(), Quote)
                    : new BuildChairLiftCommand(Spec.TypeId, BasePosition, EndPosition, _towers.ToArray(), Quote);
                var result = command.Execute(_session);
                LastResult = result;
                BuiltLiftId = result.LiftId;
                if (result.Built)
                {
                    End();
                }
            }
        }

        /// <summary>Back: step 2 to step 1 with every tower removed; step 3 to step 2 keeping the towers.</summary>
        public void Back()
        {
            if (State == ChairToolState.PlaceTowers)
            {
                _towers.Clear();
                Plan = null;
                Quote = null;
                State = ChairToolState.PlaceBase;
                PlaceBase(BasePosition);
            }
            else if (State == ChairToolState.PlaceEnd)
            {
                State = ChairToolState.PlaceTowers;
                PlaceTowerPreview(BasePosition + Direction * (LastTowerAlong + NextTowerDistance));
            }
        }

        /// <summary>Keyboard submit: presses the step's Confirm (Confirm tower in step 2) when it is enabled.</summary>
        public void Submit()
        {
            if (State == ChairToolState.PlaceTowers)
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
            if (State == ChairToolState.PlaceBase)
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
                case ChairToolState.PlaceBase:
                    PlaceBase(map);
                    break;
                case ChairToolState.PlaceTowers:
                    PlaceTowerPreview(map);
                    break;
                case ChairToolState.PlaceEnd:
                    PlaceEnd(map);
                    break;
            }
        }

        /// <summary>Cancel: ends the tool with nothing built (unless Confirm built it just before).</summary>
        public void End()
        {
            if (State == ChairToolState.Idle)
            {
                return;
            }

            State = ChairToolState.Idle;
            Preview?.Dispose();
            StepBar.Root.RemoveFromHierarchy();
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
    }
}
