using System;
using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services.SkiSchool;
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
    /// The ski garden and ski school placement modes of the one Services build tool (assets-ski-school design §6, §7):
    /// adds the Ski garden and Ski school cards to the service picker (the school card locked with "Place a ski garden
    /// first" while the resort has no garden) and, when one is chosen, places it as the service buildings are placed:
    /// a preview standing on the terrain exactly as it would be built (the first garden at the screen-centre terrain
    /// point with its conveyor pointing uphill), the step bar with Place, Rotate left / right (15°), Back and Cancel,
    /// mouse hover and click-to-place, touch tap and drag-to-move (taps never place), Q / E, Enter and Escape. Re-checks
    /// only when the preview moved 0.25 m or turned. One item per tool run: placing ends the tool.
    /// Runs after the tool (execution order) so the tool never sees the same Escape press that handed it back the picker.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class SkiSchoolBuildMode : MonoBehaviour, IServicePlacementMode
    {
        public const float RotateStepDegrees = ServiceBuildTool.RotateStepDegrees;
        public const float RecheckMetres = ServiceBuildTool.RecheckMetres;
        public const float TapSlopPixels = ServiceBuildTool.TapSlopPixels;
        public const float GrabRadiusPixels = ServiceBuildTool.GrabRadiusPixels;

        [SerializeField] private ServiceBuildTool _tool;
        [SerializeField] private SkiSchoolPrefabSet _prefabs;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private VisualElement _layer;
        private float2 _checkedCentre = new float2(float.NaN, float.NaN);
        private float _checkedYaw = float.NaN;
        private GameSession _watched;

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

        public SkiSchoolPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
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

        /// <summary>True while a garden or school is being placed.</summary>
        public bool IsPlacing { get; private set; }

        public SkiSchoolItemKind Kind { get; private set; }

        public SkiSchoolItem Item => Kind == SkiSchoolItemKind.SkiGarden ? SkiSchoolCatalogue.GardenItem : SkiSchoolCatalogue.SchoolItem;

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public SkiPlacementIssue Issue { get; private set; }

        public bool IsValid => Issue == SkiPlacementIssue.None;

        public int TreesRemoved { get; private set; }

        /// <summary>How many placement checks ran (re-checks only after 0.25 m or a turn).</summary>
        public int Checks { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button RotateLeftButton { get; private set; }

        public Button RotateRightButton { get; private set; }

        public SkiSchoolPreview Preview { get; private set; }

        /// <summary>The last garden or school built by this mode (null until one is).</summary>
        public BuiltSkiGarden BuiltGarden { get; private set; }

        public BuiltSkiSchool BuiltSchool { get; private set; }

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

            Watch();
        }

        private void OnDestroy()
        {
            Unwatch();
            if (IsPlacing)
            {
                EndPlacement();
            }

            if (_tool != null)
            {
                _tool.RemoveMode(this);
            }
        }

        /// <summary>Unlocks the school card of an open picker as soon as a garden is built (or a save brings one).</summary>
        private void Watch()
        {
            var session = Session;
            if (session == _watched)
            {
                return;
            }

            Unwatch();
            _watched = session;
            if (_watched != null)
            {
                _watched.SkiGardenBuilt += OnGardenBuilt;
            }
        }

        private void Unwatch()
        {
            if (_watched != null)
            {
                _watched.SkiGardenBuilt -= OnGardenBuilt;
            }

            _watched = null;
        }

        private void OnGardenBuilt(BuiltSkiGarden garden) => RefreshPicker();

        /// <summary>Brings the open picker's school card in line with the session (locked while there is no garden).</summary>
        public void RefreshPicker()
        {
            var picker = _tool != null ? _tool.Picker : null;
            if (picker != null)
            {
                picker.SetLocked(SkiSchoolIssueText.SchoolKey, HasGarden ? null : SkiSchoolIssueText.NeedsGarden);
            }
        }

        private bool HasGarden => Session != null && Session.SkiGardens.Count > 0;

        // --- IServicePlacementMode -----------------------------------------------------------------------------------

        public IEnumerable<ServiceCard> Cards
        {
            get
            {
                Watch();
                yield return SkiSchoolIssueText.GardenCard();
                yield return SkiSchoolIssueText.SchoolCard(HasGarden);
            }
        }

        public void BeginPlacement(ServiceBuildTool tool, string cardKey, VisualElement layer)
        {
            _tool = tool;
            _layer = layer;
            Kind = cardKey == SkiSchoolIssueText.SchoolKey ? SkiSchoolItemKind.SkiSchool : SkiSchoolItemKind.SkiGarden;
            IsPlacing = true;
            BuiltGarden = null;
            BuiltSchool = null;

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

            Preview = SkiSchoolPreview.Create(transform, _prefabs, Kind);
            Checks = 0;
            _checkedCentre = new float2(float.NaN, float.NaN);
            _checkedYaw = float.NaN;
            var field = Session.Field;
            var start = tool.ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit)
                ? hit
                : new float2(field.WidthMetres, field.DepthMetres) * 0.5f;
            // The garden's conveyor runs along +Z: turn it to point uphill. The school faces downhill like the service buildings.
            var downhill = tool.DownhillYaw(start);
            var yaw = Kind == SkiSchoolItemKind.SkiGarden ? downhill + 180f : downhill;
            YawDegrees = Normalise(math.round(yaw / RotateStepDegrees) * RotateStepDegrees);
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

        /// <summary>Builds the item where the preview stands when the spot is valid, then ends the tool.</summary>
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

            var session = Session;
            if (Kind == SkiSchoolItemKind.SkiGarden)
            {
                var result = new BuildSkiGardenCommand(Centre, YawDegrees).Execute(session);
                if (!result.Built)
                {
                    Recheck();
                    return;
                }

                BuiltGarden = result.Garden;
            }
            else
            {
                var result = new BuildSkiSchoolCommand(Centre, YawDegrees).Execute(session);
                if (!result.Built)
                {
                    Recheck();
                    return;
                }

                BuiltSchool = result.School;
            }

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
            if (Kind == SkiSchoolItemKind.SkiGarden)
            {
                var check = session.CheckSkiGarden(Centre, YawDegrees);
                Issue = check.Issue;
                TreesRemoved = check.IsValid && check.Trees != null ? check.Trees.Length : 0;
                Preview.ShowGarden(check, Centre, YawDegrees, session.Field, session.Profile);
            }
            else
            {
                var check = session.CheckSkiSchool(Centre, YawDegrees);
                Issue = check.Issue;
                TreesRemoved = check.IsValid && check.Trees != null ? check.Trees.Length : 0;
                Preview.ShowSchool(check, Centre, YawDegrees, session.Profile, session.Field);
            }

            _checkedCentre = Centre;
            _checkedYaw = YawDegrees;
            Checks++;
            StepBar.SetStep(Kind == SkiSchoolItemKind.SkiGarden ? SkiSchoolIssueText.GardenStep : SkiSchoolIssueText.SchoolStep, true);
            StepBar.SetFigures(SkiSchoolIssueText.Figures(Item, TreesRemoved));
            StepBar.SetState(IsValid, SkiSchoolIssueText.Format(Issue, Kind));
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

            var reach = math.length(Item.FootprintM) * 0.5f;
            var edge = camera.WorldToScreenPoint(world + camera.transform.right * reach);
            var radius = Mathf.Max(GrabRadiusPixels * UiScale, Vector2.Distance(centre, edge));
            return Vector2.Distance(centre, screen) <= radius;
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
