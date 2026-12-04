using System;
using System.Collections.Generic;
using Mogul.Presentation.Session;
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
            StepBar.SetStep(TerrainEditText.PinnedTitle, false);
            StepBar.Root.style.display = DisplayStyle.None;
            _layer?.Add(Panel.Root);
            _layer?.Add(StepBar.Root);

            State = TerrainEditorState.Following;
            Choose(FlattenSurfaceOption.OptionId);
            var field = Session?.Field;
            var start = ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var hit)
                ? hit
                : field != null ? new float2(field.WidthMetres, field.DepthMetres) * 0.5f : float2.zero;
            Option.Follow(start);
            ResetPointer();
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

        /// <summary>Selects an option from the options bar (Flatten surface is the only one).</summary>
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
            Panel.SetSize(Option.Side);
            ShowStep();
        }

        // --- editing ----------------------------------------------------------------------------------------------

        /// <summary>Unpinned: the mask follows to <paramref name="map"/>.</summary>
        public void Follow(float2 map)
        {
            if (State == TerrainEditorState.Following)
            {
                Option.Follow(map);
            }
        }

        /// <summary>A tap or click on the ground: pins the mask there, or moves the pinned mask there.</summary>
        public void Pin(float2 map)
        {
            if (!IsActive)
            {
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
            Panel.SetSize(Option.Side);
            ShowStep();
        }

        /// <summary>Applies the pinned edit when it is valid; the editor stays open, following again.</summary>
        public void Confirm()
        {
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

        /// <summary>Unpins; nothing changes.</summary>
        public void Cancel()
        {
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
            if (State == TerrainEditorState.Pinned)
            {
                StepBar.Submit();
            }
        }

        /// <summary>Keyboard Cancel (Escape): unpins when pinned, otherwise closes the editor.</summary>
        public void CancelAction()
        {
            if (State == TerrainEditorState.Pinned)
            {
                Cancel();
            }
            else
            {
                End();
            }
        }

        private void ShowStep()
        {
            if (StepBar == null)
            {
                return;
            }

            var pinned = State == TerrainEditorState.Pinned;
            StepBar.Root.style.display = pinned ? DisplayStyle.Flex : DisplayStyle.None;
            if (pinned)
            {
                StepBar.SetFigures(Option.Figures);
                StepBar.SetState(Option.IsValidPlacement, Option.Reason);
                StepBar.SetPrice(Option.Quote, Option.Affordability);
            }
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
