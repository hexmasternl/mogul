using System;
using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Services
{
    public enum ServiceToolState
    {
        Idle,

        /// <summary>The Services picker is showing.</summary>
        ChooseService,

        /// <summary>A service building preview is being moved and rotated.</summary>
        PlaceBuilding,

        /// <summary>An added <see cref="IServicePlacementMode"/> is placing (it owns UI and input).</summary>
        PlaceOther,
    }

    /// <summary>
    /// The one Services build tool (game-play-build-service-buildings design §7, spec service-build-tool), the build
    /// menu's Services option: the <see cref="ServicePicker"/> with a card per service item, then the placement mode of
    /// the chosen card. The service building mode is built in (mirroring the apartment tool): move and rotate a preview
    /// over the terrain while the spot is checked, and place it or go back or cancel. Other changes add their items
    /// (ski garden, ski school) with <see cref="AddMode"/>. The preview never touches the session; only
    /// <see cref="Place"/> builds, through <see cref="BuildServiceBuildingCommand"/>. Pointer and keyboard input
    /// (ServiceBuildTool.Input.cs) end in the public methods below, which the tests drive directly.
    /// </summary>
    public sealed partial class ServiceBuildTool : MonoBehaviour, IBuildTool
    {
        public const string Id = "services";
        public const string Label = "Services";
        public const string StepTitle = "Place the building";
        public const string PlaceText = "Place";
        public const string RotateLeftText = "Rotate left";
        public const string RotateRightText = "Rotate right";

        /// <summary>One press of Rotate turns the preview this far (degrees).</summary>
        public const float RotateStepDegrees = 15f;

        /// <summary>The spot is checked again once the preview moved this far (design §7).</summary>
        public const float RecheckMetres = 0.25f;

        [SerializeField] private VisualTreeAsset _pickerAsset;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private ServiceBuildingPrefabSet _prefabs;
        [Tooltip("The parked vehicles of the preview; defaults to the building prefab set's vehicles.")]
        [SerializeField] private ServiceVehiclePrefabSet _vehicles;
        [Tooltip("Unlit colour material for the rings on trees the build removes.")]
        [SerializeField] private Material _marker;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private readonly List<IServicePlacementMode> _modes = new List<IServicePlacementMode>();
        private VisualElement _layer;
        private float2 _checkedCentre = new float2(float.NaN, float.NaN);
        private float _checkedYaw = float.NaN;

        public bool IsActive => State != ServiceToolState.Idle;

        public event Action Ended;

        public ServiceToolState State { get; private set; }

        /// <summary>The service building being placed (meaningful in <see cref="ServiceToolState.PlaceBuilding"/>).</summary>
        public ServiceBuildingDesign Design { get; private set; }

        /// <summary>The added mode that is placing, or null.</summary>
        public IServicePlacementMode ActiveMode { get; private set; }

        /// <summary>Map position (x, z) of the preview's footprint centre.</summary>
        public float2 Centre { get; private set; }

        /// <summary>The preview's yaw, clockwise from above, in [0, 360).</summary>
        public float YawDegrees { get; private set; }

        /// <summary>The check for the current centre and yaw.</summary>
        public ServiceBuildingPlacementResult Check { get; private set; }

        /// <summary>How many times the spot was checked since the building was chosen (for the debounce).</summary>
        public int Checks { get; private set; }

        public ServicePicker Picker { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button RotateLeftButton { get; private set; }

        public Button RotateRightButton { get; private set; }

        public ServiceBuildingPreview Preview { get; private set; }

        /// <summary>The service building the last Place built, if any.</summary>
        public BuiltServiceBuilding Built { get; private set; }

        /// <summary>The parking lot the last run built (null until one is; game-play-visitor-spawning 3.2).</summary>
        public Mogul.Simulation.Visitors.BuiltParkingLot BuiltLot { get; private set; }

        /// <summary>The Parking lot card: spaces and day visitors at its default size, its size range, valley only.</summary>
        public static ServiceCard ParkingLotCard => LotCard(Mogul.Simulation.Visitors.ParkingLotTypes.Small);

        /// <summary>The Large parking lot card (game-play-parking-lot-upgrade).</summary>
        public static ServiceCard LargeParkingLotCard => LotCard(Mogul.Simulation.Visitors.ParkingLotTypes.Large);

        /// <summary>The build card of a parking lot type, priced from <paramref name="prices"/> (the shipped prices when null).</summary>
        public static ServiceCard LotCard(Mogul.Simulation.Visitors.ParkingLotType type, Mogul.Simulation.Economy.BuildCardPrices prices = null) =>
            new ServiceCard(ServicePicker.KeyOf(type.Design), type.Name,
                    new ServiceCardLine("capacity", type.DefaultSpaces + " spaces · " + type.DefaultCapacity + " day visitors a day"),
                    new ServiceCardLine("footprint", $"{type.MinSideM:0}–{type.MaxSideM:0} m a side"),
                    new ServiceCardLine("region", ServicePicker.RegionText(type.Design)))
                .WithPicture(type.Id)
                .WithPrice((prices ?? ServicePicker.DefaultCardPrices).ParkingLot(type.Id, type.DefaultSpaces));

        /// <summary>The lot type being placed (the Parking lot when none is).</summary>
        public Mogul.Simulation.Visitors.ParkingLotType LotType => Mogul.Simulation.Visitors.ParkingLotTypes.OrSmall(Design.Id);

        /// <summary>True while a parking lot is being placed.</summary>
        public bool IsPlacingLot => State == ServiceToolState.PlaceBuilding && Mogul.Simulation.Visitors.ParkingLotTypes.IsLot(Design.Id);

        /// <summary>The added placement modes, in the order their cards follow the service buildings.</summary>
        public IReadOnlyList<IServicePlacementMode> Modes => _modes;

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

        public ServiceBuildingPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public ServiceVehiclePrefabSet Vehicles
        {
            get => _vehicles != null ? _vehicles : _prefabs != null ? _prefabs.Vehicles : null;
            set => _vehicles = value;
        }

        public Material Marker
        {
            get => _marker;
            set => _marker = value;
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

        private GameSession Session => _runner != null ? _runner.EnsureSession() : null;

        private void Start()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            if (FindFirstObjectByType<InfrastructureBuildMode>() == null)
            {
                gameObject.AddComponent<InfrastructureBuildMode>(); // roads, bus stops and shuttle lines (game-play-parking-roads-shuttle 6.2, 6.3)
            }

            if (BuildToolRegistry.Current != null)
            {
                Register(BuildToolRegistry.Current);
            }

            BuildToolRegistry.Ready += Register;
        }

        /// <summary>The one Services tool; other service items join it through <see cref="AddMode"/>, not a second registration.</summary>
        private void Register(BuildToolRegistry registry) => registry.Register(BuildCategory.Services, this);

        private void OnDestroy()
        {
            BuildToolRegistry.Ready -= Register;
            if (IsActive)
            {
                EndActiveMode();
                BuildPointer.Claimed = false;
                BuildPointer.RotateKeysClaimed = false;
            }

            DisposePreview();
        }

        // --- placement modes --------------------------------------------------------------------------------------

        /// <summary>
        /// Adds a placement mode with its cards (after the service buildings and earlier modes). Takes effect the next
        /// time the picker opens. Adding the same mode twice does nothing.
        /// </summary>
        public void AddMode(IServicePlacementMode mode)
        {
            if (mode == null)
            {
                throw new ArgumentNullException(nameof(mode));
            }

            if (!_modes.Contains(mode))
            {
                _modes.Add(mode);
            }
        }

        /// <summary>Removes a placement mode; false if it was not added or is placing.</summary>
        public bool RemoveMode(IServicePlacementMode mode) => mode != ActiveMode && _modes.Remove(mode);

        /// <summary>Every card the picker shows, in order: the service buildings, then each mode's cards.</summary>
        public List<ServiceCard> AllCards()
        {
            var cardPrices = Session != null ? new Mogul.Simulation.Economy.BuildCardPrices(Session.Prices) : null;
            var cards = new List<ServiceCard>(ServicePicker.CardsFor(ServiceBuildingCatalogue.All, cardPrices))
            {
                LotCard(Mogul.Simulation.Visitors.ParkingLotTypes.Small, cardPrices), LotCard(Mogul.Simulation.Visitors.ParkingLotTypes.Large, cardPrices),
            };
            foreach (var mode in _modes)
            {
                cards.AddRange(mode.Cards);
            }

            return cards;
        }

        // --- tool lifecycle ---------------------------------------------------------------------------------------

        public void Begin(VisualElement layer)
        {
            if (IsActive)
            {
                return;
            }

            _layer = layer;
            Built = null;
            BuiltLot = null;
            ShowPicker();
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            EndActiveMode();
            DisposePreview();
            Picker?.Root.RemoveFromHierarchy();
            StepBar?.Root.RemoveFromHierarchy();
            Picker = null;
            StepBar = null;
            RotateLeftButton = null;
            RotateRightButton = null;
            State = ServiceToolState.Idle;
            HideLotHandles();
            ResetPointer();
            Ended?.Invoke();
        }

        private void ShowPicker()
        {
            State = ServiceToolState.ChooseService;
            Picker = new ServicePicker(_pickerAsset, AllCards());
            Picker.Chosen += key => Choose(key);
            Picker.Cancelled += End;
            Mogul.UI.Build.BuildCardBalance.Watch(Picker.Root, Session?.Ledger, Picker.ApplyBalance);
            _layer?.Add(Picker.Root);
            Picker.Focus();
        }

        /// <summary>Starts the placement mode of the card with <paramref name="cardKey"/>; false for an unknown key.</summary>
        public bool Choose(string cardKey)
        {
            if (State != ServiceToolState.ChooseService)
            {
                return false;
            }

            foreach (var design in ServiceBuildingCatalogue.All)
            {
                if (ServicePicker.KeyOf(design) == cardKey)
                {
                    ChooseBuilding(design);
                    return true;
                }
            }

            foreach (var type in Mogul.Simulation.Visitors.ParkingLotTypes.All)
            {
                if (cardKey == ServicePicker.KeyOf(type.Design))
                {
                    ChooseBuilding(type.Design);
                    return true;
                }
            }

            foreach (var mode in _modes)
            {
                foreach (var card in mode.Cards)
                {
                    if (card.Key == cardKey)
                    {
                        if (card.IsLocked)
                        {
                            return false; // a locked card (e.g. the ski school before a garden) starts nothing
                        }

                        HidePicker();
                        ActiveMode = mode;
                        State = ServiceToolState.PlaceOther;
                        BuildPointer.Claimed = false;
                        BuildPointer.RotateKeysClaimed = false;
                        mode.BeginPlacement(this, cardKey, _layer);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Starts placement of <paramref name="design"/> at the terrain point in the centre of the screen, forecourt downhill.</summary>
        public void ChooseBuilding(ServiceBuildingDesign design)
        {
            if (State != ServiceToolState.ChooseService)
            {
                return;
            }

            Design = design;
            HidePicker();
            StepBar = new BuildStepBar(_stepBarAsset);
            StepBar.ConfirmButton.text = PlaceText;
            StepBar.Confirmed += Place;
            StepBar.Back += Back;
            StepBar.Cancelled += End;
            var buttons = StepBar.Root.Q("step-bar-buttons");
            RotateLeftButton = RotateButton("step-bar-rotate-left", RotateLeftText, RotateLeft);
            RotateRightButton = RotateButton("step-bar-rotate-right", RotateRightText, RotateRight);
            buttons.Insert(0, RotateRightButton);
            buttons.Insert(0, RotateLeftButton);
            _layer?.Add(StepBar.Root);

            LotSize = Mogul.Simulation.Visitors.ParkingLotTypes.OrSmall(design.Id).DefaultSizeM;
            Preview = Mogul.Simulation.Visitors.ParkingLotTypes.IsLot(design.Id)
                ? ServiceBuildingPreview.CreateParkingLot(transform, _marker)
                : ServiceBuildingPreview.Create(transform, _prefabs, design.Id, _marker, Vehicles);
            if (Preview.Lot != null)
            {
                Preview.LotTypeId = design.Id;
            }

            State = ServiceToolState.PlaceBuilding;
            Checks = 0;
            _checkedCentre = new float2(float.NaN, float.NaN);
            _checkedYaw = float.NaN;
            var field = Session.Field;
            var start = ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit)
                ? hit
                : new float2(field.WidthMetres, field.DepthMetres) * 0.5f;
            YawDegrees = Normalise(math.round(DownhillYaw(start) / RotateStepDegrees) * RotateStepDegrees);
            Centre = start;
            Recheck();
            ResetPointer();
        }

        /// <summary>
        /// Back to the picker from any placement: the service building preview is removed, or the added mode is ended.
        /// Added modes call this for their Back.
        /// </summary>
        public void ReturnToPicker()
        {
            if (State != ServiceToolState.PlaceBuilding && State != ServiceToolState.PlaceOther)
            {
                return;
            }

            EndActiveMode();
            DisposePreview();
            StepBar?.Root.RemoveFromHierarchy();
            StepBar = null;
            RotateLeftButton = null;
            RotateRightButton = null;
            ShowPicker();
            ResetPointer();
        }

        private void HidePicker()
        {
            Picker?.Root.RemoveFromHierarchy();
            Picker = null;
        }

        private void EndActiveMode()
        {
            var mode = ActiveMode;
            ActiveMode = null;
            mode?.EndPlacement();
        }

        private static Button RotateButton(string name, string text, Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("step-bar__button");
            button.AddToClassList("step-bar__button--rotate");
            return button;
        }

        // --- service building placement ---------------------------------------------------------------------------

        /// <summary>Moves the preview; the spot is checked again once it moved <see cref="RecheckMetres"/> (or when forced).</summary>
        public void MoveTo(float2 centre, bool force = false)
        {
            if (State != ServiceToolState.PlaceBuilding)
            {
                return;
            }

            Centre = centre;
            if (force || !math.all(math.isfinite(_checkedCentre)) || math.distance(centre, _checkedCentre) >= RecheckMetres)
            {
                Recheck();
            }
        }

        /// <summary>Turns the preview anticlockwise seen from above by <see cref="RotateStepDegrees"/>.</summary>
        public void RotateLeft() => Rotate(-RotateStepDegrees);

        /// <summary>Turns the preview clockwise seen from above by <see cref="RotateStepDegrees"/>.</summary>
        public void RotateRight() => Rotate(RotateStepDegrees);

        public void Rotate(float degrees)
        {
            if (State != ServiceToolState.PlaceBuilding)
            {
                return;
            }

            YawDegrees = Normalise(YawDegrees + degrees);
            Recheck();
        }

        /// <summary>Builds the service building where the preview stands when the spot is valid, and ends the tool.</summary>
        public void Place()
        {
            if (State != ServiceToolState.PlaceBuilding)
            {
                return;
            }

            if (!IsChecked)
            {
                Recheck(); // build exactly what is shown
            }

            if (!Check.IsValid)
            {
                return;
            }

            if (IsPlacingLot)
            {
                var lot = new Mogul.Simulation.Visitors.BuildParkingLotCommand(Centre, YawDegrees, null, LotSize, LotType.Id).Execute(Session);
                if (!lot.Built)
                {
                    Check = lot.Placement;
                    Show();
                    return;
                }

                BuiltLot = lot.Lot;
                End();
                return;
            }

            var result = new BuildServiceBuildingCommand(Design.Id, Centre, YawDegrees).Execute(Session);
            if (!result.Built)
            {
                Check = result.Placement;
                Show();
                return;
            }

            Built = result.Building;
            End();
        }

        /// <summary>From service building placement back to the picker; the preview is removed.</summary>
        public void Back()
        {
            if (State == ServiceToolState.PlaceBuilding)
            {
                ReturnToPicker();
            }
        }

        /// <summary>Keyboard Submit: places when Place is enabled.</summary>
        public void Submit()
        {
            if (State == ServiceToolState.PlaceBuilding)
            {
                StepBar.Submit();
            }
        }

        /// <summary>Keyboard Cancel: Back during placement, End in the picker.</summary>
        public void CancelAction()
        {
            if (State == ServiceToolState.PlaceBuilding || State == ServiceToolState.PlaceOther)
            {
                ReturnToPicker();
            }
            else
            {
                End();
            }
        }

        private bool IsChecked => math.all(_checkedCentre == Centre) && _checkedYaw == YawDegrees;

        private void Recheck()
        {
            Check = IsPlacingLot ? Session.CheckParkingLot(Centre, YawDegrees, LotSize, LotType.Id) : Session.CheckServiceBuilding(Design, Centre, YawDegrees);
            _checkedCentre = Centre;
            _checkedYaw = YawDegrees;
            Checks++;
            Show();
        }

        private void Show()
        {
            var session = Session;
            Preview.LotSize = LotSize;
            Preview.Show(Check, Centre, YawDegrees, session.Field, session.Profile, session.Trees);
            StepBar.SetStep(StepTitle, true);
            if (IsPlacingLot)
            {
                ShowLot(session);
                return;
            }

            StepBar.SetFigures(ServiceIssueText.Figures(Design, Check.IsValid ? Check.Trees.Length : 0));
            StepBar.SetState(Check.IsValid, ServiceIssueText.Format(Check.Issue));
        }

        // --- helpers ----------------------------------------------------------------------------------------------

        /// <summary>A tap or click on the screen: moves the preview to the terrain there.</summary>
        public void TapScreen(Vector2 screen)
        {
            if (ScreenToMap(screen, out var map))
            {
                MoveTo(map);
            }
        }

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

        /// <summary>The yaw (degrees, clockwise from +Z) that turns the building's front (+Z, the forecourt) downhill.</summary>
        public float DownhillYaw(float2 at)
        {
            const float h = 4f;
            var field = Session.Field;
            var dx = field.AltitudeAt(at.x + h, at.y) - field.AltitudeAt(at.x - h, at.y);
            var dz = field.AltitudeAt(at.x, at.y + h) - field.AltitudeAt(at.x, at.y - h);
            return math.lengthsq(new float2(dx, dz)) < 1e-8f ? 0f : Normalise(math.degrees(math.atan2(-dx, -dz)));
        }

        private static float Normalise(float degrees)
        {
            var d = degrees % 360f;
            return d < 0f ? d + 360f : d;
        }

        private void DisposePreview()
        {
            HideLotHandles();
            if (Preview != null)
            {
                Preview.Dispose();
            }

            Preview = null;
        }

        private void Update()
        {
            if (IsActive)
            {
                ReadInput();
                PlaceLotHandles();
            }
        }

        partial void ReadInput();

        partial void ResetPointer();
    }
}
