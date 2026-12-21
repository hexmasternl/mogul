using System;
using System.Collections.Generic;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Presentation.Session;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.UI.Build;
using Mogul.UI.Build.FoodAndDrink;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.FoodAndDrink
{
    public enum VenueToolState
    {
        Idle,

        /// <summary>The Food &amp; drink picker is showing.</summary>
        ChooseVenue,

        /// <summary>A venue preview is being moved and rotated.</summary>
        PlaceVenue,
    }

    /// <summary>
    /// The Food &amp; drink build tool (game-play-food-drink-catalogue-expansion design §8, tasks 3.2 and 3.3), the build
    /// menu's Food &amp; drink option, on the service tool pattern: the <see cref="VenuePicker"/> with its Restaurants,
    /// Bars &amp; clubs and Mountain tabs, then the placement of the chosen design: a preview standing on its plinth or poles,
    /// moved by mouse or touch drag and turned with Rotate left / right, with the reason and the price in the step bar,
    /// rings on the trees it removes and, for a slopeside design, its party slopes highlighted. Place / Back / Cancel, and
    /// Enter / Q / E / Escape (VenueBuildTool.Input.cs). The preview never touches the session; only <see cref="Place"/>
    /// builds, through <see cref="BuildVenueCommand"/>.
    /// </summary>
    public sealed partial class VenueBuildTool : MonoBehaviour, IBuildTool
    {
        public const string PlaceText = "Place";
        public const string RotateLeftText = "Rotate left";
        public const string RotateRightText = "Rotate right";

        /// <summary>One press of Rotate turns the preview this far (degrees).</summary>
        public const float RotateStepDegrees = 15f;

        /// <summary>The spot is checked again once the preview moved this far.</summary>
        public const float RecheckMetres = 0.25f;

        [SerializeField] private VisualTreeAsset _pickerAsset;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private VenuePrefabSet _prefabs;
        [Tooltip("Unlit colour material for the tree rings and the party slope lines.")]
        [SerializeField] private Material _marker;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private VisualElement _layer;
        private float2 _checkedCentre = new float2(float.NaN, float.NaN);
        private float _checkedYaw = float.NaN;
        private List<Slope> _partySlopes;

        public bool IsActive => State != VenueToolState.Idle;

        public event Action Ended;

        public VenueToolState State { get; private set; }

        /// <summary>The design being placed (meaningful in <see cref="VenueToolState.PlaceVenue"/>).</summary>
        public VenueDesign Design { get; private set; }

        /// <summary>Map position (x, z) of the preview's footprint centre.</summary>
        public float2 Centre { get; private set; }

        /// <summary>The preview's yaw, clockwise from above, in [0, 360).</summary>
        public float YawDegrees { get; private set; }

        /// <summary>The check for the current centre and yaw.</summary>
        public VenuePlacementResult Check { get; private set; }

        public bool IsValid => Check.IsValid;

        /// <summary>The price of the venue shown (building and clearing); null while the spot is invalid.</summary>
        public Quote Quote { get; private set; }

        /// <summary>How many times the spot was checked since the design was chosen (for the debounce).</summary>
        public int Checks { get; private set; }

        /// <summary>The party slopes of the spot shown (slopeside designs; empty otherwise).</summary>
        public IReadOnlyList<Slope> PartySlopes => (IReadOnlyList<Slope>)_partySlopes ?? Array.Empty<Slope>();

        public VenuePicker Picker { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button RotateLeftButton { get; private set; }

        public Button RotateRightButton { get; private set; }

        public VenuePreview Preview { get; private set; }

        /// <summary>The venue the last Place built, if any.</summary>
        public BuiltVenue Built { get; private set; }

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

        public VenuePrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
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

            if (BuildToolRegistry.Current != null)
            {
                Register(BuildToolRegistry.Current);
            }

            BuildToolRegistry.Ready += Register;
        }

        private void Register(BuildToolRegistry registry) => registry.Register(BuildCategory.FoodAndDrink, this);

        private void OnDestroy()
        {
            BuildToolRegistry.Ready -= Register;
            if (IsActive)
            {
                BuildPointer.Claimed = false;
                BuildPointer.RotateKeysClaimed = false;
            }

            DisposePreview();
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
            ShowPicker();
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            EndPlacement();
            Picker?.Root.RemoveFromHierarchy();
            Picker = null;
            State = VenueToolState.Idle;
            ResetPointer();
            BuildPointer.RotateKeysClaimed = false;
            Ended?.Invoke();
        }

        private void ShowPicker()
        {
            State = VenueToolState.ChooseVenue;
            var session = Session;
            var group = Picker?.Group ?? VenueBuildGroup.Restaurants;
            Picker = new VenuePicker(_pickerAsset, session != null ? new BuildCardPrices(session.Prices) : null,
                session != null ? (Func<string, string>)(id => session.Research.LockingProject(id)?.Name) : null);
            Picker.ShowGroup(group);
            Picker.Chosen += id => Choose(id);
            Picker.Cancelled += End;
            Picker.OpenResearchRequested += OpenResearch;
            BuildCardBalance.Watch(Picker.Root, session?.Ledger, Picker.ApplyBalance);
            _layer?.Add(Picker.Root);
            Picker.Focus();
        }

        /// <summary>Open Research on a locked card: the tool ends (as Cancel) and the Research panel opens.</summary>
        private void OpenResearch()
        {
            End();
            Mogul.UI.Hud.ResearchLinks.OpenResearch?.Invoke();
        }

        /// <summary>
        /// Starts placing <paramref name="designId"/>; false (and nothing changes) while the picker is not showing, for an
        /// unknown or legacy design, or for one that needs research.
        /// </summary>
        public bool Choose(string designId)
        {
            if (State != VenueToolState.ChooseVenue || !VenueCatalogue.TryGet(designId, out var design) || !design.IsBuildable)
            {
                return false;
            }

            var session = Session;
            if (session != null && !session.IsUnlocked(designId))
            {
                return false;
            }

            Picker?.Root.RemoveFromHierarchy();
            BeginPlacement(design);
            return true;
        }

        /// <summary>Back to the picker (Back button, Escape while placing), on the tab that was showing.</summary>
        public void ReturnToPicker()
        {
            if (State != VenueToolState.PlaceVenue)
            {
                return;
            }

            EndPlacement();
            ShowPicker();
            ResetPointer();
        }

        // --- placement --------------------------------------------------------------------------------------------

        private void BeginPlacement(in VenueDesign design)
        {
            State = VenueToolState.PlaceVenue;
            Design = design;
            StepBar = new BuildStepBar(_stepBarAsset);
            StepBar.ConfirmButton.text = PlaceText;
            StepBar.Confirmed += Place;
            StepBar.Back += ReturnToPicker;
            StepBar.Cancelled += End;
            var buttons = StepBar.Root.Q("step-bar-buttons");
            RotateLeftButton = RotateButton("step-bar-rotate-left", RotateLeftText, RotateLeft);
            RotateRightButton = RotateButton("step-bar-rotate-right", RotateRightText, RotateRight);
            buttons.Insert(0, RotateRightButton);
            buttons.Insert(0, RotateLeftButton);
            _layer?.Add(StepBar.Root);

            Preview = VenuePreview.Create(transform, design.Id, _marker, _prefabs);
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

        private void EndPlacement()
        {
            StepBar?.Root.RemoveFromHierarchy();
            StepBar = null;
            RotateLeftButton = null;
            RotateRightButton = null;
            DisposePreview();
            Quote = null;
            _partySlopes = null;
        }

        public void MoveTo(float2 centre, bool force = false)
        {
            if (State != VenueToolState.PlaceVenue)
            {
                return;
            }

            Centre = centre;
            if (force || !math.all(math.isfinite(_checkedCentre)) || math.distance(centre, _checkedCentre) >= RecheckMetres)
            {
                Recheck();
            }
        }

        public void RotateLeft() => Rotate(-RotateStepDegrees);

        public void RotateRight() => Rotate(RotateStepDegrees);

        public void Rotate(float degrees)
        {
            if (State != VenueToolState.PlaceVenue)
            {
                return;
            }

            YawDegrees = Normalise(YawDegrees + degrees);
            Recheck();
        }

        /// <summary>Builds the venue where the preview stands when the spot is valid and affordable, then ends the tool.</summary>
        public void Place()
        {
            if (State != VenueToolState.PlaceVenue)
            {
                return;
            }

            if (!(math.all(_checkedCentre == Centre) && _checkedYaw == YawDegrees))
            {
                Recheck(); // build exactly what is shown
            }

            if (!IsValid || (StepBar != null && !StepBar.IsValid))
            {
                return;
            }

            var result = new BuildVenueCommand(Design.Id, Centre, YawDegrees, Quote).Execute(Session);
            if (!result.Built)
            {
                Recheck();
                return;
            }

            Built = result.Venue;
            End();
        }

        private void Recheck()
        {
            var session = Session;
            Check = session.CheckVenue(Design, Centre, YawDegrees);
            Quote = Check.IsValid ? session.QuoteVenue(Design.Id, Check) : null;
            _partySlopes = Design.PlacementClass == VenuePlacementClass.Slopeside && Check.Issue != VenuePlacementIssue.OutsideMap
                ? session.PartySlopes.For(Design, Centre, YawDegrees)
                : null;
            _checkedCentre = Centre;
            _checkedYaw = YawDegrees;
            Checks++;
            Preview.Show(Check, Centre, YawDegrees, session.Field, session.Profile, session.Trees, _partySlopes);
            var trees = Check.IsValid && Check.Trees != null ? Check.Trees.Length : 0;
            var slopes = Design.PlacementClass == VenuePlacementClass.Slopeside ? PartySlopes.Count : -1;
            StepBar.SetStep(VenueIssueText.StepTitle, true);
            StepBar.SetFigures(VenueIssueText.Figures(Design, trees, slopes));
            StepBar.SetState(Check.IsValid, VenueIssueText.Format(Check.Issue));
            StepBar.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
        }

        private void DisposePreview()
        {
            if (Preview != null)
            {
                Preview.Dispose();
            }

            Preview = null;
        }

        /// <summary>The terrain point under <paramref name="screen"/>, if any.</summary>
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

        /// <summary>The yaw (degrees, clockwise from +Z) that turns the venue's front (+Z, the terrace) downhill.</summary>
        public float DownhillYaw(float2 at)
        {
            const float h = 4f;
            var field = Session.Field;
            var dx = field.AltitudeAt(at.x + h, at.y) - field.AltitudeAt(at.x - h, at.y);
            var dz = field.AltitudeAt(at.x, at.y + h) - field.AltitudeAt(at.x, at.y - h);
            return math.lengthsq(new float2(dx, dz)) < 1e-8f ? 0f : Normalise(math.degrees(math.atan2(-dx, -dz)));
        }

        private static Button RotateButton(string name, string text, Action action)
        {
            var button = new Button(action) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("step-bar__button");
            button.AddToClassList("step-bar__button--rotate");
            return button;
        }

        private static float Normalise(float degrees)
        {
            var d = degrees % 360f;
            return d < 0f ? d + 360f : d;
        }
    }
}
