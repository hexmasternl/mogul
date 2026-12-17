using System;
using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Presentation.Slopes;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.UI.Build;
using Mogul.UI.Build.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Terrain
{
    public enum TerrainEditorState
    {
        Idle,
        Following,
        Pinned,
    }

    /// <summary>
    /// The terrain editor (game-play-terrain-editor design §5, spec terrain-editor). It shows the options bar (Flatten
    /// surface, selected), the size control and Close; the active option's mask follows the pointer until a tap or
    /// click pins it, and the step bar then shows the figures with Confirm and Cancel. Confirm applies and keeps the
    /// editor open; Cancel and Escape unpin; Escape while following and Close end it. Pointer and keyboard input
    /// (TerrainEditorTool.Input.cs) end in the public methods below, which the tests drive directly.
    /// </summary>
    public sealed partial class TerrainEditorTool : MonoBehaviour, IBuildTool
    {
        public const string ToolId = "terrain";
        public const string Label = "Terrain";

        [SerializeField] private VisualTreeAsset _panelAsset;
        [SerializeField] private VisualTreeAsset _stepBarAsset;
        [Tooltip("Unlit colour material for the mask outline and the rings on trees and rocks that go.")]
        [SerializeField] private Material _marker;
        [Tooltip("Transparent unlit material for the flattened-ground preview.")]
        [SerializeField] private Material _graded;
        [Tooltip("Built slope snow (Mogul/SlopeSnow): terrain snow colour and lighting at full cover. Loaded from Resources when empty.")]
        [SerializeField] private Material _slopeSnow;
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Camera _camera;

        private VisualElement _layer;
        private readonly List<ITerrainEditOption> _options = new List<ITerrainEditOption>();

        public bool IsActive => State != TerrainEditorState.Idle;

        public event Action Ended;

        public TerrainEditorState State { get; private set; }

        public TerrainEditorPanel Panel { get; private set; }

        public BuildStepBar StepBar { get; private set; }

        /// <summary>The selected option (Flatten surface, the only one so far).</summary>
        public ITerrainEditOption Option { get; private set; }

        public FlattenSurfaceOption Flatten => Option as FlattenSurfaceOption;

        public IReadOnlyList<ITerrainEditOption> Options => _options;

        public VisualTreeAsset PanelAsset
        {
            get => _panelAsset;
            set => _panelAsset = value;
        }

        public VisualTreeAsset StepBarAsset
        {
            get => _stepBarAsset;
            set => _stepBarAsset = value;
        }

        public Material Marker
        {
            get => _marker;
            set => _marker = value;
        }

        public Material Graded
        {
            get => _graded;
            set => _graded = value;
        }

        /// <summary>The built slopes' material (game-play-slope-snow-markers design §1); the Resources copy when not set.</summary>
        public Material SlopeSnow
        {
            get => _slopeSnow != null ? _slopeSnow : _slopeSnow = SlopeNetworkView.LoadSlopeSnow();
            set => _slopeSnow = value;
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

        private BaseMapLoader Loader => _runner != null ? _runner.Loader : null;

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
            SlopeNetworkView.Ensure(transform, SlopeSnow, _runner); // built slopes are drawn whether or not the editor is open
        }

        /// <summary>
        /// The terrain editor is the build menu's Slopes tool: the HUD build row has the fixed categories Slopes, Lifts
        /// and Accommodation (game-player-hud), and shaping the ground is the first slope work (design Risks).
        /// </summary>
        private void Register(BuildToolRegistry registry) => registry.Register(BuildCategory.Slopes, this);

        private void OnDestroy()
        {
            BuildToolRegistry.Ready -= Register;
            if (IsActive)
            {
                Option?.End();
                BuildPointer.Claimed = false;
                BuildPointer.ScrollClaimed = false;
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
            _options.Clear();
            // Draw slope comes first and is selected when the editor opens (slope-creator design §1); Flatten second.
            _options.Add(new DrawSlopeOption(() => Session, () => Loader, transform, _marker, _graded, () => _layer, () => Camera));
            _options.Add(new FlattenSurfaceOption(() => Session, () => Loader, transform, _marker, _graded));

            Panel = new TerrainEditorPanel(_panelAsset);
            Panel.OptionChosen += Choose;
            Panel.Smaller += Smaller;
            Panel.Larger += Larger;
            Panel.Closed += End;
            StepBar = new BuildStepBar(_stepBarAsset);
            StepBar.ConfirmButton.text = "Confirm";
            StepBar.Confirmed += Confirm;
            StepBar.Cancelled += Cancel;
            StepBar.Back += Back;
            StepBar.SetStep(TerrainEditText.PinnedTitle, false);
            StepBar.Root.style.display = DisplayStyle.None;
            BuildStepExtras();
            _layer?.Add(Panel.Root);
            _layer?.Add(StepBar.Root);

            State = TerrainEditorState.Following;
            Choose(DrawSlopeOption.OptionId);
            ResetPointer();
        }

        /// <summary>Where a freshly chosen option's mask or zone starts: the ground at the screen centre.</summary>
        private float2 StartPoint()
        {
            var field = Session?.Field;
            return ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit)
                ? hit
                : field != null ? new float2(field.WidthMetres, field.DepthMetres) * 0.5f : float2.zero;
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            Option?.End();
            Option = null;
            Panel?.Root.RemoveFromHierarchy();
            StepBar?.Root.RemoveFromHierarchy();
            Panel = null;
            StepBar = null;
            State = TerrainEditorState.Idle;
            ResetPointer();
            BuildPointer.ScrollClaimed = false;
            Ended?.Invoke();
        }

        /// <summary>The selected option when it runs in steps (Draw slope), otherwise null.</summary>
        public IStepwiseTerrainOption Stepwise => Option as IStepwiseTerrainOption;

        public DrawSlopeOption Slope => Option as DrawSlopeOption;

        /// <summary>The extra step-bar buttons of the stepwise option, by action id.</summary>
        public IReadOnlyDictionary<string, Button> ActionButtons => _actionButtons;

        /// <summary>The difficulty line in the step bar (Draw slope, step 3).</summary>
        public Label DifficultyLabel { get; private set; }

        private readonly Dictionary<string, Button> _actionButtons = new Dictionary<string, Button>();

        /// <summary>Selects an option from the options bar.</summary>
        public void Choose(string optionId)
        {
            if (!IsActive)
            {
                return;
            }

            var next = _options.Find(o => o.Id == optionId);
            if (next == null || next == Option)
            {
                Panel.Select(Option?.Id);
                return;
            }

            Option?.End();
            Option = next;
            Option.Begin();
            State = TerrainEditorState.Following;
            Panel.Select(Option.Id);
            Option.Follow(StartPoint());
            ShowStep();
        }

        // --- editing ----------------------------------------------------------------------------------------------

        /// <summary>Unpinned: the mask follows to <paramref name="map"/>.</summary>
        public void Follow(float2 map)
        {
            if (State == TerrainEditorState.Following)
            {
                Option.Follow(map);
                if (Stepwise != null)
                {
                    ShowStep();
                }
            }
        }

        /// <summary>
        /// A tap or click on the ground: pins the mask there, or moves the pinned mask there. For a stepwise option it
        /// is the option's tap (place a zone, select a bend point).
        /// </summary>
        public void Pin(float2 map)
        {
            if (!IsActive)
            {
                return;
            }

            if (Stepwise != null)
            {
                Stepwise.Tap(map, GrabRadius(map));
                ShowStep();
                return;
            }

            Option.Pin(map);
            State = TerrainEditorState.Pinned;
            ShowStep();
        }

        /// <summary>A tap or click on the screen: pins (or moves the pin) at the ground there.</summary>
        public void TapScreen(Vector2 screen)
        {
            if (ScreenToMap(screen, out var map))
            {
                Pin(map);
            }
        }

        public void Smaller() => Resize(-1);

        public void Larger() => Resize(1);

        /// <summary>Changes the mask size by <paramref name="steps"/> entries (the wheel, [ / ] and the buttons).</summary>
        public void Resize(int steps)
        {
            if (!IsActive || steps == 0)
            {
                return;
            }

            Option.Resize(steps);
            ShowStep();
        }

        /// <summary>Draw slope: Narrower/Wider from the keyboard (- and =) in any step.</summary>
        public void ChangeWidth(int steps)
        {
            if (!IsActive || Slope == null)
            {
                return;
            }

            Slope.ChangeWidth(steps);
            ShowStep();
        }

        /// <summary>Runs a step-bar action of the stepwise option (Undo, Remove point).</summary>
        public void RunAction(string actionId)
        {
            var action = Stepwise?.Actions is { } actions ? FindAction(actions, actionId) : null;
            if (action == null || !action.Enabled())
            {
                return;
            }

            action.Invoke();
            ShowStep();
        }

        /// <summary>Back one step (the step bar's Back).</summary>
        public void Back()
        {
            if (Stepwise == null)
            {
                return;
            }

            Stepwise.Back();
            ShowStep();
        }

        /// <summary>Applies the pinned edit when it is valid; the editor stays open, following again.</summary>
        public void Confirm()
        {
            if (Stepwise != null)
            {
                Option.Confirm();
                ShowStep();
                return;
            }

            if (State != TerrainEditorState.Pinned)
            {
                return;
            }

            if (Option.Confirm())
            {
                State = TerrainEditorState.Following;
            }

            ShowStep();
        }

        /// <summary>Unpins; nothing changes. For a stepwise option: discards what is drawn and starts at step 1.</summary>
        public void Cancel()
        {
            if (Stepwise != null)
            {
                Option.Unpin();
                ShowStep();
                ResetPointer();
                return;
            }

            if (State != TerrainEditorState.Pinned)
            {
                return;
            }

            Option.Unpin();
            State = TerrainEditorState.Following;
            ShowStep();
            ResetPointer();
        }

        /// <summary>Keyboard Submit: confirms when Confirm is enabled.</summary>
        public void Submit()
        {
            if (State == TerrainEditorState.Pinned || (Stepwise != null && Option.CanConfirm))
            {
                StepBar.Submit();
            }
        }

        /// <summary>
        /// Keyboard Cancel (Escape): unpins when pinned, otherwise closes the editor. For a stepwise option it goes
        /// back one step, and closes the editor from the first step.
        /// </summary>
        public void CancelAction()
        {
            if (Stepwise != null)
            {
                if (Stepwise.Step > 1)
                {
                    Back();
                }
                else
                {
                    End();
                }

                return;
            }

            if (State == TerrainEditorState.Pinned)
            {
                Cancel();
            }
            else
            {
                End();
            }
        }

        private static StepAction FindAction(IReadOnlyList<StepAction> actions, string id)
        {
            foreach (var a in actions)
            {
                if (a.Id == id)
                {
                    return a;
                }
            }

            return null;
        }

        /// <summary>The difficulty line and the action buttons the stepwise option may show in the step bar.</summary>
        private void BuildStepExtras()
        {
            _actionButtons.Clear();
            DifficultyLabel = new Label { name = "step-bar-difficulty", pickingMode = PickingMode.Ignore };
            DifficultyLabel.AddToClassList("slope-difficulty");
            DifficultyLabel.style.display = DisplayStyle.None;
            var reason = StepBar.Root.Q("step-bar-state");
            if (reason?.parent != null)
            {
                reason.parent.Insert(reason.parent.IndexOf(reason), DifficultyLabel);
            }
            else
            {
                StepBar.Root.Add(DifficultyLabel);
            }

            // The slope styles live in the terrain editor's style sheet; the step bar is a separate tree.
            foreach (var e in Panel.Root.Query<VisualElement>().ToList())
            {
                for (var i = 0; i < e.styleSheets.count; i++)
                {
                    StepBar.Root.styleSheets.Add(e.styleSheets[i]);
                }
            }

            var buttons = StepBar.Root.Q("step-bar-buttons") ?? StepBar.Root;
            var at = 0;
            foreach (var option in _options)
            {
                if (option is not IStepwiseTerrainOption stepwise)
                {
                    continue;
                }

                foreach (var action in stepwise.Actions)
                {
                    if (_actionButtons.ContainsKey(action.Id))
                    {
                        continue;
                    }

                    var id = action.Id;
                    var button = new Button(() => RunAction(id)) { name = "step-bar-" + id, text = action.Label };
                    button.AddToClassList("mogul-button");
                    button.AddToClassList("step-bar__button");
                    button.AddToClassList("slope-step-button");
                    button.style.display = DisplayStyle.None;
                    buttons.Insert(at++, button);
                    _actionButtons[id] = button;
                }
            }
        }

        private void ShowStep()
        {
            if (StepBar == null || Option == null)
            {
                return;
            }

            var stepwise = Stepwise;
            if (stepwise != null)
            {
                ShowStepwise(stepwise);
                return;
            }

            Panel.SetSize(Option.Side);
            Panel.SetSizeButtons(SlopeEditText.Smaller, SlopeEditText.Larger);
            DifficultyLabel.style.display = DisplayStyle.None;
            foreach (var b in _actionButtons.Values)
            {
                b.style.display = DisplayStyle.None;
            }

            StepBar.ConfirmButton.style.display = DisplayStyle.Flex;
            StepBar.SetStep(TerrainEditText.PinnedTitle, false);
            var pinned = State == TerrainEditorState.Pinned;
            StepBar.Root.style.display = pinned ? DisplayStyle.Flex : DisplayStyle.None;
            if (pinned)
            {
                StepBar.SetFigures(Option.Figures);
                StepBar.SetState(Option.IsValidPlacement, Option.Reason);
                StepBar.SetPrice(Option.Quote, Option.Affordability);
            }
        }

        /// <summary>The step bar of a stepwise option is always on show: title, Back, figures, reason, price, actions.</summary>
        private void ShowStepwise(IStepwiseTerrainOption stepwise)
        {
            Panel.SetSizeText(stepwise.SizeText);
            Panel.SetSizeButtons(stepwise.SmallerLabel, stepwise.LargerLabel);
            StepBar.Root.style.display = DisplayStyle.Flex;
            StepBar.SetStep(stepwise.StepTitle, stepwise.ShowBack);
            StepBar.SetFigures(Option.Figures);
            var final = Option.IsPinned;
            StepBar.ConfirmButton.style.display = final ? DisplayStyle.Flex : DisplayStyle.None;
            StepBar.SetState(Option.IsValidPlacement, Option.Reason);
            StepBar.SetPrice(Option.Quote, Option.Affordability);
            foreach (var action in stepwise.Actions)
            {
                if (_actionButtons.TryGetValue(action.Id, out var button))
                {
                    button.style.display = final && action.IsVisible ? DisplayStyle.Flex : DisplayStyle.None;
                    button.text = action.CurrentLabel;
                    button.SetEnabled(action.Enabled());
                }
            }

            var plan = Slope?.Plan;
            DifficultyLabel.style.display = final && plan != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (final && plan != null)
            {
                var colour = Slope.Colour;
                DifficultyLabel.text = Slope.DifficultyText;
                foreach (var c in new[] { "green", "blue", "red", "black" })
                {
                    DifficultyLabel.EnableInClassList("slope-difficulty--" + c, c == colour.ToString().ToLowerInvariant());
                }
            }
        }

        /// <summary>The grab distance at <paramref name="map"/>: 2 % of the screen height, in metres.</summary>
        public float GrabRadius(float2 map) => ScreenMetres(map, Screen.height * 0.02f, 6f);

        /// <summary>The metres <paramref name="pixels"/> screen pixels span at <paramref name="map"/> (or the fallback).</summary>
        private float ScreenMetres(float2 map, float pixels, float fallback)
        {
            var camera = Camera;
            var field = Session?.Field;
            if (camera == null || field == null)
            {
                return fallback;
            }

            var world = new Vector3(map.x, field.AltitudeAt(map.x, map.y), map.y);
            var screen = camera.WorldToScreenPoint(world);
            if (screen.z <= 0f)
            {
                return fallback;
            }

            var up = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y + pixels, screen.z));
            var metres = Vector3.Distance(up, world);
            return metres > 0.01f && float.IsFinite(metres) ? metres : fallback;
        }
        // --- helpers ----------------------------------------------------------------------------------------------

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
            if (IsActive)
            {
                ReadInput();
            }
        }

        partial void ReadInput();

        partial void ResetPointer();
    }
}
