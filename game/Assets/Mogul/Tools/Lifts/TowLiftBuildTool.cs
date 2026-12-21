using System;
using System.Globalization;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Terrain.Generation;
using Mogul.UI.Build;
using Mogul.UI.Build.TowLift;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Mogul.Tools.Lifts
{
    public enum TowLiftToolState
    {
        Idle,
        ChooseType,
        PlaceBase,
        PlaceTop,

        /// <summary>A gondola type was chosen: the <see cref="GondolaBuildTool"/> runs (gondola tow-lift-build-tool spec).</summary>
        Gondola,

        /// <summary>A cable car type was chosen: the <see cref="CableCarBuildTool"/> runs (cable car tow-lift-build-tool spec).</summary>
        CableCar,

        /// <summary>A fixed-grip or detachable chairlift was chosen: the <see cref="ChairLiftBuildTool"/> runs.</summary>
        Chair,
    }

    /// <summary>
    /// The Lifts build tool for tow lifts (tow lifts design §8, spec tow-lift-build-tool): choose Button lift or
    /// T-bar, place the base station (step 1), then the top station while the line is solved and previewed live
    /// (step 2), and confirm to build. Taps move the active station preview, a drag that starts on it moves it, any
    /// other drag is left to the camera. Previews never touch the session; Cancel leaves the world as it was.
    /// Pointer and keyboard input end in the public methods below, which the tests drive directly.
    /// </summary>
    public sealed class TowLiftBuildTool : MonoBehaviour, IBuildTool
    {
        public const string StepBaseTitle = "Place the base station";
        public const string StepTopTitle = "Place the top station";
        public const string BaseValidText = "Good spot for the base station.";
        public const string LineValidText = "Ready to build.";

        /// <summary>A press that moves less than this is a tap (reference pixels).</summary>
        public const float TapSlopPixels = 10f;

        /// <summary>The line is solved again once the top station moved this far (design §8).</summary>
        public const float SolveStepMetres = 0.5f;

        /// <summary>A press within this distance of the active preview drags it (or 44 px on screen, whichever is larger).</summary>
        public const float GrabRadiusMetres = 6f;

        public const float GrabRadiusPixels = 44f;

        private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-GB");

        [SerializeField] private VisualTreeAsset _pickerAsset;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private TowLiftPrefabSet _prefabs;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private VisualElement _layer;
        private MapCover _cover;
        private float2 _solvedTop = new float2(float.NaN, float.NaN);

        // Pointer state.
        private bool _pressing;
        private bool _pressOverUi;
        private bool _dragging;
        private bool _grabbed;
        private Vector2 _pressStart;

        public bool IsActive => State != TowLiftToolState.Idle;

        public event Action Ended;

        public TowLiftToolState State { get; private set; }

        public TowLiftType Type { get; private set; }

        public float2 BasePosition { get; private set; }

        public float2 TopPosition { get; private set; }

        /// <summary>The issues of the base spot in step 1.</summary>
        public System.Collections.Generic.IReadOnlyList<TowLineIssue> BaseIssues { get; private set; } = Array.Empty<TowLineIssue>();

        /// <summary>The base station's planned levelling in step 1 (null when its ground passes; lift-station-levelling).</summary>
        public StationLevellingPlan BaseLevelling { get; private set; }

        /// <summary>The planned levellings drawn on the ground (null while no type is chosen).</summary>
        public LevellingPreview Levelling { get; private set; }

        /// <summary>The line solved for the current top position (step 2).</summary>
        public TowLinePlan Plan { get; private set; }

        /// <summary>The price of <see cref="Plan"/> shown in the step bar (null when no valid line is shown); passed on Confirm.</summary>
        public Mogul.Simulation.Economy.Quote Quote { get; private set; }

        /// <summary>What the last Confirm's build did (built, or refused with the reason).</summary>
        public BuildTowLiftResult? LastResult { get; private set; }

        public TowLiftTypePicker Picker { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public TowStationPreview BasePreview { get; private set; }

        public TowLiftView LinePreview { get; private set; }

        /// <summary>How many times the line was solved this step (for the debounce).</summary>
        public int Solves { get; private set; }

        /// <summary>The lift the last Confirm built, if any.</summary>
        public TowLift Built { get; private set; }

        public VisualTreeAsset PickerAsset
        {
            get => _pickerAsset;
            set => _pickerAsset = value;
        }

        public VisualTreeAsset StepBarAsset
        {
            get => _stepBarAsset;
            set => _stepBarAsset = value;
        }

        public TowLiftPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public Camera Camera
        {
            get => _camera != null ? _camera : Camera.main;
            set => _camera = value;
        }

        /// <summary>A session to use instead of the runner's (tests and development tools).</summary>
        public GameSession SessionOverride { get; set; }

        private GameSession Session => SessionOverride ?? (_runner != null ? _runner.EnsureSession() : null);

        private ITowTerrain Terrain => Session.TowTerrain;

        private void Start()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            if (BuildToolRegistry.Current != null)
            {
                Register(BuildToolRegistry.Current);
            }

            BuildToolRegistry.Ready += Register;
            ReplacePreview = new LiftReplaceWorldPreview(transform, _prefabs, () => Session?.TowTerrain, () => Session?.Profile, () =>
            {
                var presenter = FindFirstObjectByType<Mogul.Presentation.Lifts.CableCar.CableCarPresenter>();
                return presenter != null ? presenter.Info : null;
            });
            Mogul.UI.Details.LiftReplaceLinks.ShowPreview = ReplacePreview.Show;
        }

        /// <summary>The in-world preview of a lift replacement chosen in the lift panel (lift-replacement).</summary>
        public LiftReplaceWorldPreview ReplacePreview { get; private set; }

        private void Register(BuildToolRegistry registry) => registry.Register(BuildCategory.Lifts, this);

        private void OnDestroy()
        {
            BuildToolRegistry.Ready -= Register;
            DisposePreviews();
            if (ReplacePreview != null)
            {
                if (Mogul.UI.Details.LiftReplaceLinks.ShowPreview == (Action<Mogul.Simulation.Lifts.LiftReplacePreview>)ReplacePreview.Show)
                {
                    Mogul.UI.Details.LiftReplaceLinks.ShowPreview = null;
                }

                ReplacePreview.Dispose();
                ReplacePreview = null;
            }
        }

        // --- tool lifecycle ---------------------------------------------------------------------------------------

        public void Begin(VisualElement layer)
        {
            if (IsActive)
            {
                return;
            }

            _layer = layer;
            State = TowLiftToolState.ChooseType;
            Picker = new TowLiftTypePicker(_pickerAsset, TowLiftCatalogue.All, GondolaLiftCatalogue.All, CableCarCatalogue.All,
                Session != null ? new Mogul.Simulation.Economy.BuildCardPrices(Session.Prices) : null,
                Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.All, Mogul.Simulation.Lifts.Detachable.DetachableLiftCatalogue.All);
            Picker.Chosen += ChooseType;
            Picker.GondolaChosen += ChooseGondola;
            Picker.CableCarChosen += ChooseCableCar;
            Picker.ChairChosen += ChooseChair;
            Picker.DetachableChosen += ChooseDetachable;
            Picker.Cancelled += End;
            Picker.OpenResearchRequested += OpenResearch;
            ShowLocks();
            Mogul.UI.Build.BuildCardBalance.Watch(Picker.Root, Session?.Ledger, Picker.ApplyBalance);
            _layer.Add(Picker.Root);
            Picker.Focus();
        }

        /// <summary>Marks the types whose research is not invented as locked, and listens for inventions while choosing (research-locks).</summary>
        private void ShowLocks()
        {
            var session = Session;
            if (session == null)
            {
                return;
            }

            Picker.ApplyUnlocks(new SessionLiftUnlocks(session), ResearchName);

            _research = session.Research;
            _research.InventedProject += OnInvented;
        }

        private Mogul.Simulation.Research.ResearchSystem _research;

        private void OnInvented(Mogul.Simulation.Research.ResearchProject project)
        {
            if (Picker == null || _research == null)
            {
                return;
            }

            if (Session != null)
            {
                Picker.ApplyUnlocks(new SessionLiftUnlocks(Session), ResearchName);
            }
        }

        /// <summary>Raised when an unlocked gondola type is chosen; the gondola build tool takes over from here.</summary>
        public event Action<GondolaLiftType> GondolaChosen;

        /// <summary>A gondola card: does nothing while the type is locked, else ends the type choice and hands over.</summary>
        public void ChooseGondola(GondolaLiftType type)
        {
            if (State != TowLiftToolState.ChooseType || (Session != null && !Session.IsLiftUnlocked(type.Id)))
            {
                return;
            }

            StopListeningForInventions();
            Picker.Root.RemoveFromHierarchy();
            Picker = null;
            State = TowLiftToolState.Gondola;
            var start = Terrain.Size * 0.5f;
            if (Camera != null && ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit))
            {
                start = hit;
            }

            Gondola = new GondolaBuildTool(Session, _layer, _stepBarAsset, type, start, GondolaPreviewFactory ?? DefaultGondolaPreview());
            Gondola.Ended += End;
            GondolaChosen?.Invoke(type);
        }

        /// <summary>The gondola build tool while a gondola is being built; null otherwise.</summary>
        public GondolaBuildTool Gondola { get; private set; }

        /// <summary>Makes the 3D preview of a gondola line (set by the presentation; null: no 3D preview).</summary>
        public static Func<GondolaBuildTool, IGondolaPreview> GondolaPreviewFactory { get; set; }

        /// <summary>Without a test factory: the station levellings drawn on the ground (lift-station-levelling).</summary>
        private Func<GondolaBuildTool, IGondolaPreview> DefaultGondolaPreview() =>
            _ => new GondolaLevellingPreview(transform, _prefabs != null ? _prefabs.Marker : null, () => _runner != null ? _runner.Loader : null, () => Session?.TowTerrain,
                () => Session?.Profile);

        /// <summary>Raised when an unlocked cable car type is chosen; the cable car build tool takes over from here.</summary>
        public event Action<CableCarType> CableCarChosen;

        /// <summary>A cable car card: does nothing while the type is locked, else ends the type choice and hands over.</summary>
        public void ChooseCableCar(CableCarType type)
        {
            if (State != TowLiftToolState.ChooseType || (Session != null && !Session.IsLiftUnlocked(type.Id)))
            {
                return;
            }

            StopListeningForInventions();
            Picker.Root.RemoveFromHierarchy();
            Picker = null;
            State = TowLiftToolState.CableCar;
            var start = Terrain.Size * 0.5f;
            if (Camera != null && ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit))
            {
                start = hit;
            }

            CableCarTool = new CableCarBuildTool(Session, _layer, _stepBarAsset, type, start, CableCarPreviewFactory ?? DefaultCableCarPreview(),
                Application.isPlaying ? new CableCarTowerSuggester() : null);
            CableCarTool.Ended += End;
            CableCarChosen?.Invoke(type);
        }

        /// <summary>The cable car build tool while a cable car is being built; null otherwise.</summary>
        public CableCarBuildTool CableCarTool { get; private set; }

        /// <summary>Makes the 3D preview of a cable car line (set by the presentation; null: no 3D preview).</summary>
        public static Func<CableCarBuildTool, ICableCarPreview> CableCarPreviewFactory { get; set; }

        /// <summary>The 3D preview from the scene's cable car presenter (its model info) and the tow ghosts; null outside play mode.</summary>
        private Func<CableCarBuildTool, ICableCarPreview> DefaultCableCarPreview()
        {
            var presenter = Application.isPlaying ? FindFirstObjectByType<Mogul.Presentation.Lifts.CableCar.CableCarPresenter>() : null;
            if (presenter == null || presenter.Info == null)
            {
                return null;
            }

            var info = presenter.Info;
            var terrain = Terrain;
            var profile = Session.Profile;
            return _ => new CableCarBuildPreview(transform, info, _prefabs, terrain, profile);
        }

        /// <summary>Raised when an unlocked chairlift type of either family is chosen; the chairlift build tool takes over.</summary>
        public event Action<IChairLineSpec> ChairChosen;

        /// <summary>A fixed-grip chairlift card: does nothing while the type is locked, else hands over to the chairlift tool.</summary>
        public void ChooseChair(ChairLiftType type) => StartChair(ChairLineSpec.From(type));

        /// <summary>A detachable chairlift card: does nothing while the type is locked, else hands over to the chairlift tool.</summary>
        public void ChooseDetachable(DetachableLiftType type) => StartChair(ChairLineSpec.From(type));

        private void StartChair(IChairLineSpec spec)
        {
            if (State != TowLiftToolState.ChooseType || (Session != null && !Session.IsLiftUnlocked(spec.TypeId)))
            {
                return;
            }

            StopListeningForInventions();
            Picker.Root.RemoveFromHierarchy();
            Picker = null;
            State = TowLiftToolState.Chair;
            var start = Terrain.Size * 0.5f;
            if (Camera != null && ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit))
            {
                start = hit;
            }

            ChairTool = new ChairLiftBuildTool(Session, _layer, _stepBarAsset, spec, start, ChairPreviewFactory ?? DefaultChairPreview());
            ChairTool.Ended += End;
            ChairChosen?.Invoke(spec);
        }

        /// <summary>The chairlift build tool while a chairlift is being built; null otherwise.</summary>
        public ChairLiftBuildTool ChairTool { get; private set; }

        /// <summary>Makes the 3D preview of a chairlift line (tests; null: the scene's chairlift presenter and the tow ghosts).</summary>
        public static Func<ChairLiftBuildTool, IChairLiftPreview> ChairPreviewFactory { get; set; }

        /// <summary>The 3D preview from the scene's chairlift presenter (its station prefabs) and the tow ghosts; null outside play mode.</summary>
        private Func<ChairLiftBuildTool, IChairLiftPreview> DefaultChairPreview()
        {
            if (!Application.isPlaying)
            {
                return null;
            }

            var presenter = FindFirstObjectByType<Mogul.Presentation.Lifts.Chair.ChairLiftPresenter>();
            var terrain = Terrain;
            var profile = Session.Profile;
            Func<string, (GameObject, GameObject)> stations = presenter != null ? presenter.StationsOf : (Func<string, (GameObject, GameObject)>)null;
            return _ => new ChairLiftBuildPreview(transform, stations, _prefabs, terrain, profile);
        }

        /// <summary>The name of the project that still locks a lift type (the "Requires research: …" text), or null.</summary>
        private string ResearchName(string liftTypeId) => Session?.Research.LockingProject(liftTypeId)?.Name;

        private void StopListeningForInventions()
        {
            if (_research != null)
            {
                _research.InventedProject -= OnInvented;
                _research = null;
            }
        }

        /// <summary>Open Research on a locked card: the tool ends (as Cancel) and the Research panel opens.</summary>
        private void OpenResearch()
        {
            End();
            Mogul.UI.Hud.ResearchLinks.OpenResearch?.Invoke();
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            if (CableCarTool != null)
            {
                var car = CableCarTool;
                CableCarTool = null;
                car.Ended -= End;
                car.End();
            }

            if (ChairTool != null)
            {
                var chair = ChairTool;
                ChairTool = null;
                chair.Ended -= End;
                chair.End();
            }

            if (Gondola != null)
            {
                var gondola = Gondola;
                Gondola = null;
                gondola.Ended -= End;
                gondola.End();
            }

            DisposePreviews();
            StopListeningForInventions();
            Picker?.Root.RemoveFromHierarchy();
            StepBar?.Root.RemoveFromHierarchy();
            Picker = null;
            StepBar = null;
            Plan = null;
            Quote = null;
            State = TowLiftToolState.Idle;
            BuildPointer.Claimed = false;
            _pressing = false;
            Ended?.Invoke();
        }

        public void ChooseType(TowLiftType type)
        {
            if (State != TowLiftToolState.ChooseType || (Session != null && !Session.IsUnlocked(type.Id)))
            {
                return;
            }

            StopListeningForInventions();
            Type = type;
            Picker.Root.RemoveFromHierarchy();
            Picker = null;
            StepBar = new BuildStepBar(_stepBarAsset);
            StepBar.Confirmed += Confirm;
            StepBar.Back += Back;
            StepBar.Cancelled += End;
            _layer.Add(StepBar.Root);
            _cover ??= _runner.Loader != null && _runner.Loader.Map != null ? _runner.Loader.Map.BuildCover() : null;

            BasePreview = TowStationPreview.Create(Session.Profile, transform, _prefabs, type.Id, false);
            Levelling = new LevellingPreview(transform, _prefabs != null ? _prefabs.Marker : null, () => _runner != null ? _runner.Loader : null);
            State = TowLiftToolState.PlaceBase;
            var start = ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit) ? hit : Terrain.Size * 0.5f;
            PlaceBase(start);
        }

        // --- steps ------------------------------------------------------------------------------------------------

        /// <summary>Step 1: moves the base station preview (facing uphill) and checks the spot.</summary>
        public void PlaceBase(float2 position)
        {
            if (State != TowLiftToolState.PlaceBase)
            {
                return;
            }

            BasePosition = position;
            var issues = TowLineSolver.CheckBase(position, Terrain, Session.Lifts, Session.LevellingSite(), out var level);
            BaseIssues = issues;
            var valid = issues.Count == 0;
            BaseLevelling = level;
            var levelValid = level != null && !issues.Exists(i => i.Kind is TowLineIssueKind.BaseTooSteepToLevel or TowLineIssueKind.Levelling);
            Levelling?.Show(levelValid ? new[] { level } : null, level != null && !levelValid ? new[] { level } : null, Terrain, Session.Profile);
            var ground = levelValid ? level.FlatHeight : Terrain.AltitudeAt(position.x, position.y);
            BasePreview.Place(Session.Profile, position, ground, UphillYaw(position), valid);
            StepBar.SetStep(StepBaseTitle, false);
            StepBar.SetFigures(null);
            Quote = null;
            StepBar.SetPrice(null, default);
            StepBar.SetState(valid, valid ? BaseValidText : TowLineIssueText.Format(issues[0], Type));
        }

        /// <summary>Step 2: moves the top station and, once it moved 0.5 m since the last solve, solves the line again.</summary>
        public void PlaceTop(float2 position, bool force = false)
        {
            if (State != TowLiftToolState.PlaceTop)
            {
                return;
            }

            TopPosition = position;
            if (!force && math.all(math.isfinite(_solvedTop)) && math.distance(position, _solvedTop) < SolveStepMetres)
            {
                return;
            }

            _solvedTop = position;
            Solves++;
            Plan = Session.PlanTowLine(Type, BasePosition, position);
            LinePreview?.Dispose();
            var cover = _cover;
            LinePreview = TowLiftView.CreatePreview(Session.Profile, transform, _prefabs, Plan, Terrain, cover != null ? i => cover.Trees[i].Position : null);
            Levelling?.Show(Plan.Levellings, Plan.RefusedLevellings, Terrain, Session.Profile);
            StepBar.SetStep(StepTopTitle, true);
            StepBar.SetFigures(FiguresText(Plan));
            Quote = Plan.IsValid ? Session.QuoteTowLine(Plan) : null;
            StepBar.SetPrice(Quote, Quote != null ? Session.CanAfford(Quote) : default);
            StepBar.SetState(Plan.IsValid, Plan.IsValid ? LineValidText : TowLineIssueText.Format(Plan.Issues[0], Type));
        }

        /// <summary>Moves whichever station preview is active.</summary>
        public void MoveActiveStation(float2 position)
        {
            if (State == TowLiftToolState.Gondola)
            {
                Gondola?.MoveActive(position);
                return;
            }

            if (State == TowLiftToolState.Chair)
            {
                ChairTool?.MoveActive(position);
                return;
            }

            if (State == TowLiftToolState.CableCar)
            {
                CableCarTool?.MoveActive(position);
                return;
            }

            if (State == TowLiftToolState.PlaceBase)
            {
                PlaceBase(position);
            }
            else if (State == TowLiftToolState.PlaceTop)
            {
                PlaceTop(position);
            }
        }

        public void Confirm()
        {
            if (State == TowLiftToolState.PlaceBase && BaseIssues.Count == 0)
            {
                State = TowLiftToolState.PlaceTop;
                BasePreview.SetVisible(false);
                Solves = 0;
                _solvedTop = new float2(float.NaN, float.NaN);
                var uphill = math.radians(BasePreview.YawDegrees);
                var reach = Type.Id == TowLiftCatalogue.ButtonId ? 200f : 500f;
                var top = math.clamp(BasePosition + new float2(math.sin(uphill), math.cos(uphill)) * reach, 8f, Terrain.Size - 8f);
                PlaceTop(top, true);
            }
            else if (State == TowLiftToolState.PlaceTop && Plan != null && Plan.IsValid && StepBar.IsValid)
            {
                if (math.distance(TopPosition, _solvedTop) > 1e-4f)
                {
                    PlaceTop(TopPosition, true); // build exactly what is shown
                    if (!Plan.IsValid || !StepBar.IsValid)
                    {
                        return;
                    }
                }

                if (!Session.CanAfford(Quote).IsOk)
                {
                    StepBar.SetPrice(Quote, Session.CanAfford(Quote)); // the balance changed since the preview
                    return;
                }

                var result = new BuildTowLiftCommand(Type.Id, BasePosition, TopPosition, Quote).Execute(Session);
                LastResult = result;
                Built = result.Lift;
                End();
            }
        }

        /// <summary>Step 2 back to step 1, keeping the base station where it was.</summary>
        public void Back()
        {
            if (State != TowLiftToolState.PlaceTop)
            {
                return;
            }

            LinePreview?.Dispose();
            LinePreview = null;
            Plan = null;
            Quote = null;
            State = TowLiftToolState.PlaceBase;
            BasePreview.SetVisible(true);
            PlaceBase(BasePosition);
        }

        /// <summary>Keyboard Submit: confirms when Confirm is enabled.</summary>
        public void Submit()
        {
            if (State == TowLiftToolState.Gondola)
            {
                Gondola?.Submit();
                return;
            }

            if (State == TowLiftToolState.Chair)
            {
                ChairTool?.Submit();
                return;
            }

            if (State == TowLiftToolState.CableCar)
            {
                CableCarTool?.Submit();
                return;
            }

            if (State == TowLiftToolState.PlaceBase || State == TowLiftToolState.PlaceTop)
            {
                StepBar.Submit();
            }
        }

        /// <summary>Keyboard Cancel: Back in step 2, Cancel in step 1 and in the type choice.</summary>
        public void CancelAction()
        {
            if (State == TowLiftToolState.Gondola)
            {
                Gondola?.CancelAction();
                return;
            }

            if (State == TowLiftToolState.Chair)
            {
                ChairTool?.CancelAction();
                return;
            }

            if (State == TowLiftToolState.CableCar)
            {
                CableCarTool?.CancelAction();
                return;
            }

            if (State == TowLiftToolState.PlaceTop)
            {
                Back();
            }
            else
            {
                End();
            }
        }

        // --- pointer ----------------------------------------------------------------------------------------------

        /// <summary>A tap (click or touch) on the screen: moves the active station preview to the terrain there.</summary>
        public void TapScreen(Vector2 screen)
        {
            if (ScreenToMap(screen, out var map))
            {
                MoveActiveStation(map);
            }
        }

        /// <summary>Whether a press at this screen point starts on the active station preview (and so drags it).</summary>
        public bool IsOnActiveStation(Vector2 screen)
        {
            var camera = Camera;
            if (camera == null || !(State == TowLiftToolState.PlaceBase || State == TowLiftToolState.PlaceTop || State == TowLiftToolState.Gondola || State == TowLiftToolState.CableCar || State == TowLiftToolState.Chair))
            {
                return false;
            }

            if (State == TowLiftToolState.CableCar)
            {
                return CableCarTool != null && ScreenToMap(screen, out var pressed) && CableCarTool.Grab(pressed);
            }

            var at = State == TowLiftToolState.Gondola && Gondola != null ? Gondola.ActivePosition
                : State == TowLiftToolState.Chair && ChairTool != null ? ChairTool.ActivePosition
                : State == TowLiftToolState.PlaceBase ? BasePosition : TopPosition;
            var world = new Vector3(at.x, Terrain.AltitudeAt(at.x, at.y) - Session.Profile.ValleyFloor + 2f, at.y);
            var centre = camera.WorldToScreenPoint(world);
            if (centre.z <= 0f)
            {
                return false;
            }

            var edge = camera.WorldToScreenPoint(world + camera.transform.right * GrabRadiusMetres);
            var radius = Mathf.Max(GrabRadiusPixels * UiScale, Vector2.Distance(centre, edge));
            return Vector2.Distance(centre, screen) <= radius;
        }

        /// <summary>A drag that started on the active preview: moves it (a cable car tower only along the line).</summary>
        public void DragScreen(Vector2 screen)
        {
            if (!ScreenToMap(screen, out var map))
            {
                return;
            }

            if (State == TowLiftToolState.CableCar)
            {
                CableCarTool?.DragActive(map);
            }
            else
            {
                MoveActiveStation(map);
            }
        }

        /// <summary>Keeps the cable car's tower and station hit targets at least 44 × 44 reference pixels at any zoom.</summary>
        private void UpdatePickRadius()
        {
            var camera = Camera;
            if (camera == null || !ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var centreMap))
            {
                return;
            }

            var world = new Vector3(centreMap.x, Terrain.AltitudeAt(centreMap.x, centreMap.y) - Session.Profile.ValleyFloor, centreMap.y);
            var a = camera.WorldToScreenPoint(world);
            var b = camera.WorldToScreenPoint(world + camera.transform.right);
            var pixelsPerMetre = Vector2.Distance(a, b);
            CableCarTool.PickRadius = pixelsPerMetre > 1e-4f
                ? Mathf.Max(CableCarBuildTool.DefaultPickRadius, GrabRadiusPixels * 0.5f * UiScale / pixelsPerMetre)
                : CableCarBuildTool.DefaultPickRadius;
        }

        private static float UiScale => Mathf.Max(1f, Screen.height / 1080f);

        public bool ScreenToMap(Vector2 screen, out float2 map)
        {
            map = default;
            var camera = Camera;
            if (camera == null)
            {
                return false;
            }

            var ray = camera.ScreenPointToRay(screen);
            foreach (var hit in Physics.RaycastAll(ray, 20000f))
            {
                if (hit.collider is TerrainCollider)
                {
                    map = new float2(hit.point.x, hit.point.z);
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            if (State == TowLiftToolState.CableCar && CableCarTool != null)
            {
                CableCarTool.Tick();
                UpdatePickRadius();
            }

            if (State == TowLiftToolState.ChooseType)
            {
                // Escape closes the lift type choice, as in the other build pickers (build-cards "Mouse, touch and keyboard").
                var keys = Keyboard.current;
                if (keys != null && !Mogul.Simulation.Viewing.TextInputFocus.Active && keys.escapeKey.wasPressedThisFrame)
                {
                    End();
                }

                return;
            }

            if (!(State == TowLiftToolState.PlaceBase || State == TowLiftToolState.PlaceTop || State == TowLiftToolState.Gondola || State == TowLiftToolState.CableCar || State == TowLiftToolState.Chair))
            {
                return;
            }

            ReadKeyboard();
            ReadPointer();
        }

        private void ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Mogul.Simulation.Viewing.TextInputFocus.Active) // typing in a text field (lift-pass-pricing)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelAction();
                return;
            }

            // Enter on a focused tool button is handled by the button itself.
            var focused = _layer?.panel?.focusController?.focusedElement as VisualElement;
            var onToolButton = focused is Button && _layer.Contains(focused);
            if (!onToolButton && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                Submit();
            }
        }

        private void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            var position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _pressing = true;
                _dragging = false;
                _pressStart = position;
                _pressOverUi = IsOverUi(position);
                _grabbed = !_pressOverUi && IsOnActiveStation(position);
                BuildPointer.Claimed = _grabbed;
            }

            if (!_pressing)
            {
                return;
            }

            if (pointer.press.isPressed)
            {
                if (!_dragging && Vector2.Distance(position, _pressStart) > TapSlopPixels * UiScale)
                {
                    _dragging = true;
                }

                if (_dragging && _grabbed)
                {
                    DragScreen(position);
                }
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                if (!_pressOverUi && !_dragging)
                {
                    TapScreen(position);
                }

                _pressing = false;
                _grabbed = false;
                BuildPointer.Claimed = false;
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

        // --- helpers ----------------------------------------------------------------------------------------------

        /// <summary>The steepest uphill direction of the ground at a point, as a yaw (degrees, 0 = +Z).</summary>
        public float UphillYaw(float2 at)
        {
            const float h = 4f;
            var dx = Terrain.AltitudeAt(at.x + h, at.y) - Terrain.AltitudeAt(at.x - h, at.y);
            var dz = Terrain.AltitudeAt(at.x, at.y + h) - Terrain.AltitudeAt(at.x, at.y - h);
            return math.lengthsq(new float2(dx, dz)) < 1e-8f ? 0f : math.degrees(math.atan2(dx, dz));
        }

        public static string FiguresText(TowLinePlan plan) =>
            $"{plan.Length.ToString("N0", Numbers)} m long · rises {plan.Rise.ToString("N0", Numbers)} m · steepest {plan.SteepestGradientDeg:0}° · "
            + $"{plan.Poles.Length} poles · {plan.CapacityAtFullSpeed.ToString("N0", Numbers)} skiers per hour";

        private void DisposePreviews()
        {
            if (BasePreview != null)
            {
                BasePreview.Dispose();
            }

            if (LinePreview != null)
            {
                LinePreview.Dispose();
            }

            BasePreview = null;
            LinePreview = null;
            Levelling?.Dispose();
            Levelling = null;
        }
    }
}
