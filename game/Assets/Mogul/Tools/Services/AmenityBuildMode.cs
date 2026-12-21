using System;
using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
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
    /// <summary>
    /// The amenity placement mode of the one Services build tool (game-play-guest-amenities task 3.1, 7.2): adds the
    /// three amenity cards (Lift pass office, Locker room, Toilet block) after the retail cards and, when one is chosen,
    /// places it as the service buildings are placed, with the coverage view of the previewed kind (the preview's ring
    /// included) while placing: a preview standing on
    /// the terrain exactly as it would be built (first at the screen-centre terrain point, front downhill), tree rings,
    /// the step bar with the price and affordability line, Place, Rotate left / right (15°), Back and Cancel, mouse
    /// hover and click-to-place, touch tap and drag-to-move (taps never place), Q / E, Enter and Escape. Re-checks only
    /// when the preview moved 0.25 m or turned. One building per tool run: placing ends the tool.
    /// Runs after the tool (execution order) so the tool never sees the same Escape press that handed it back the picker,
    /// and after the retail mode (102 &gt; 101) so its Start adds the amenity cards after the retail cards.
    /// </summary>
    [DefaultExecutionOrder(102)]
    public sealed class AmenityBuildMode : MonoBehaviour, IServicePlacementMode
    {
        public const float RotateStepDegrees = ServiceBuildTool.RotateStepDegrees;
        public const float RecheckMetres = ServiceBuildTool.RecheckMetres;
        public const float TapSlopPixels = ServiceBuildTool.TapSlopPixels;
        public const float GrabRadiusPixels = ServiceBuildTool.GrabRadiusPixels;

        [SerializeField] private ServiceBuildTool _tool;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private VisualElement _layer;
        private float2 _checkedCentre = new float2(float.NaN, float.NaN);
        private float _checkedYaw = float.NaN;

        private bool _pressing;
        private bool _pressOverUi;
        private bool _pressTouch;
        private bool _dragging;
        private bool _grabbed;
        private Vector2 _pressStart;
        private Vector2 _lastHover = new Vector2(float.NaN, float.NaN);

        public ServiceBuildTool Tool
        {
            get => _tool;
            set => _tool = value;
        }

        public VisualTreeAsset StepBarAsset
        {
            get => _stepBarAsset;
            set => _stepBarAsset = value;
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

        /// <summary>True while an amenity is being placed.</summary>
        public bool IsPlacing { get; private set; }

        public AmenityDesign Design { get; private set; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public ServiceBuildingPlacementResult Check { get; private set; }

        public ServicePlacementIssue Issue => Check.Issue;

        public bool IsValid => Check.IsValid;

        /// <summary>The price of the building shown (design cost and trees); null while the spot is invalid.</summary>
        public Quote Quote { get; private set; }

        /// <summary>How many placement checks ran (re-checks only after 0.25 m or a turn).</summary>
        public int Checks { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button RotateLeftButton { get; private set; }

        public Button RotateRightButton { get; private set; }

        public AmenityPreview Preview { get; private set; }

        /// <summary>The coverage view shown while placing (game-play-guest-amenities task 7.2).</summary>
        public Mogul.Presentation.Buildings.Services.AmenityCoverageView Coverage { get; private set; }

        /// <summary>The last amenity built by this mode (null until one is).</summary>
        public BuiltAmenity Built { get; private set; }

        private GameSession Session => _runner != null ? _runner.EnsureSession() : null;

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

            if (_tool != null)
            {
                _tool.AddMode(this);
            }
        }

        private void OnDestroy()
        {
            if (IsPlacing)
            {
                EndPlacement();
            }

            if (_tool != null)
            {
                _tool.RemoveMode(this);
            }
        }

        // --- IServicePlacementMode -----------------------------------------------------------------------------------

        /// <summary>The three amenity cards in catalogue order, each with its build price without trees.</summary>
        public IEnumerable<ServiceCard> Cards
        {
            get
            {
                var session = Session;
                foreach (var design in AmenityCatalogue.All)
                {
                    var price = session != null ? session.Costs.QuoteBuilding(design.Id, 0).TotalTaler : 0L;
                    yield return AmenityIssueText.Card(design, price);
                }
            }
        }

        /// <summary>The design of an amenity card key; false for another key.</summary>
        public static bool TryDesignOf(string cardKey, out AmenityDesign design)
        {
            foreach (var d in AmenityCatalogue.All)
            {
                if (AmenityIssueText.KeyOf(d) == cardKey)
                {
                    design = d;
                    return true;
                }
            }

            design = default;
            return false;
        }

        public void BeginPlacement(ServiceBuildTool tool, string cardKey, VisualElement layer)
        {
            if (!TryDesignOf(cardKey, out var design))
            {
                throw new ArgumentException($"'{cardKey}' is not an amenity card.", nameof(cardKey));
            }

            _tool = tool;
            _layer = layer;
            Design = design;
            IsPlacing = true;
            Built = null;

            StepBar = new BuildStepBar(_stepBarAsset);
            StepBar.ConfirmButton.text = ServiceBuildTool.PlaceText;
            StepBar.Confirmed += Place;
            StepBar.Back += Back;
            StepBar.Cancelled += Cancel;
            var buttons = StepBar.Root.Q("step-bar-buttons");
            RotateLeftButton = RotateButton("step-bar-rotate-left", ServiceBuildTool.RotateLeftText, RotateLeft);
            RotateRightButton = RotateButton("step-bar-rotate-right", ServiceBuildTool.RotateRightText, RotateRight);
            buttons.Insert(0, RotateRightButton);
            buttons.Insert(0, RotateLeftButton);
            _layer?.Add(StepBar.Root);

            Preview = AmenityPreview.Create(transform, design.Id, tool.Marker, TryGetComponent<Mogul.Presentation.Buildings.Services.AmenityPresenter>(out var presenter) ? presenter.Prefabs : null);
            Coverage = new Mogul.Presentation.Buildings.Services.AmenityCoverageView(transform);
            Checks = 0;
            _checkedCentre = new float2(float.NaN, float.NaN);
            _checkedYaw = float.NaN;
            var field = Session.Field;
            var start = tool.ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit)
                ? hit
                : new float2(field.WidthMetres, field.DepthMetres) * 0.5f;
            YawDegrees = Normalise(math.round(tool.DownhillYaw(start) / RotateStepDegrees) * RotateStepDegrees);
            Centre = start;
            Recheck();
            ResetPointer();
        }

        public void EndPlacement()
        {
            if (!IsPlacing)
            {
                return;
            }

            IsPlacing = false;
            StepBar?.Root.RemoveFromHierarchy();
            StepBar = null;
            RotateLeftButton = null;
            RotateRightButton = null;
            if (Preview != null)
            {
                Preview.Dispose();
            }

            Preview = null;
            Coverage?.Hide();
            Coverage = null;
            Quote = null;
            _pressing = false;
            _dragging = false;
            _grabbed = false;
            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = false;
        }

        // --- placement ----------------------------------------------------------------------------------------------

        public void MoveTo(float2 centre, bool force = false)
        {
            if (!IsPlacing)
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
            if (!IsPlacing)
            {
                return;
            }

            YawDegrees = Normalise(YawDegrees + degrees);
            Recheck();
        }

        /// <summary>Builds the building where the preview stands when the spot is valid and affordable, then ends the tool.</summary>
        public void Place()
        {
            if (!IsPlacing)
            {
                return;
            }

            if (!(math.all(_checkedCentre == Centre) && _checkedYaw == YawDegrees))
            {
                Recheck(); // build exactly what is shown
            }

            if (!IsValid)
            {
                return;
            }

            var result = new BuildAmenityCommand(Design.Id, Centre, YawDegrees, Quote).Execute(Session);
            if (!result.Built)
            {
                Recheck();
                return;
            }

            Built = result.Amenity;
            _tool.End();
        }

        /// <summary>Back to the picker (Back button, Escape).</summary>
        public void Back()
        {
            if (IsPlacing)
            {
                _tool.ReturnToPicker();
            }
        }

        /// <summary>Ends the tool without building (Cancel button).</summary>
        public void Cancel()
        {
            if (IsPlacing)
            {
                _tool.End();
            }
        }

        private void Recheck()
        {
            var session = Session;
            Check = session.CheckAmenity(Design, Centre, YawDegrees);
            Quote = Check.IsValid ? session.QuoteAmenity(Design.Id, Check) : null;
            _checkedCentre = Centre;
            _checkedYaw = YawDegrees;
            Checks++;
            Preview.Show(Check, Centre, YawDegrees, session.Field, session.Profile, session.Trees);
            Coverage?.Show(session, Design.Kind, Centre);
            StepBar.SetStep(AmenityIssueText.Step(Design), true);
            StepBar.SetFigures(AmenityIssueText.FiguresLine(Design, Check.IsValid && Check.Trees != null ? Check.Trees.Length : 0));
            StepBar.SetState(Check.IsValid, ServiceIssueText.Format(Check.Issue));
            StepBar.SetPrice(Quote, Quote != null ? session.CanAfford(Quote) : default);
        }

        // --- input --------------------------------------------------------------------------------------------------

        private void Update()
        {
            if (!IsPlacing)
            {
                return;
            }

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
            _dragging = false;
            _grabbed = false;
            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = IsPlacing;
            var pointer = Pointer.current;
            _lastHover = pointer != null ? pointer.position.ReadValue() : new Vector2(float.NaN, float.NaN);
        }

        public void TapScreen(Vector2 screen)
        {
            if (_tool != null && _tool.ScreenToMap(screen, out var map))
            {
                MoveTo(map);
            }
        }

        /// <summary>A mouse click on the terrain: moves the preview there and places when the spot is valid.</summary>
        public void ClickScreen(Vector2 screen)
        {
            if (!IsPlacing || _tool == null || !_tool.ScreenToMap(screen, out var map))
            {
                return;
            }

            MoveTo(map, true);
            if (IsValid)
            {
                Place();
            }
        }

        public bool IsOnPreview(Vector2 screen)
        {
            var camera = Camera;
            if (camera == null || !IsPlacing)
            {
                return false;
            }

            var world = new Vector3(Centre.x, Session.Profile.ToWorldY(Session.Field.AltitudeAt(Centre.x, Centre.y)) + 1f, Centre.y);
            var centre = camera.WorldToScreenPoint(world);
            if (centre.z <= 0f)
            {
                return false;
            }

            var reach = math.length(Design.FootprintM) * 0.5f;
            var edge = camera.WorldToScreenPoint(world + camera.transform.right * reach);
            var radius = Mathf.Max(GrabRadiusPixels * UiScale, Vector2.Distance(centre, edge));
            return Vector2.Distance(centre, screen) <= radius;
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

            if (keyboard.qKey.wasPressedThisFrame)
            {
                RotateLeft();
            }

            if (keyboard.eKey.wasPressedThisFrame)
            {
                RotateRight();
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
            var pointer = ActivePointer();
            if (pointer == null)
            {
                return;
            }

            var position = pointer.position.ReadValue();
            var touch = pointer is Touchscreen;
            if (pointer.press.wasPressedThisFrame)
            {
                _pressing = true;
                _dragging = false;
                _pressStart = position;
                _pressTouch = touch;
                _pressOverUi = IsOverUi(position);
                _grabbed = touch && !_pressOverUi && IsOnPreview(position);
                BuildPointer.Claimed = _grabbed;
            }

            if (!_pressing)
            {
                if (!touch && position != _lastHover)
                {
                    _lastHover = position;
                    if (!IsOverUi(position))
                    {
                        TapScreen(position);
                    }
                }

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
                    TapScreen(position);
                }
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                var tap = !_pressOverUi && !_dragging;
                var wasTouch = _pressTouch;
                _pressing = false;
                _grabbed = false;
                _dragging = false;
                _lastHover = position;
                BuildPointer.Claimed = false;
                if (tap)
                {
                    if (wasTouch)
                    {
                        TapScreen(position);
                    }
                    else
                    {
                        ClickScreen(position);
                    }
                }
            }
        }

        private Pointer ActivePointer()
        {
            var screen = Touchscreen.current;
            if (screen != null && (screen.press.isPressed || screen.press.wasPressedThisFrame || screen.press.wasReleasedThisFrame
                                   || (_pressing && _pressTouch)))
            {
                return screen;
            }

            return Pointer.current;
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
