using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Session;
using Mogul.UI.Build;
using Mogul.UI.Build.CableCar;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tools.Lifts
{
    public enum CableCarToolState
    {
        Idle,
        PlaceBase,
        PlaceTop,
        Towers,
    }

    /// <summary>What a cable car preview shows: the stations, the towers, the ropes and cleared trees, and the problems.</summary>
    public interface ICableCarPreview : IDisposable
    {
        void Show(CableCarBuildTool tool);
    }

    /// <summary>
    /// The cable car build tool (cable car design §7, specs/cable-car-build-tool): step 1 the base station, step 2 the
    /// top station with the towers suggested by the game in the background ("Finding towers…") and the whole line
    /// checked and priced live, and the Towers step (Add, Remove, Reset, Done, drag a tower along the line). Back and
    /// Cancel in every step. Previews never touch the session; Confirm builds through <see cref="BuildCableCarCommand"/>.
    /// Pointer and keyboard input end in the public methods, which the tests drive directly; the
    /// <see cref="TowLiftBuildTool"/> component owns this tool and forwards input to it.
    /// </summary>
    public sealed class CableCarBuildTool
    {
        public const string StepBaseTitle = "Place the base station";
        public const string StepTopTitle = "Place the top station";
        public const string StepTowersTitle = "Adjust the towers";
        public const string BaseValidText = "Good spot for the base station.";
        public const string LineValidText = "Ready to build.";
        public const string PlaceTopText = "Tap where the top station goes.";
        public const string FindingTowersText = "Finding towers…";
        public const string SummitText = "Summit station";

        /// <summary>A tower is picked by a tap this close to it (m); the owner sets it from 44 px at the current zoom.</summary>
        public const float DefaultPickRadius = 22f;

        private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-GB");

        private readonly GameSession _session;
        private readonly List<CableCarTower> _towers = new List<CableCarTower>();
        private List<CableCarTower> _suggested = new List<CableCarTower>();
        private bool _reasonsOpen;

        public CableCarBuildTool(GameSession session, VisualElement layer, VisualTreeAsset stepBarAsset, CableCarType type, float2 start,
            Func<CableCarBuildTool, ICableCarPreview> preview = null, CableCarTowerSuggester suggester = null)
        {
            _session = session;
            Type = type;
            Suggester = suggester ?? new CableCarTowerSuggester { Background = false };
            StepBar = new BuildStepBar(stepBarAsset);
            StepBar.Confirmed += Confirm;
            StepBar.Back += Back;
            StepBar.Cancelled += End;
            AddControls();
            layer?.Add(StepBar.Root);
            Preview = preview?.Invoke(this);
            State = CableCarToolState.PlaceBase;
            PlaceBase(start);
        }

        public CableCarType Type { get; }

        public CableCarToolState State { get; private set; }

        public bool IsActive => State != CableCarToolState.Idle;

        public event Action Ended;

        public BuildStepBar StepBar { get; }

        public ICableCarPreview Preview { get; }

        /// <summary>Works out the game's tower suggestion (on a worker thread in the game).</summary>
        public CableCarTowerSuggester Suggester { get; }

        public Button EditTowersButton { get; private set; }

        public Button AddTowerButton { get; private set; }

        public Button RemoveTowerButton { get; private set; }

        public Button ResetButton { get; private set; }

        public Button DoneButton { get; private set; }

        /// <summary>"All reasons (n)": lists every problem with its place on the line.</summary>
        public Button ReasonsButton { get; private set; }

        public Label TowerCountLabel { get; private set; }

        public Label ReasonsLabel { get; private set; }

        public float2 BasePosition { get; private set; }

        public float2 TopPosition { get; private set; }

        /// <summary>Whether a top station preview has been placed in step 2.</summary>
        public bool HasTop { get; private set; }

        public IReadOnlyList<CableCarLineIssue> BaseIssues { get; private set; } = Array.Empty<CableCarLineIssue>();

        /// <summary>The towers of the line as previewed (the suggestion, or the player's own after the Towers step).</summary>
        public IReadOnlyList<CableCarTower> Towers => _towers;

        /// <summary>The game's suggestion for the current stations (what Reset restores).</summary>
        public IReadOnlyList<CableCarTower> SuggestedTowers => _suggested;

        /// <summary>Whether the player has added, removed or moved a tower (the suggestion no longer follows the top station).</summary>
        public bool TowersAdjusted { get; private set; }

        /// <summary>Whether the suggestion is still being worked out for the current stations.</summary>
        public bool FindingTowers { get; private set; }

        /// <summary>The selected tower in the Towers step (-1: none).</summary>
        public int SelectedTower { get; private set; } = -1;

        /// <summary>How close to a tower a tap must be to pick it (m).</summary>
        public float PickRadius { get; set; } = DefaultPickRadius;

        public CableCarLinePlan Plan { get; private set; }

        /// <summary>The line's figures at full speed (null without a line).</summary>
        public CableCarFigures Figures => Plan?.Figures(Type.MaxSpeed);

        public Quote Quote { get; private set; }

        public BuildCableCarResult? LastResult { get; private set; }

        public CableCar Built { get; private set; }

        /// <summary>Every problem's reason and its place, as the reasons list shows them.</summary>
        public IReadOnlyList<string> ReasonTexts
        {
            get
            {
                var texts = new List<string>();
                var issues = State == CableCarToolState.PlaceBase ? BaseIssues : (IReadOnlyList<CableCarLineIssue>)Plan?.Issues ?? Array.Empty<CableCarLineIssue>();
                foreach (var issue in issues)
                {
                    var where = State == CableCarToolState.PlaceBase ? "base station" : $"{CableCarLineIssueText.Number(issue.Along)} m along the line";
                    texts.Add($"{CableCarLineIssueText.Format(issue)} ({where})");
                }

                return texts;
            }
        }

        private void AddControls()
        {
            var row = StepBar.Root.Q("step-bar-buttons");
            EditTowersButton = MakeButton("cablecar-edit-towers", "Edit towers", EditTowers);
            AddTowerButton = MakeButton("cablecar-add-tower", "Add tower", AddTower);
            RemoveTowerButton = MakeButton("cablecar-remove-tower", "Remove tower", RemoveTower);
            ResetButton = MakeButton("cablecar-reset-towers", "Reset", ResetTowers);
            DoneButton = MakeButton("cablecar-done", "Done", Done);
            ReasonsButton = MakeButton("cablecar-reasons", "All reasons", ToggleReasons);
            var at = 0;
            foreach (var b in new[] { ReasonsButton, EditTowersButton, AddTowerButton, RemoveTowerButton, ResetButton, DoneButton })
            {
                row.Insert(at++, b);
            }

            TowerCountLabel = new Label { name = "cablecar-tower-count" };
            TowerCountLabel.AddToClassList("body");
            ReasonsLabel = new Label { name = "cablecar-reasons-list" };
            ReasonsLabel.AddToClassList("body");
            var parent = row.parent ?? StepBar.Root;
            parent.Insert(parent.IndexOf(row), TowerCountLabel);
            parent.Insert(parent.IndexOf(row), ReasonsLabel);

            // Tapping the reason lists every reason (feedback never by colour alone, no hover needed).
            StepBar.Root.Q<Label>("step-bar-reason")?.RegisterCallback<ClickEvent>(_ => ToggleReasons());
        }

        private static Button MakeButton(string name, string text, Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("step-bar__button");
            return button;
        }

        private static void Show(VisualElement e, bool shown) => e.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        private void Refresh()
        {
            var towersStep = State == CableCarToolState.Towers;
            Show(EditTowersButton, State == CableCarToolState.PlaceTop && HasTop);
            EditTowersButton.SetEnabled(!FindingTowers);
            Show(AddTowerButton, towersStep);
            Show(RemoveTowerButton, towersStep);
            Show(ResetButton, towersStep);
            Show(DoneButton, towersStep);
            Show(TowerCountLabel, towersStep);
            Show(StepBar.ConfirmButton, !towersStep);
            AddTowerButton.SetEnabled(_towers.Count < Type.MaxTowers && Plan != null && Plan.Path != null);
            RemoveTowerButton.SetEnabled(SelectedTower >= 0 && SelectedTower < _towers.Count);
            ResetButton.SetEnabled(TowersAdjusted);
            TowerCountLabel.text = $"Towers: {_towers.Count} of {Type.MaxTowers}"
                                   + (SelectedTower >= 0 ? $" · tower {SelectedTower + 1} selected" : string.Empty);
            var reasons = ReasonTexts;
            ReasonsButton.text = $"All reasons ({reasons.Count})";
            Show(ReasonsButton, reasons.Count > 1);
            if (reasons.Count <= 1)
            {
                _reasonsOpen = false;
            }

            ReasonsLabel.text = string.Join("\n", reasons);
            Show(ReasonsLabel, _reasonsOpen && reasons.Count > 0);
            Preview?.Show(this);
        }

        /// <summary>Opens or closes the list of every reason.</summary>
        public void ToggleReasons()
        {
            _reasonsOpen = !_reasonsOpen;
            Refresh();
        }

        /// <summary>Whether the reasons list is shown.</summary>
        public bool ReasonsOpen => _reasonsOpen && ReasonsLabel.style.display == DisplayStyle.Flex;

        // --- step 1 ---------------------------------------------------------------------------------------------

        /// <summary>Step 1: moves the base station preview and checks the spot.</summary>
        public void PlaceBase(float2 position)
        {
            if (State != CableCarToolState.PlaceBase)
            {
                return;
            }

            BasePosition = position;
            BaseIssues = _session.CheckCableCarBase(position);
            var valid = BaseIssues.Count == 0;
            StepBar.SetStep(StepBaseTitle, false);
            StepBar.SetFigures(null);
            Quote = null;
            StepBar.SetPrice(null, default);
            StepBar.SetState(valid, valid ? BaseValidText : CableCarLineIssueText.Format(BaseIssues[0]));
            Refresh();
        }

        // --- step 2 ---------------------------------------------------------------------------------------------

        /// <summary>Step 2: moves the top station preview; the towers follow the game's suggestion unless the player adjusted them.</summary>
        public void PlaceTop(float2 position)
        {
            if (State != CableCarToolState.PlaceTop)
            {
                return;
            }

            TopPosition = position;
            HasTop = true;
            if (TowersAdjusted)
            {
                // Keep the player's towers where they are along the line, heights chosen again for the new top.
                var along = new List<float>();
                var length = math.distance(BasePosition, TopPosition);
                foreach (var t in _towers)
                {
                    if (t.Along < length - CableCarLayout.ApproachLength)
                    {
                        along.Add(t.Along);
                    }
                }

                SetTowers(CableCarLineSolver.ChooseHeights(Type, BasePosition, TopPosition, along, _session.TowTerrain));
            }

            RequestSuggestion();
            CheckLine();
        }

        /// <summary>Asks for the game's suggestion for the current stations; until it is there the line shows "Finding towers…".</summary>
        private void RequestSuggestion()
        {
            if (math.distance(BasePosition, TopPosition) < 2f * CableCarLayout.ApproachLength + 10f)
            {
                _suggested = new List<CableCarTower>();
                FindingTowers = false;
            }
            else if (Suggester.TryGet(Type, BasePosition, TopPosition, _session.TowTerrain, _session.CableCarSite(), out var towers))
            {
                _suggested = towers;
                FindingTowers = false;
            }
            else
            {
                FindingTowers = true;
                return;
            }

            if (!TowersAdjusted)
            {
                SetTowers(_suggested);
            }
        }

        /// <summary>Picks up a suggestion that finished in the background (the owner calls this every frame).</summary>
        public void Tick()
        {
            if (FindingTowers && (State == CableCarToolState.PlaceTop || State == CableCarToolState.Towers))
            {
                RequestSuggestion();
                if (!FindingTowers)
                {
                    CheckLine();
                }
            }
        }

        private void SetTowers(IReadOnlyList<CableCarTower> towers)
        {
            _towers.Clear();
            _towers.AddRange(towers);
            if (SelectedTower >= _towers.Count)
            {
                SelectedTower = -1;
            }
        }

        /// <summary>Checks the whole line as previewed and shows its figures, reasons and price.</summary>
        private void CheckLine()
        {
            StepBar.SetStep(State == CableCarToolState.Towers ? StepTowersTitle : StepTopTitle, true);
            if (!HasTop)
            {
                Plan = null;
                Quote = null;
                StepBar.SetFigures(null);
                StepBar.SetPrice(null, default);
                StepBar.SetState(false, PlaceTopText);
                Refresh();
                return;
            }

            Plan = _session.CheckCableCarLine(Type, BasePosition, TopPosition, _towers);
            StepBar.SetFigures(FiguresText(Plan, _towers.Count));
            var valid = Plan.IsValid && !FindingTowers;
            Quote = valid ? _session.QuoteCableCarLine(Plan) : null;
            StepBar.SetPrice(Quote, Quote != null ? _session.CanAfford(Quote) : default);
            var text = FindingTowers ? FindingTowersText
                : Plan.IsValid ? LineValidText + (Plan.IsSummitStation(_session.Profile) ? " " + SummitText + "." : string.Empty)
                : CableCarLineIssueText.Format(Plan.Issues[0]);
            StepBar.SetState(valid, text);
            Refresh();
        }

        /// <summary>Length, rise, steepest gradient, towers, longest span, trip time, capacity at full speed, and "Summit station".</summary>
        public string FiguresText(CableCarLinePlan plan, int towers)
        {
            var figures = plan.Figures(Type.MaxSpeed);
            var text = new StringBuilder();
            text.Append($"{plan.Length.ToString("N0", Numbers)} m long · rises {plan.Rise.ToString("N0", Numbers)} m");
            if (figures == null)
            {
                return text.ToString();
            }

            var trip = (int)math.round(figures.TripTime);
            text.Append($" · steepest {figures.SteepestGradientDeg:0}° · {towers} {(towers == 1 ? "tower" : "towers")}");
            text.Append($" · longest span {figures.LongestSpan.ToString("N0", Numbers)} m · trip {trip / 60}:{trip % 60:00}");
            text.Append($" · {figures.Capacity.ToString("N0", Numbers)} skiers per hour");
            if (plan.IsSummitStation(_session.Profile))
            {
                text.Append(" · ").Append(SummitText);
            }

            return text.ToString();
        }

        // --- Towers step -----------------------------------------------------------------------------------------

        /// <summary>Edit towers: opens the Towers step.</summary>
        public void EditTowers()
        {
            if (State != CableCarToolState.PlaceTop || !HasTop || FindingTowers)
            {
                return;
            }

            State = CableCarToolState.Towers;
            SelectedTower = -1;
            CheckLine();
        }

        /// <summary>Done: back to step 2 with the towers as adjusted.</summary>
        public void Done()
        {
            if (State != CableCarToolState.Towers)
            {
                return;
            }

            State = CableCarToolState.PlaceTop;
            SelectedTower = -1;
            CheckLine();
        }

        /// <summary>The supports' places along the line: 0 (base), the towers, the top (horizontal metres).</summary>
        private List<float> Supports()
        {
            var supports = new List<float> { 0f };
            foreach (var t in _towers)
            {
                supports.Add(t.Along);
            }

            supports.Add(math.distance(BasePosition, TopPosition));
            supports.Sort();
            return supports;
        }

        /// <summary>Add tower: a tower in the middle of the longest span, its height chosen, and the checks run again.</summary>
        public void AddTower()
        {
            if (State != CableCarToolState.Towers || _towers.Count >= Type.MaxTowers)
            {
                return;
            }

            var supports = Supports();
            var best = 0;
            for (var i = 1; i < supports.Count - 1; i++)
            {
                if (supports[i + 1] - supports[i] > supports[best + 1] - supports[best])
                {
                    best = i;
                }
            }

            var at = (supports[best] + supports[best + 1]) * 0.5f;
            SetAlong(Along(), at, -1);
            SelectedTower = IndexOf(at);
        }

        /// <summary>Remove tower: removes the selected tower; the spans either side join.</summary>
        public void RemoveTower()
        {
            if (State != CableCarToolState.Towers || SelectedTower < 0 || SelectedTower >= _towers.Count)
            {
                return;
            }

            var along = Along();
            along.RemoveAt(SelectedTower);
            SelectedTower = -1;
            SetAlong(along, float.NaN, -1);
        }

        /// <summary>Reset: the towers are back where the game suggested them.</summary>
        public void ResetTowers()
        {
            if (State != CableCarToolState.Towers)
            {
                return;
            }

            TowersAdjusted = false;
            SelectedTower = -1;
            SetTowers(_suggested);
            CheckLine();
        }

        /// <summary>Selects tower <paramref name="index"/> (0-based; -1 clears the selection).</summary>
        public void SelectTower(int index)
        {
            if (State != CableCarToolState.Towers)
            {
                return;
            }

            SelectedTower = index >= 0 && index < _towers.Count ? index : -1;
            Refresh();
        }

        /// <summary>The tower within <see cref="PickRadius"/> of a map point (nearest first), or -1.</summary>
        public int TowerNear(float2 map)
        {
            if (!HasTop)
            {
                return -1;
            }

            var frame = new LineFrame(BasePosition, TopPosition);
            var found = -1;
            var bestDistance = PickRadius;
            for (var i = 0; i < _towers.Count; i++)
            {
                var d = math.distance(frame.ToMap(new float2(0f, _towers[i].Along)), map);
                if (d <= bestDistance)
                {
                    bestDistance = d;
                    found = i;
                }
            }

            return found;
        }

        /// <summary>Map position of tower <paramref name="index"/>.</summary>
        public float2 TowerPosition(int index) => new LineFrame(BasePosition, TopPosition).ToMap(new float2(0f, _towers[index].Along));

        /// <summary>Drags the selected tower to the point on the line nearest <paramref name="map"/> (kept between its neighbours).</summary>
        public void MoveSelectedTower(float2 map)
        {
            if (State != CableCarToolState.Towers || SelectedTower < 0 || SelectedTower >= _towers.Count)
            {
                return;
            }

            var frame = new LineFrame(BasePosition, TopPosition);
            var along = frame.ToLocal(map).y;
            var supports = Supports();
            var lo = supports[SelectedTower] + 1f;
            var hi = supports[SelectedTower + 2] - 1f;
            along = math.clamp(along, lo, hi);
            var list = Along();
            list[SelectedTower] = along;
            SetAlong(list, float.NaN, SelectedTower);
        }

        private List<float> Along()
        {
            var along = new List<float>();
            foreach (var t in _towers)
            {
                along.Add(t.Along);
            }

            return along;
        }

        private int IndexOf(float along)
        {
            for (var i = 0; i < _towers.Count; i++)
            {
                if (math.abs(_towers[i].Along - along) < 0.01f)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The player's towers at <paramref name="along"/> (plus one at <paramref name="add"/>), heights chosen again, checked.</summary>
        private void SetAlong(List<float> along, float add, int keepSelected)
        {
            if (!float.IsNaN(add))
            {
                along.Add(add);
            }

            TowersAdjusted = true;
            var selectedAt = keepSelected >= 0 ? along[keepSelected] : float.NaN;
            SetTowers(CableCarLineSolver.ChooseHeights(Type, BasePosition, TopPosition, along, _session.TowTerrain));
            if (!float.IsNaN(selectedAt))
            {
                SelectedTower = IndexOf(selectedAt);
            }

            CheckLine();
        }

        // --- Confirm, Back, Cancel, keyboard ------------------------------------------------------------------------

        /// <summary>The step's Confirm: step 1 to step 2; step 2 builds the cable car.</summary>
        public void Confirm()
        {
            if (State == CableCarToolState.PlaceBase && BaseIssues.Count == 0)
            {
                State = CableCarToolState.PlaceTop;
                HasTop = false;
                TowersAdjusted = false;
                _towers.Clear();
                CheckLine();
            }
            else if (State == CableCarToolState.PlaceTop && HasTop)
            {
                CheckLine(); // build exactly what is shown
                if (Plan == null || !Plan.IsValid || !StepBar.IsValid)
                {
                    return;
                }

                var result = new BuildCableCarCommand(Type.Id, BasePosition, TopPosition, _towers.ToArray(), Quote).Execute(_session);
                LastResult = result;
                Built = result.CableCar;
                if (result.Built)
                {
                    Suggester.Clear();
                    End();
                }
            }
        }

        /// <summary>Back: the Towers step to step 2; step 2 to step 1 with the base where it was and no top, towers or line.</summary>
        public void Back()
        {
            if (State == CableCarToolState.Towers)
            {
                Done();
            }
            else if (State == CableCarToolState.PlaceTop)
            {
                _towers.Clear();
                _suggested = new List<CableCarTower>();
                TowersAdjusted = false;
                FindingTowers = false;
                HasTop = false;
                Plan = null;
                Quote = null;
                State = CableCarToolState.PlaceBase;
                PlaceBase(BasePosition);
            }
        }

        /// <summary>Keyboard submit: presses Confirm when it is enabled (Done in the Towers step).</summary>
        public void Submit()
        {
            if (State == CableCarToolState.Towers)
            {
                Done();
            }
            else
            {
                StepBar.Submit();
            }
        }

        /// <summary>Keyboard cancel: leaves the Towers step, Back in step 2, Cancel in step 1.</summary>
        public void CancelAction()
        {
            if (State == CableCarToolState.PlaceBase)
            {
                End();
            }
            else
            {
                Back();
            }
        }

        /// <summary>A tap on the terrain: moves the active station, or in the Towers step selects the tower there.</summary>
        public void MoveActive(float2 map)
        {
            switch (State)
            {
                case CableCarToolState.PlaceBase:
                    PlaceBase(map);
                    break;
                case CableCarToolState.PlaceTop:
                    PlaceTop(map);
                    break;
                case CableCarToolState.Towers:
                    SelectTower(TowerNear(map));
                    break;
            }
        }

        /// <summary>A drag that started on the active preview (or, in the Towers step, on the selected tower).</summary>
        public void DragActive(float2 map)
        {
            if (State == CableCarToolState.Towers)
            {
                MoveSelectedTower(map);
            }
            else
            {
                MoveActive(map);
            }
        }

        /// <summary>Whether a press at <paramref name="map"/> grabs a preview; in the Towers step it selects the tower there.</summary>
        public bool Grab(float2 map)
        {
            if (State == CableCarToolState.Towers)
            {
                var tower = TowerNear(map);
                if (tower >= 0)
                {
                    SelectTower(tower);
                }

                return tower >= 0;
            }

            return State != CableCarToolState.Idle && math.distance(ActivePosition, map) <= PickRadius && (State == CableCarToolState.PlaceBase || HasTop);
        }

        /// <summary>The active preview's map position (base or top station, or the selected tower).</summary>
        public float2 ActivePosition =>
            State == CableCarToolState.PlaceBase ? BasePosition
            : State == CableCarToolState.Towers && SelectedTower >= 0 ? TowerPosition(SelectedTower)
            : TopPosition;

        /// <summary>Cancel: ends the tool with nothing built (unless Confirm built it just before).</summary>
        public void End()
        {
            if (State == CableCarToolState.Idle)
            {
                return;
            }

            State = CableCarToolState.Idle;
            Preview?.Dispose();
            StepBar.Root.RemoveFromHierarchy();
            Ended?.Invoke();
        }
    }
}
