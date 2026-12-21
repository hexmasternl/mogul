using System.Collections.Generic;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Game;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Dev
{
    /// <summary>
    /// The detachable chairlift sandbox (detachable task 6.1): builds the lifts of its line assets on the base map once
    /// the session and terrain are loaded, clears the trees in their corridors, shows them with
    /// <see cref="DetachableLiftView"/>, and adds a dev panel with 44 px buttons to pick a lift, start and stop it,
    /// change its speed, seat riders on the next chair with or without the cover wish, and fit or remove covers.
    /// </summary>
    public sealed class DetachableLiftSandbox : MonoBehaviour
    {
        public const string PanelName = "detachable-sandbox-panel";
        public const string LiftName = "detachable-sandbox-lift";
        public const string StartName = "detachable-sandbox-start";
        public const string StopName = "detachable-sandbox-stop";
        public const string SlowerName = "detachable-sandbox-slower";
        public const string FasterName = "detachable-sandbox-faster";
        public const string SeatName = "detachable-sandbox-seat";
        public const string SeatOpenName = "detachable-sandbox-seat-open";
        public const string CoversName = "detachable-sandbox-covers";
        public const string StatusName = "detachable-sandbox-status";

        /// <summary>Speed − / + step (m/s).</summary>
        public const float SpeedStep = 0.5f;

        /// <summary>Trees this far beyond the outer cable are cleared.</summary>
        public const float CorridorMargin = 6f;

        [SerializeField] private DetachableLiftLineAsset[] _lines = new DetachableLiftLineAsset[0];
        [SerializeField] private DetachableLiftModelInfo _info;

        private readonly List<DetachableLift> _lifts = new List<DetachableLift>();
        private readonly List<DetachableLiftView> _views = new List<DetachableLiftView>();
        private Label _status;
        private Button _liftButton;
        private Button _coversButton;

        public DetachableLiftLineAsset[] Lines
        {
            get => _lines;
            set => _lines = value;
        }

        public DetachableLiftModelInfo Info
        {
            get => _info;
            set => _info = value;
        }

        public IReadOnlyList<DetachableLift> Lifts => _lifts;

        public IReadOnlyList<DetachableLiftView> Views => _views;

        /// <summary>Index of the lift the panel acts on.</summary>
        public int Selected { get; private set; }

        public bool IsBuilt { get; private set; }

        /// <summary>Trees taken off the terrain in the lift corridors.</summary>
        public int ClearedTrees { get; private set; }

        public VisualElement Panel { get; private set; }

        public DetachableLift SelectedLift => _lifts.Count > 0 ? _lifts[Selected] : null;

        private void Update()
        {
            if (!IsBuilt)
            {
                TryBuild();
            }

            if (Panel == null)
            {
                TryAttachPanel();
            }

            if (_status != null)
            {
                UpdateStatus();
            }
        }

        private void TryBuild()
        {
            var runner = SimulationRunner.Current;
            var session = runner != null ? runner.Session : null;
            var loader = runner != null ? runner.Loader : null;
            if (session == null || loader == null || !loader.IsLoaded)
            {
                return;
            }

            session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Play); // a dev sandbox has no speed controls: the lifts run at once
            // ... and inside the lift opening hours (game-play-lift-opening-hours): 10:00 on the start day.
            var ten = Mogul.Simulation.Visitors.VisitorSystem.At(Mogul.Simulation.Visitors.VisitorSystem.DayOf(session.Calendar.GameSeconds), 10.0);
            if (session.Calendar.GameSeconds < ten)
            {
                session.Calendar.Set(ten);
            }

            var obstacles = new List<TowObstacle>();
            var trees = new List<int>();
            foreach (var asset in _lines)
            {
                var path = DetachableCablePath.Build(asset.ToLine(), loader.Heights);
                var lift = session.Lifts.AddDetachableLift(path);
                lift.SetCovers(asset.Covered);
                _lifts.Add(lift);
                _views.Add(DetachableLiftView.Create(session.Profile, transform, _info, lift));
                CorridorTrees(session.TowTerrain, path, obstacles, trees);
            }

            ClearedTrees = loader.RemoveTrees(trees);
            IsBuilt = true;
        }

        private static void CorridorTrees(ITowTerrain terrain, DetachableCablePath path, List<TowObstacle> obstacles, List<int> into)
        {
            var line = path.Line;
            var half = path.Radius + CorridorMargin;
            var min = math.min(line.BaseGround, line.TopGround) - half - 20f;
            var max = math.max(line.BaseGround, line.TopGround) + half + 20f;
            obstacles.Clear();
            terrain.QueryObstacles(min, max, obstacles);
            var frame = line.Frame;
            foreach (var o in obstacles)
            {
                if (o.Kind != TowObstacleKind.Tree)
                {
                    continue;
                }

                // The corridor, and the terminal sites (machine room behind, cabin and ramp beside).
                var local = frame.ToLocal(o.Position);
                var terminal = local.y < 20f || local.y > line.HorizontalLength - 20f;
                var width = terminal ? half + 8f : half;
                if (math.abs(local.x) <= width + o.Radius && local.y >= -half - 14f && local.y <= line.HorizontalLength + half + 14f)
                {
                    into.Add(o.Index);
                }
            }
        }

        private void TryAttachPanel()
        {
            var hud = FindAnyObjectByType<GameSceneController>();
            var root = hud != null ? hud.Root : null;
            if (root == null)
            {
                return;
            }

            Panel = new VisualElement { name = PanelName };
            Panel.AddToClassList("panel");
            Panel.style.position = Position.Absolute;
            Panel.style.left = 24;
            Panel.style.bottom = 24;
            Panel.style.maxWidth = 460;

            var title = new VisualElement();
            title.AddToClassList("panel__title-bar");
            var titleLabel = new Label("Detachable lifts (dev)");
            titleLabel.AddToClassList("label");
            titleLabel.AddToClassList("panel__title");
            title.Add(titleLabel);
            Panel.Add(title);

            var body = new VisualElement();
            body.AddToClassList("panel__body");
            _status = new Label { name = StatusName };
            _status.AddToClassList("caption");
            _status.style.marginBottom = 8;
            body.Add(_status);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            _liftButton = Action(LiftName, "Lift ▸", NextLift);
            row.Add(_liftButton);
            row.Add(Action(StartName, "Start", () => SelectedLift?.Start()));
            row.Add(Action(StopName, "Stop", () => SelectedLift?.Stop()));
            row.Add(Action(SlowerName, "Speed −", () => ChangeSpeed(-SpeedStep)));
            row.Add(Action(FasterName, "Speed +", () => ChangeSpeed(SpeedStep)));
            row.Add(Action(SeatName, "Seat riders", () => SeatNextChair(true)));
            row.Add(Action(SeatOpenName, "Seat riders (no cover)", () => SeatNextChair(false)));
            _coversButton = Action(CoversName, "Covers on", ToggleCovers);
            row.Add(_coversButton);
            body.Add(row);
            Panel.Add(body);
            root.Add(Panel);
            UpdateStatus();
        }

        private static Button Action(string name, string text, System.Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.minWidth = 48;
            button.style.minHeight = 48;
            button.style.flexShrink = 0;
            button.style.marginRight = 8;
            button.style.marginTop = 4;
            return button;
        }

        public void NextLift()
        {
            if (_lifts.Count > 0)
            {
                Selected = (Selected + 1) % _lifts.Count;
            }

            UpdateStatus();
        }

        public void ChangeSpeed(float delta)
        {
            var lift = SelectedLift;
            lift?.SetTargetSpeed(lift.State.TargetSpeed + delta);
            UpdateStatus();
        }

        /// <summary>Fits or removes the covers on the selected lift (riders on board keep theirs open until they unload).</summary>
        public void ToggleCovers()
        {
            var lift = SelectedLift;
            lift?.SetCovers(!lift.HasCovers);
            UpdateStatus();
        }

        /// <summary>
        /// Fills the next empty chair past the load line (the one nearest it on the loaded stretch) with as many
        /// riders as it has seats, wanting the cover or not; returns its index, or -1 when there is none.
        /// </summary>
        public int SeatNextChair(bool wantsCover)
        {
            var lift = SelectedLift;
            if (lift == null)
            {
                return -1;
            }

            var best = -1;
            var bestX = double.MaxValue;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                var x = lift.ChairX(i);
                if (lift.RidersOn(i) == 0 && lift.IsLoadedStretch(x) && x < bestX)
                {
                    best = i;
                    bestX = x;
                }
            }

            if (best >= 0)
            {
                lift.SetRiders(best, lift.Type.Seats, wantsCover);
            }

            UpdateStatus();
            return best;
        }

        private void UpdateStatus()
        {
            if (_status == null)
            {
                return;
            }

            var lift = SelectedLift;
            if (lift == null)
            {
                _status.text = "Loading the detachable lifts…";
                return;
            }

            var riders = 0;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                riders += lift.RidersOn(i);
            }

            var line = lift.Figures;
            _status.text = $"{lift.Type.DisplayName} · {line.Length:0} m · {lift.ChairCount} chairs · {line.Towers} towers · {(lift.HasCovers ? "covered" : "open")}\n"
                           + $"{(lift.State.Running ? "Running" : "Stopped")} · {lift.State.Speed:0.0} of {lift.State.TargetSpeed:0.0} m/s · {riders} riding · comfort {lift.Comfort:0}";
            _liftButton.text = $"Lift {Selected + 1}/{_lifts.Count} ▸";
            _coversButton.text = lift.HasCovers ? "Covers off" : "Covers on";
        }
    }
}
