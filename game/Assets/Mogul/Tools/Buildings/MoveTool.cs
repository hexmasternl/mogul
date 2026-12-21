using System;
using Mogul.Presentation.Demolition;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using Mogul.UI.Build.Services;
using Mogul.UI.Details;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Mogul.Tools.Buildings
{
    /// <summary>
    /// The move preview of a built building or parking lot (building-relocation spec, game-play-demolish-move-structures
    /// design §8): a ghost of the building's own view at the new spot, the build tool's validity and reason (through
    /// <see cref="GameSession.QuoteMove"/>, which runs that tool's rules with the building's own footprint ignored), the move
    /// price in the step bar, on-screen rotate buttons and an explicit Confirm / Cancel. Mouse: the ghost follows the
    /// cursor. Touch: a tap moves it, a drag that starts on it moves it. Keyboard: Q / E rotate, Enter confirms, Escape
    /// cancels. Nothing changes until Confirm; Cancel leaves the building where it was.
    /// </summary>
    public sealed class MoveTool : MonoBehaviour, IBuildTool
    {
        public const string RotateLeftText = "Rotate left";
        public const string RotateRightText = "Rotate right";
        public const float RotateStepDegrees = 15f;
        public const float TapSlopPixels = 10f;
        public const float GrabRadiusPixels = 44f;

        /// <summary>Where the build step bar's layout is (the runtime finds it on a build tool in the scene).</summary>
        public const string StepBarPath = "Assets/Mogul/UI/Build/BuildStepBar.uxml";

        private VisualElement _layer;
        private GameObject _ghost;
        private GameObject _view;
        private Vector3 _viewPosition;
        private Quaternion _viewRotation;
        private float2 _fromCentre;
        private float _fromYaw;
        private float _fromFloor;
        private bool _pressing;
        private bool _dragging;
        private bool _grabbed;
        private bool _pressTouch;
        private bool _pressOverUi;
        private Vector2 _pressStart;
        private Vector2 _lastHover = new Vector2(float.NaN, float.NaN);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook() => StructureActions.MoveStarter = StartFor;

        /// <summary>Starts moving <paramref name="structure"/> through the game's build tool registry; false when it cannot start.</summary>
        public static bool StartFor(StructureRef structure)
        {
            var registry = BuildToolRegistry.Current;
            var runner = FindFirstObjectByType<SimulationRunner>();
            var session = runner != null ? runner.EnsureSession() : null;
            if (registry == null || session == null || !GameSession.CanMove(structure.Kind))
            {
                return false;
            }

            var tool = FindFirstObjectByType<MoveTool>();
            if (tool == null)
            {
                tool = new GameObject("Move tool").AddComponent<MoveTool>();
            }

            tool.Runner = runner;
            tool.StepBarAsset ??= FindStepBarAsset();
            tool.Target = structure;
            return registry.StartTool(tool);
        }

        private static VisualTreeAsset FindStepBarAsset()
        {
            var apartments = FindFirstObjectByType<ApartmentBuildTool>();
            if (apartments != null && apartments.StepBarAsset != null)
            {
                return apartments.StepBarAsset;
            }

#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(StepBarPath);
#else
            return null;
#endif
        }

        public SimulationRunner Runner { get; set; }

        /// <summary>A session to use instead of the runner's (tests).</summary>
        public GameSession SessionOverride { get; set; }

        public VisualTreeAsset StepBarAsset { get; set; }

        public Camera Camera { get; set; }

        public StructureRef Target { get; set; }

        public bool IsActive { get; private set; }

        public event Action Ended;

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>The current preview's validity, reason and price.</summary>
        public MoveQuote Quote { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        public Button RotateLeftButton { get; private set; }

        public Button RotateRightButton { get; private set; }

        /// <summary>The ghost of the building's own view; null for buildings without a view.</summary>
        public GameObject Ghost => _ghost;

        private GameSession Session => SessionOverride ?? (Runner != null ? Runner.EnsureSession() : null);

        private Camera ActiveCamera => Camera != null ? Camera : Camera.main;

        public void Begin(VisualElement layer)
        {
            var session = Session;
            var start = session?.QuoteMove(Target, default, 0f);
            if (session == null || start == null || !start.Exists || !TryCurrentSpot(session, Target, out _fromCentre, out _fromYaw, out _fromFloor))
            {
                IsActive = false;
                Ended?.Invoke();
                return;
            }

            IsActive = true;
            _layer = layer;
            Centre = _fromCentre;
            YawDegrees = _fromYaw;
            if (StepBarAsset != null)
            {
                StepBar = new BuildStepBar(StepBarAsset);
                StepBar.SetStep("Move " + (session.Facts.For(Target)?.Name ?? "the building"), false);
                StepBar.Confirmed += Confirm;
                StepBar.Cancelled += End;
                RotateLeftButton = ToolButton(RotateLeftText, RotateLeft);
                RotateRightButton = ToolButton(RotateRightText, RotateRight);
                var row = new VisualElement { name = "move-rotate" };
                row.style.flexDirection = FlexDirection.Row;
                row.Add(RotateLeftButton);
                row.Add(RotateRightButton);
                StepBar.Root.Insert(0, row);
                _layer?.Add(StepBar.Root);
            }

            MakeGhost();
            Refresh();
        }

        private static Button ToolButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.style.minWidth = 44f;
            button.style.minHeight = 44f;
            return button;
        }

        /// <summary>Ends the preview; the building stays where it was (building-relocation "Cancelled").</summary>
        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            if (_ghost != null)
            {
                Destroy(_ghost);
                _ghost = null;
            }

            if (_view != null)
            {
                _view.transform.SetPositionAndRotation(_viewPosition, _viewRotation);
            }

            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = false;
            StepBar?.Root.RemoveFromHierarchy();
            StepBar = null;
            Ended?.Invoke();
        }

        /// <summary>Puts the ghost at <paramref name="centre"/> and checks the spot again.</summary>
        public void MoveTo(float2 centre)
        {
            Centre = centre;
            Refresh();
        }

        public void RotateLeft() => Rotate(-RotateStepDegrees);

        public void RotateRight() => Rotate(RotateStepDegrees);

        private void Rotate(float degrees)
        {
            YawDegrees = (YawDegrees + degrees) % 360f;
            if (YawDegrees < 0f)
            {
                YawDegrees += 360f;
            }

            Refresh();
        }

        /// <summary>Moves the building to the previewed spot at the shown price (building-relocation "Move price").</summary>
        public void Confirm()
        {
            var session = Session;
            if (!IsActive || session == null || Quote == null || !Quote.IsValid || !session.CanAfford(Quote.Price).IsOk)
            {
                return;
            }

            var moved = session.Move(Target, Centre, YawDegrees, Quote.Price);
            if (moved.IsOk)
            {
                if (_ghost != null)
                {
                    Destroy(_ghost);
                    _ghost = null;
                }

                _view = null; // the removal presenter has put the real view at its new spot
                End();
            }
            else
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            var session = Session;
            if (session == null)
            {
                return;
            }

            Quote = session.QuoteMove(Target, Centre, YawDegrees);
            if (StepBar != null)
            {
                StepBar.SetState(Quote.IsValid, Quote.IsValid ? "Good spot." : ReasonOf(Quote));
                StepBar.SetPrice(Quote.Price, session.CanAfford(Quote.Price));
            }

            PlaceGhost();
        }

        /// <summary>The build tool's own reason for an invalid spot (building-relocation "On a slope").</summary>
        public static string ReasonOf(MoveQuote quote)
        {
            switch (quote.Placement)
            {
                case ApartmentPlacementResult a:
                    return ApartmentIssueText.Format(a.Issue);
                case ServiceBuildingPlacementResult s:
                    return ServiceIssueText.Format(s.Issue);
                case SkiSchoolPlacementResult k:
                    return SkiSchoolIssueText.Format(k.Issue, SkiSchoolItemKind.SkiSchool);
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementResult h:
                    return ApartmentIssueText.Format(h.Issue);
                case SkiGardenPlacementResult g:
                    return SkiSchoolIssueText.Format(g.Issue, SkiSchoolItemKind.SkiGarden);
                default:
                    return quote.Exists ? quote.Issue ?? string.Empty : "This building is gone.";
            }
        }

        private static bool TryCurrentSpot(GameSession s, StructureRef target, out float2 centre, out float yaw, out float floor) =>
            s.TryGetSpot(target, out centre, out yaw, out floor);

        private void MakeGhost()
        {
            _view = StructureRemovalPresenter.ViewOf(Target);
            if (_view == null)
            {
                return;
            }

            _viewPosition = _view.transform.position;
            _viewRotation = _view.transform.rotation;
            _ghost = Instantiate(_view, _view.transform.parent);
            _ghost.name = "Move ghost";
            foreach (var c in _ghost.GetComponentsInChildren<Collider>(true))
            {
                Destroy(c);
            }

            foreach (var pick in _ghost.GetComponentsInChildren<WorldSelectable>(true))
            {
                Destroy(pick);
            }
        }

        private void PlaceGhost()
        {
            if (_ghost == null || Quote == null)
            {
                return;
            }

            var floor = Quote.IsValid ? Quote.FloorAltitude : _fromFloor;
            _ghost.transform.SetPositionAndRotation(_viewPosition, _viewRotation);
            _ghost.transform.RotateAround(new Vector3(_fromCentre.x, 0f, _fromCentre.y), Vector3.up, YawDegrees - _fromYaw);
            _ghost.transform.position += new Vector3(Centre.x - _fromCentre.x, floor - _fromFloor, Centre.y - _fromCentre.y);
        }

        // --- input ----------------------------------------------------------------------------------------------------

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            BuildPointer.RotateKeysClaimed = true;
            ReadKeyboard();
            ReadPointer();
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
                End();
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

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                StepBar?.Submit();
            }
        }

        private void ReadPointer()
        {
            var screen = Touchscreen.current;
            Pointer pointer = screen != null && (screen.press.isPressed || screen.press.wasPressedThisFrame || screen.press.wasReleasedThisFrame
                                                 || (_pressing && _pressTouch))
                ? screen
                : Pointer.current;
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
                _grabbed = touch && !_pressOverUi && IsOnGhost(position);
                BuildPointer.Claimed = _grabbed;
            }

            if (!_pressing)
            {
                if (!touch && position != _lastHover)
                {
                    _lastHover = position;
                    if (!IsOverUi(position) && ScreenToMap(position, out var hover))
                    {
                        MoveTo(hover); // the ghost follows the mouse; Confirm is a button, never a click
                    }
                }

                return;
            }

            var scale = Mathf.Max(1f, Screen.height / 1080f);
            if (pointer.press.isPressed && !_dragging && Vector2.Distance(position, _pressStart) > TapSlopPixels * scale)
            {
                _dragging = true;
            }

            if (pointer.press.isPressed && _dragging && _grabbed && ScreenToMap(position, out var dragged))
            {
                MoveTo(dragged);
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                var tap = !_pressOverUi && !_dragging;
                _pressing = _grabbed = _dragging = false;
                _lastHover = position;
                BuildPointer.Claimed = false;
                if (tap && ScreenToMap(position, out var tapped))
                {
                    MoveTo(tapped);
                }
            }
        }

        private bool IsOnGhost(Vector2 screen)
        {
            var camera = ActiveCamera;
            if (camera == null)
            {
                return false;
            }

            var centre = camera.WorldToScreenPoint(new Vector3(Centre.x, Session.Profile.ToWorldY(Quote?.FloorAltitude ?? _fromFloor) + 2f, Centre.y));
            return centre.z > 0f && Vector2.Distance(centre, screen) <= GrabRadiusPixels * Mathf.Max(1f, Screen.height / 1080f) * 2f;
        }

        private bool ScreenToMap(Vector2 screen, out float2 map)
        {
            map = default;
            var camera = ActiveCamera;
            if (camera == null)
            {
                return false;
            }

            foreach (var hit in Physics.RaycastAll(camera.ScreenPointToRay(screen), 20000f))
            {
                if (hit.collider is TerrainCollider)
                {
                    map = new float2(hit.point.x, hit.point.z);
                    return true;
                }
            }

            return false;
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
                if (e is Button || e.ClassListContains("panel") || e.name == "step-bar-root")
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDestroy()
        {
            if (IsActive)
            {
                End();
            }
        }
    }
}
