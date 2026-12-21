using System.Collections.Generic;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Game;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Dev
{
    /// <summary>
    /// The chairlift sandbox (chair task 6.1): builds the chairlifts of its line assets on the base map once the
    /// session and terrain are loaded, clears the trees in their corridors, shows them with
    /// <see cref="ChairLiftView"/>, and adds a dev panel with 44 px buttons to pick a lift, start and stop it,
    /// change its speed and seat riders on the next chair.
    /// </summary>
    public sealed class ChairLiftSandbox : MonoBehaviour
    {
        public const string PanelName = "chair-sandbox-panel";
        public const string LiftName = "chair-sandbox-lift";
        public const string StartName = "chair-sandbox-start";
        public const string StopName = "chair-sandbox-stop";
        public const string SlowerName = "chair-sandbox-slower";
        public const string FasterName = "chair-sandbox-faster";
        public const string SeatName = "chair-sandbox-seat";
        public const string StatusName = "chair-sandbox-status";

        /// <summary>Speed − / + step (m/s).</summary>
        public const float SpeedStep = 0.4f;

        /// <summary>Trees this far beyond the outer cable are cleared.</summary>
        public const float CorridorMargin = 6f;

        [SerializeField] private ChairLiftLineAsset[] _lines = new ChairLiftLineAsset[0];
        [SerializeField] private ChairLiftModelInfo _info;

        private readonly List<ChairLift> _lifts = new List<ChairLift>();
        private readonly List<ChairLiftView> _views = new List<ChairLiftView>();
        private Label _status;
        private Button _liftButton;

        public ChairLiftLineAsset[] Lines
        {
            get => _lines;
            set => _lines = value;
        }

        public ChairLiftModelInfo Info
        {
            get => _info;
            set => _info = value;
        }

        public IReadOnlyList<ChairLift> Lifts => _lifts;

        public IReadOnlyList<ChairLiftView> Views => _views;

        /// <summary>Index of the lift the panel acts on.</summary>
        public int Selected { get; private set; }

        public bool IsBuilt { get; private set; }

        /// <summary>Trees taken off the terrain in the lift corridors.</summary>
        public int ClearedTrees { get; private set; }

        public VisualElement Panel { get; private set; }

        public ChairLift SelectedLift => _lifts.Count > 0 ? _lifts[Selected] : null;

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
                var path = ChairCablePath.Build(asset.ToLine(), loader.Heights);
                var lift = session.Lifts.AddChairLift(path);
                _lifts.Add(lift);
                _views.Add(ChairLiftView.Create(session.Profile, transform, _info, lift));
                CorridorTrees(session.TowTerrain, path, obstacles, trees);
            }

            ClearedTrees = loader.RemoveTrees(trees);
            IsBuilt = true;
        }

        private static void CorridorTrees(ITowTerrain terrain, ChairCablePath path, List<TowObstacle> obstacles, List<int> into)
        {
            var line = path.Line;
            var half = path.Radius + CorridorMargin;
            var min = math.min(line.BaseGround, line.TopGround) - half;
            var max = math.max(line.BaseGround, line.TopGround) + half;
            obstacles.Clear();
            terrain.QueryObstacles(min, max, obstacles);
            var frame = line.Frame;
            foreach (var o in obstacles)
            {
                if (o.Kind != TowObstacleKind.Tree)
                {
                    continue;
                }

                var local = frame.ToLocal(o.Position);
                if (math.abs(local.x) <= half + o.Radius && local.y >= -half && local.y <= line.HorizontalLength + half)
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
            Panel.style.maxWidth = 420;

            var title = new VisualElement();
            title.AddToClassList("panel__title-bar");
            var titleLabel = new Label("Chairlifts (dev)");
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
            row.Add(Action(SeatName, "Seat riders on next chair", () => SeatNextChair()));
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

        /// <summary>
        /// Fills the next empty chair past the load line (the one nearest it on the loaded stretch) with as many
        /// riders as it has seats; returns its index, or -1 when there is none.
        /// </summary>
        public int SeatNextChair()
        {
            var lift = SelectedLift;
            if (lift == null)
            {
                return -1;
            }

            var best = -1;
            var bestS = double.MaxValue;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                var s = lift.ChairArcLength(i);
                if (lift.RidersOn(i) == 0 && lift.IsLoadedStretch(s) && s < bestS)
                {
                    best = i;
                    bestS = s;
                }
            }

            if (best >= 0)
            {
                lift.SetRiders(best, lift.Type.Seats);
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
                _status.text = "Loading the chairlifts…";
                return;
            }

            var riders = 0;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                riders += lift.RidersOn(i);
            }

            var line = lift.Figures;
            _status.text = $"{lift.Type.DisplayName} · {line.Length:0} m · {lift.ChairCount} chairs · {line.Towers} towers\n"
                           + $"{(lift.State.Running ? "Running" : "Stopped")} · {lift.State.Speed:0.0} of {lift.State.TargetSpeed:0.0} m/s · {riders} riding";
            _liftButton.text = $"Lift {Selected + 1}/{_lifts.Count} ▸";
        }
    }
}
