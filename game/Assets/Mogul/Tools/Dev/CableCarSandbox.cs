using System;
using System.Collections.Generic;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.UI.Game;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

using CableCarLift = Mogul.Simulation.Lifts.CableCar.CableCar;

namespace Mogul.Tools.Dev
{
    /// <summary>
    /// The cable car sandbox (game-play-cable-car task 6.2): builds its hand-made lines on the base map once the session
    /// and terrain are loaded (one per type: one with no towers over a valley, one with three towers, one to the
    /// summit), clears the trees and rocks in their footprints, shows them with <see cref="CableCarView"/>, and adds a
    /// dev panel with 48 px buttons to pick a cable car, start and stop it and change its line speed.
    /// </summary>
    public sealed class CableCarSandbox : MonoBehaviour
    {
        public const string PanelName = "cablecar-sandbox-panel";
        public const string LiftName = "cablecar-sandbox-lift";
        public const string StartName = "cablecar-sandbox-start";
        public const string StopName = "cablecar-sandbox-stop";
        public const string SlowerName = "cablecar-sandbox-slower";
        public const string FasterName = "cablecar-sandbox-faster";
        public const string StatusName = "cablecar-sandbox-status";

        /// <summary>Speed − / + step (m/s).</summary>
        public const float SpeedStep = 1f;

        /// <summary>One hand-made line: type, platforms and towers (distance along, height).</summary>
        [Serializable]
        public sealed class Line
        {
            public string Name;
            public string TypeId;
            public Vector2 Base;
            public Vector2 Top;
            public float[] TowerAlong = Array.Empty<float>();
            public int[] TowerHeight = Array.Empty<int>();

            public CableCarLine ToLine()
            {
                var towers = new List<CableCarTower>();
                for (var i = 0; i < TowerAlong.Length; i++)
                {
                    towers.Add(new CableCarTower(TowerAlong[i], TowerHeight[i]));
                }

                return new CableCarLine(TypeId, Base, Top, towers);
            }
        }

        [SerializeField] private Line[] _lines = Array.Empty<Line>();
        [SerializeField] private CableCarModelInfo _info;

        private readonly List<CableCarLift> _cars = new List<CableCarLift>();
        private readonly List<CableCarView> _views = new List<CableCarView>();
        private Label _status;
        private Button _liftButton;

        public Line[] Lines
        {
            get => _lines;
            set => _lines = value ?? Array.Empty<Line>();
        }

        public CableCarModelInfo Info
        {
            get => _info;
            set => _info = value;
        }

        public IReadOnlyList<CableCarLift> Cars => _cars;

        public IReadOnlyList<CableCarView> Views => _views;

        public int Selected { get; private set; }

        public bool IsBuilt { get; private set; }

        public int ClearedTrees { get; private set; }

        public VisualElement Panel { get; private set; }

        public CableCarLift SelectedCar => _cars.Count > 0 ? _cars[Selected] : null;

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
            var trees = new List<int>();
            var rocks = new List<int>();
            foreach (var line in _lines)
            {
                var data = line.ToLine();
                var plan = CableCarLineSolver.Check(data.Type, data.Base, data.Top, data.Towers, session.TowTerrain);
                trees.AddRange(plan.ClearedTrees);
                rocks.AddRange(plan.ClearedRocks);
                var car = session.Lifts.AddCableCar(CableCarPath.Build(data, loader.Heights), plan.Occupied);
                _cars.Add(car);
                _views.Add(CableCarView.Create(session.Profile, transform, _info, car, session.TowTerrain.AltitudeAt));
            }

            ClearedTrees = loader.RemoveTrees(trees);
            loader.RemoveRocks(rocks);
            IsBuilt = true;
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
            var titleLabel = new Label("Cable cars (dev)");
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
            _liftButton = Action(LiftName, "Lift ▸", NextCar);
            row.Add(_liftButton);
            row.Add(Action(StartName, "Start", () => SelectedCar?.SetRunning(true)));
            row.Add(Action(StopName, "Stop", () => SelectedCar?.SetRunning(false)));
            row.Add(Action(SlowerName, "Speed −", () => ChangeSpeed(-SpeedStep)));
            row.Add(Action(FasterName, "Speed +", () => ChangeSpeed(SpeedStep)));
            body.Add(row);
            Panel.Add(body);
            root.Add(Panel);
            UpdateStatus();
        }

        private static Button Action(string name, string text, Action clicked)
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

        public void NextCar()
        {
            if (_cars.Count > 0)
            {
                Selected = (Selected + 1) % _cars.Count;
            }

            UpdateStatus();
        }

        public void ChangeSpeed(float delta)
        {
            var car = SelectedCar;
            car?.SetTargetSpeed(car.TargetSpeed + delta);
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_status == null)
            {
                return;
            }

            var car = SelectedCar;
            if (car == null)
            {
                _status.text = "Loading the cable cars…";
                return;
            }

            var figures = car.Figures;
            _status.text = $"{car.Type.DisplayName} · {car.Length:0} m · {car.Line.Towers.Count} towers{(figures.IsSummitStation(SimulationRunner.Current.Session.Profile) ? " · summit" : string.Empty)}\n"
                           + $"{(car.State.Running ? "Running" : "Stopped")} · {car.State.Phase} · {math.abs(car.Speed):0.0} of {car.TargetSpeed:0.0} m/s"
                           + $" · {car.RidersOn(0) + car.RidersOn(1)} riding";
            _liftButton.text = $"Lift {Selected + 1}/{_cars.Count} ▸";
        }
    }
}
