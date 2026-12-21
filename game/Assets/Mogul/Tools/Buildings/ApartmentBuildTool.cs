using System;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Session;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Buildings
{
    public enum ApartmentToolState
    {
        Idle,
        ChooseDesign,
        Place,
    }

    /// <summary>
    /// The accommodation build tool (game-play-build-appartments, spec apartment-build-tool; hotels since
    /// game-play-hotel-build-tool, in ApartmentBuildTool.Hotel.cs; lodging since
    /// game-play-chalets-guesthouses-hostels design §3): choose one of the 8 apartment or 9 lodging designs,
    /// move and rotate a preview over the terrain while the spot is checked, and place it or cancel. It is the
    /// build menu's Accommodation tool. The preview never touches the session; only <see cref="Place"/> builds, through
    /// <see cref="BuildAccommodationCommand"/>. Pointer and keyboard input (ApartmentBuildTool.Input.cs) end in the
    /// public methods below, which the tests drive directly.
    /// </summary>
    public sealed partial class ApartmentBuildTool : MonoBehaviour, IBuildTool
    {
        public const string Label = "Apartments";
        public const string StepTitle = "Place the apartment";
        public const string PlaceText = "Place";
        public const string RotateLeftText = "Rotate left";
        public const string RotateRightText = "Rotate right";

        /// <summary>One press of Rotate turns the preview this far (degrees).</summary>
        public const float RotateStepDegrees = 15f;

        /// <summary>The spot is checked again once the preview moved this far (design §5).</summary>
        public const float RecheckMetres = 0.25f;

        [SerializeField] private VisualTreeAsset _pickerAsset;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private ApartmentPrefabSet _prefabs;
        [SerializeField] private Mogul.Presentation.Buildings.Lodging.LodgingPrefabSet _lodgingPrefabs;
        [SerializeField] private Mogul.Presentation.Buildings.Hotels.HotelKitSet _hotelKit;
        [Tooltip("Unlit colour material for the rings on trees the build removes.")]
        [SerializeField] private Material _marker;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private VisualElement _layer;
        private float2 _checkedCentre = new float2(float.NaN, float.NaN);
        private float _checkedYaw = float.NaN;

        public bool IsActive => State != ApartmentToolState.Idle;

        public event Action Ended;

        public ApartmentToolState State { get; private set; }

        /// <summary>The chosen design: an apartment, chalet, guesthouse or hostel.</summary>
        public AccommodationDesign Design { get; private set; }

        /// <summary>Map position (x, z) of the preview's footprint centre.</summary>
        public float2 Centre { get; private set; }

        /// <summary>The preview's yaw, clockwise from above, in [0, 360).</summary>
        public float YawDegrees { get; private set; }

        /// <summary>The check for the current centre and yaw.</summary>
        public ApartmentPlacementResult Check { get; private set; }

        /// <summary>The price of the checked spot shown in the step bar (null when the spot is invalid); passed on Place.</summary>
        public Mogul.Simulation.Economy.Quote Quote { get; private set; }

        /// <summary>What the last Place's build did (built, or refused with the reason).</summary>
        public BuildAccommodationResult? LastResult { get; private set; }

        /// <summary>How many times the spot was checked since the design was chosen (for the debounce).</summary>
        public int Checks { get; private set; }

        public ApartmentDesignPicker Picker { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button RotateLeftButton { get; private set; }

        public Button RotateRightButton { get; private set; }

        public ApartmentPreview Preview { get; private set; }

        /// <summary>The apartment the last Place built, if any.</summary>
        public BuiltApartment Built { get; private set; }

        /// <summary>The chalet, guesthouse or hostel the last Place built, if any.</summary>
        public BuiltLodging BuiltLodging { get; private set; }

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

        public ApartmentPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public Mogul.Presentation.Buildings.Lodging.LodgingPrefabSet LodgingPrefabs
        {
            get => _lodgingPrefabs;
            set => _lodgingPrefabs = value;
        }

        /// <summary>The hotel kit the hotel preview is assembled from (game-play-hotel-build-tool design D5).</summary>
        public Mogul.Presentation.Buildings.Hotels.HotelKitSet HotelKit
        {
            get => _hotelKit;
            set => _hotelKit = value;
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

        /// <summary>A session to use instead of the runner's (edit-mode tests).</summary>
        public GameSession SessionOverride { get; set; }

        private GameSession Session => SessionOverride ?? (_runner != null ? _runner.EnsureSession() : null);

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
        }

        /// <summary>
        /// Apartments are the build menu's Accommodation tool: the HUD build row has the categories Slopes, Lifts and
        /// Accommodation (game-player-hud), so the "Apartments after Lifts" order of the spec is the category order.
        /// </summary>
        private void Register(BuildToolRegistry registry) => registry.Register(BuildCategory.Accommodation, this);

        private void OnDestroy()
        {
            BuildToolRegistry.Ready -= Register;
            StopListeningForInventions();
            DisposePreview();
            if (IsActive)
            {
                BuildPointer.Claimed = false;
                BuildPointer.RotateKeysClaimed = false;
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
            Built = null;
            BuiltLodging = null;
            ShowPicker();
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            DisposePreview();
            StopListeningForInventions();
            Picker?.Root.RemoveFromHierarchy();
            StepBar?.Root.RemoveFromHierarchy();
            Picker = null;
            StepBar = null;
            RotateLeftButton = null;
            RotateRightButton = null;
            ClearLayoutControls();
            State = ApartmentToolState.Idle;
            ResetPointer();
            Ended?.Invoke();
        }

        private void ShowPicker()
        {
            State = ApartmentToolState.ChooseDesign;
            var pricing = Session;
            Picker = new ApartmentDesignPicker(_pickerAsset, AccommodationDesign.All,
                pricing != null ? new Mogul.Simulation.Economy.BuildCardPrices(pricing.Prices) : null);
            Picker.Chosen += ChooseDesign;
            Picker.Cancelled += End;
            Picker.OpenResearchRequested += OpenResearch;
            var session = Session;
            ApplyLocks();
            if (session != null)
            {
                StopListeningForInventions();
                _research = session.Research;
                _research.InventedProject += OnInvented;
            }

            Mogul.UI.Build.BuildCardBalance.Watch(Picker.Root, session?.Ledger, Picker.ApplyBalance);
            _layer?.Add(Picker.Root);
            Picker.Focus();
        }

        private Mogul.Simulation.Research.ResearchSystem _research;

        /// <summary>
        /// Locks the cards whose research is not invented (the Luxurious apartments, the hotels: game-research-tree) and
        /// clears the others' locks, so an invention while the choice is open unlocks its cards in place.
        /// </summary>
        private void ApplyLocks()
        {
            var session = Session;
            if (session == null || Picker == null)
            {
                return;
            }

            foreach (var design in AccommodationDesign.All)
            {
                var project = session.Research.LockingProject(design.Id);
                if (project != null)
                {
                    Picker.SetLocked(design, project.Name);
                }
                else
                {
                    Picker.SetUnlocked(design);
                }
            }
        }

        private void OnInvented(Mogul.Simulation.Research.ResearchProject project) => ApplyLocks();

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

        /// <summary>Starts placement of <paramref name="design"/> at the terrain point in the centre of the screen, facing downhill.</summary>
        public void ChooseDesign(AccommodationDesign design)
        {
            if (State != ApartmentToolState.ChooseDesign || (Session != null && !Session.IsUnlocked(design.Id)))
            {
                return;
            }

            Design = design;
            Picker.Root.RemoveFromHierarchy();
            Picker = null;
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

            if (design.IsHotel)
            {
                // The smallest layout first: Straight, no sections (hotel-build-tool "Hotel preview starts small").
                Layout = design.SmallestHotelLayout;
                HotelCheck = default;
                Preview = ApartmentPreview.CreateHotel(transform, _hotelKit, Layout, _marker);
                AddLayoutControls();
            }
            else
            {
                Preview = design.IsApartment
                    ? ApartmentPreview.Create(transform, _prefabs, design.Id, _marker)
                    : ApartmentPreview.CreateLodging(transform, _lodgingPrefabs, design.Id, _marker);
            }

            State = ApartmentToolState.Place;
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

        private static Button RotateButton(string name, string text, Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("step-bar__button");
            button.AddToClassList("step-bar__button--rotate");
            return button;
        }

        // --- placement --------------------------------------------------------------------------------------------

        /// <summary>Moves the preview; the spot is checked again once it moved <see cref="RecheckMetres"/> (or when forced).</summary>
        public void MoveTo(float2 centre, bool force = false)
        {
            if (State != ApartmentToolState.Place)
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
            if (State != ApartmentToolState.Place)
            {
                return;
            }

            YawDegrees = Normalise(YawDegrees + degrees);
            Recheck();
        }

        /// <summary>Builds the apartment where the preview stands when the spot is valid, and ends the tool.</summary>
        public void Place()
        {
            if (State != ApartmentToolState.Place)
            {
                return;
            }

            if (!IsChecked)
            {
                Recheck(); // build exactly what is shown
            }

            if (!SpotIsValid)
            {
                return;
            }

            if (Quote == null || !Session.CanAfford(Quote).IsOk)
            {
                Show(); // the balance changed since the preview: show why Place is disabled
                return;
            }

            if (Design.IsHotel)
            {
                // The layout, entrance and rotation as previewed (hotel-build-tool "Placing builds the hotel").
                var hotel = new BuildHotelCommand(Layout, Centre, YawDegrees, Quote).Execute(Session);
                LastHotelResult = hotel;
                if (!hotel.Built)
                {
                    HotelCheck = hotel.Placement;
                    Show();
                    return;
                }

                BuiltHotel = hotel.Hotel;
                End();
                return;
            }

            var result = new BuildAccommodationCommand(Design, Centre, YawDegrees, Quote).Execute(Session);
            LastResult = result;
            if (!result.Built)
            {
                Check = result.Placement;
                Show();
                return;
            }

            Built = result.Apartment;
            BuiltLodging = result.Lodging;
            End();
        }

        /// <summary>From placement back to the design choice; the preview is removed.</summary>
        public void Back()
        {
            if (State != ApartmentToolState.Place)
            {
                return;
            }

            DisposePreview();
            StepBar.Root.RemoveFromHierarchy();
            StepBar = null;
            RotateLeftButton = null;
            RotateRightButton = null;
            ClearLayoutControls();
            ShowPicker();
            ResetPointer();
        }

        /// <summary>Keyboard Submit: places when Place is enabled.</summary>
        public void Submit()
        {
            if (State == ApartmentToolState.Place)
            {
                StepBar.Submit();
            }
        }

        /// <summary>Keyboard Cancel: Back during placement, End in the design choice.</summary>
        public void CancelAction()
        {
            if (State == ApartmentToolState.Place)
            {
                Back();
            }
            else
            {
                End();
            }
        }

        private bool IsChecked => math.all(_checkedCentre == Centre) && _checkedYaw == YawDegrees && (!Design.IsHotel || _checkedLayout.Equals(Layout));

        /// <summary>Whether the checked spot is valid, for the chosen design's own check (accommodation or hotel).</summary>
        public bool SpotIsValid => Design.IsHotel ? HotelCheck.IsValid : Check.IsValid;

        private void Recheck()
        {
            if (Design.IsHotel)
            {
                HotelCheck = Session.CheckHotel(Layout, Centre, YawDegrees);
                _checkedLayout = Layout;
            }
            else
            {
                Check = Session.CheckAccommodation(Design, Centre, YawDegrees);
            }

            _checkedCentre = Centre;
            _checkedYaw = YawDegrees;
            Checks++;
            Show();
        }

        private void Show()
        {
            var session = Session;
            if (Design.IsHotel)
            {
                ShowHotel(session);
                return;
            }

            Preview.Show(Check, Centre, YawDegrees, session.Field, session.Profile, session.Trees);
            StepBar.SetStep(ApartmentIssueText.StepTitleFor(Design), true);
            StepBar.SetFigures(ApartmentIssueText.Figures(Design, Check.IsValid ? Check.Trees.Length : 0));
            StepBar.SetState(Check.IsValid, ApartmentIssueText.Format(Check.Issue, Design));
            Quote = Check.IsValid ? session.QuoteAccommodation(Design, Check) : null;
            StepBar.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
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

        /// <summary>The yaw (degrees, clockwise from +Z) that turns the apartment's front (+Z) downhill.</summary>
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
            }
        }

        partial void ReadInput();

        partial void ResetPointer();
    }
}
