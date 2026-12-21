using System.Collections.Generic;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Game;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Dev
{
    /// <summary>
    /// The gondola sandbox (game-play-gondola-lift task 3.3): builds the gondolas of its line assets on the base map once
    /// the session and terrain are loaded, clears the trees in their corridors, shows them with
    /// <see cref="GondolaLiftView"/>, and adds a dev panel with 48 px buttons to pick a lift, start and stop it, change
    /// its speed and step its cabin colour.
    /// </summary>
    public sealed class GondolaLiftSandbox : MonoBehaviour
    {
        public const string PanelName = "gondola-sandbox-panel";
        public const string LiftName = "gondola-sandbox-lift";
        public const string StartName = "gondola-sandbox-start";
        public const string StopName = "gondola-sandbox-stop";
        public const string SlowerName = "gondola-sandbox-slower";
        public const string FasterName = "gondola-sandbox-faster";
        public const string ColourName = "gondola-sandbox-colour";
        public const string StatusName = "gondola-sandbox-status";

        /// <summary>Speed − / + step (m/s).</summary>
        public const float SpeedStep = 0.5f;

        /// <summary>Trees this far beyond the outer cable are cleared.</summary>
        public const float CorridorMargin = 6f;

        [SerializeField] private GondolaLiftLineAsset[] _lines = new GondolaLiftLineAsset[0];
        [SerializeField] private GondolaLiftModelInfo _info;

        private readonly List<GondolaLift> _lifts = new List<GondolaLift>();
        private readonly List<GondolaLiftView> _views = new List<GondolaLiftView>();
        private Label _status;
        private Button _liftButton;

        public GondolaLiftLineAsset[] Lines
        {
            get => _lines;
            set => _lines = value;
        }

        public GondolaLiftModelInfo Info
        {
            get => _info;
            set => _info = value;
        }

        public IReadOnlyList<GondolaLift> Lifts => _lifts;

        public IReadOnlyList<GondolaLiftView> Views => _views;

        public int Selected { get; private set; }

        public bool IsBuilt { get; private set; }

        public int ClearedTrees { get; private set; }

        public VisualElement Panel { get; private set; }

        public GondolaLift SelectedLift => _lifts.Count > 0 ? _lifts[Selected] : null;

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
                var path = GondolaCablePath.Build(asset.ToLine(), loader.Heights);
                var lift = session.Lifts.AddGondolaLift(path);
                lift.SetCabinColour(asset.CabinColour);
                lift.Start();
                _lifts.Add(lift);
                _views.Add(GondolaLiftView.Create(session.Profile, transform, _info, lift));
                CorridorTrees(session.TowTerrain, path, obstacles, trees);
            }

            ClearedTrees = loader.RemoveTrees(trees);
            IsBuilt = true;
        }

        private static void CorridorTrees(ITowTerrain terrain, GondolaCablePath path, List<TowObstacle> obstacles, List<int> into)
        {
            var line = path.Line;
            var half = path.Radius + CorridorMargin;
            var min = math.min(line.BaseGround, line.TopGround) - half - 40f;
            var max = math.max(line.BaseGround, line.TopGround) + half + 40f;
            obstacles.Clear();
            terrain.QueryObstacles(min, max, obstacles);
            var frame = line.Frame;
            foreach (var o in obstacles)
            {
                if (o.Kind != TowObstacleKind.Tree)
                {
                    continue;
                }

                // The corridor, and the station halls (machine room and stairs beside, garage behind the base).
                var local = frame.ToLocal(o.Position);
                var station = local.y < 30f || local.y > line.HorizontalLength - 30f
                              || (line.HasMidStation && math.abs(local.y - line.MidStationAlong) < 30f);
                var width = station ? half + 12f : half;
                if (math.abs(local.x) <= width + o.Radius && local.y >= -half - 30f && local.y <= line.HorizontalLength + half + 14f)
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
            var titleLabel = new Label("Gondolas (dev)");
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
            row.Add(Action(ColourName, "Colour ▸", NextColour));
            body.Add(row);
            Panel.Add(body);
            root.Add(Panel);
            UpdateStatus();
        }

        private static Button Action(string name, string text, System.Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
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

        /// <summary>Steps the selected lift to the next cabin colour; every cabin shows it at once.</summary>
        public void NextColour()
        {
            var lift = SelectedLift;
            lift?.SetCabinColour((lift.CabinColour + 1) % GondolaCabinColours.Count);
            UpdateStatus();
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
                _status.text = "Loading the gondolas…";
                return;
            }

            _status.text = $"{lift.Type.DisplayName} · {lift.Line.HorizontalLength:0} m · {lift.CabinCount} cabins · {lift.Line.Towers.Count} towers"
                           + $"{(lift.HasMidStation ? " · mid-station" : string.Empty)} · {GondolaCabinColours.Names[lift.CabinColour]}\n"
                           + $"{(lift.State.Running ? "Running" : "Stopped")} · {lift.State.Speed:0.0} of {lift.State.TargetSpeed:0.0} m/s · {lift.TotalRiders} riding";
            _liftButton.text = $"Lift {Selected + 1}/{_lifts.Count} ▸";
        }
    }
}
