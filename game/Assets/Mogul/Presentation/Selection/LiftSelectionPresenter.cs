using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Selection
{
    /// <summary>
    /// Gives every built lift pick colliders (design §6): a box per station, a capsule per pole or tower and a thin
    /// capsule per cable span, all on the Selectable layer under one <see cref="WorldSelectable"/> per lift. Built
    /// from the simulation's line data, so the three lift views stay untouched; new lifts are picked up each frame.
    /// </summary>
    public sealed class LiftSelectionPresenter : MonoBehaviour
    {
        /// <summary>Pole and tower pick radius (m): wider than the steel so a tap at a distance still hits.</summary>
        public const float MastRadius = 1.5f;

        /// <summary>Cable span pick radius (m), around both cables.</summary>
        public const float CableRadius = 2f;

        [SerializeField] private SimulationRunner _runner;

        private readonly Dictionary<int, WorldSelectable> _groups = new Dictionary<int, WorldSelectable>();
        private readonly Dictionary<int, (CableCar Car, BoxCollider[] Cabins)> _cabins = new Dictionary<int, (CableCar, BoxCollider[])>();
        private Simulation.Session.GameSession _session;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>The pick group of lift <paramref name="liftId"/>, or null.</summary>
        public WorldSelectable GroupOf(int liftId) => _groups.TryGetValue(liftId, out var g) ? g : null;

        private void LateUpdate() => Refresh();

        /// <summary>Adds groups for lifts that have none (a new game drops the old ones).</summary>
        public void Refresh()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            var session = _runner != null ? _runner.Session : null;
            if (session != _session)
            {
                foreach (var g in _groups.Values)
                {
                    if (g != null)
                    {
                        Destroy(g.gameObject);
                    }
                }

                _groups.Clear();
                _cabins.Clear();
                _session = session;
            }

            if (session == null)
            {
                return;
            }

            var lifts = session.Lifts;
            MoveCabins();
            if (lifts.TowLifts.Count + lifts.ChairLifts.Count + lifts.DetachableLifts.Count + lifts.CableCars.Count == _groups.Count)
            {
                return;
            }

            foreach (var l in lifts.TowLifts)
            {
                if (!_groups.ContainsKey(l.Id))
                {
                    _groups[l.Id] = Build(l);
                }
            }

            foreach (var l in lifts.ChairLifts)
            {
                if (!_groups.ContainsKey(l.Id))
                {
                    _groups[l.Id] = BuildCable(l.Id, l.Line.BaseGround, l.Line.TopGround, l.Path.Supports, session.Field);
                }
            }

            foreach (var l in lifts.DetachableLifts)
            {
                if (!_groups.ContainsKey(l.Id))
                {
                    _groups[l.Id] = BuildCable(l.Id, l.Line.BaseGround, l.Line.TopGround, l.Path.Supports, session.Field);
                }
            }

            foreach (var c in lifts.CableCars)
            {
                if (!_groups.ContainsKey(c.Id))
                {
                    _groups[c.Id] = Build(c);
                }
            }

            MoveCabins();
            Physics.SyncTransforms();
        }

        /// <summary>
        /// A cable car's picks (cable car task 6.1): a box per station, a capsule per tower, capsules along the sagging
        /// track ropes every 100 m, and a box round each cabin that follows it, so tapping a cabin opens the panel.
        /// </summary>
        private WorldSelectable Build(CableCar car)
        {
            var path = car.Path;
            var line = car.Line;
            var group = SelectionColliders.Group(transform, "Lift " + car.Id + " picks", SelectionKind.Lift, car.Id);
            var yaw = line.Frame.YawDegrees;
            var baseCentre = line.Frame.ToMap(new float2(0f, CableCarLayout.BaseAhead - CableCarLayout.BaseLength * 0.5f));
            var topCentre = line.Top + line.Frame.Forward * (CableCarLayout.TopLength * 0.5f - CableCarLayout.TopAhead);
            SelectionColliders.Box(group, "Base station", SelectionColliders.World(_session.Profile, baseCentre, path.BaseGroundAltitude + 6f), yaw,
                new Vector3(CableCarLayout.BaseWidth, 12f, CableCarLayout.BaseLength));
            SelectionColliders.Box(group, "Top station", SelectionColliders.World(_session.Profile, topCentre, path.TopGroundAltitude + 6f), yaw,
                new Vector3(CableCarLayout.TopWidth, 12f, CableCarLayout.TopLength));
            for (var i = 0; i < line.Towers.Count; i++)
            {
                var p = line.Frame.ToMap(new float2(0f, line.Towers[i].Along));
                SelectionColliders.Capsule(group, "Tower " + (i + 1), SelectionColliders.World(_session.Profile, p, path.TowerGround[i]),
                    SelectionColliders.World(_session.Profile, p, path.Supports[i + 1].Saddle), MastRadius * 2f);
            }

            var rope = new List<Vector3>();
            var lh = line.HorizontalLength;
            for (var a = 0f; a < lh; a += 100f)
            {
                rope.Add(SelectionColliders.World(_session.Profile, line.Frame.ToMap(new float2(0f, a)), path.RopeAt(a)));
            }

            rope.Add(SelectionColliders.World(_session.Profile, line.Top, path.RopeAt(lh)));
            Spans(group, rope);
            var cabins = new[]
            {
                SelectionColliders.Box(group, "Cabin A", Vector3.zero, yaw, new Vector3(6f, 4f, 12f)),
                SelectionColliders.Box(group, "Cabin B", Vector3.zero, yaw, new Vector3(6f, 4f, 12f)),
            };
            _cabins[car.Id] = (car, cabins);
            return group;
        }

        /// <summary>Moves each cable car's cabin picks to its cabins.</summary>
        private void MoveCabins()
        {
            foreach (var (car, boxes) in _cabins.Values)
            {
                for (var c = 0; c < boxes.Length; c++)
                {
                    if (boxes[c] == null)
                    {
                        continue;
                    }

                    var p = car.CabinPosition(c);
                    boxes[c].transform.position = SelectionColliders.World(_session.Profile, new float2(p.x, p.z), p.y + 2f);
                }
            }
        }

        private WorldSelectable Build(TowLift lift)
        {
            var plan = lift.Plan;
            var group = SelectionColliders.Group(transform, "Lift " + lift.Id + " picks", SelectionKind.Lift, lift.Id);
            var b = plan.Request.Base;
            var t = plan.Request.Top;
            var yaw = math.degrees(math.atan2(t.x - b.x, t.y - b.y));
            SelectionColliders.Box(group, "Base station", SelectionColliders.World(_session.Profile, b, plan.BaseAltitude + 2.5f), yaw, new Vector3(7f, 5f, 9f));
            SelectionColliders.Box(group, "Top station", SelectionColliders.World(_session.Profile, t, plan.TopAltitude + 2.5f), yaw, new Vector3(7f, 5f, 9f));
            var cable = new List<Vector3> { SelectionColliders.World(_session.Profile, b, plan.BaseWheel.y) };
            for (var i = 0; i < plan.Poles.Length; i++)
            {
                var p = plan.Poles[i];
                var foot = SelectionColliders.World(_session.Profile, p.Position, p.GroundAltitude);
                var head = SelectionColliders.World(_session.Profile, p.Position, p.CableAltitude);
                SelectionColliders.Capsule(group, "Pole " + (i + 1), foot, head, MastRadius);
                cable.Add(head);
            }

            cable.Add(SelectionColliders.World(_session.Profile, t, plan.TopWheel.y));
            Spans(group, cable);
            return group;
        }

        private WorldSelectable BuildCable(int id, float2 b, float2 t, IReadOnlyList<(float Along, float Altitude)> supports,
            Simulation.Terrain.HeightField field)
        {
            var group = SelectionColliders.Group(transform, "Lift " + id + " picks", SelectionKind.Lift, id);
            var dir = math.normalizesafe(t - b, new float2(0f, 1f));
            var yaw = math.degrees(math.atan2(dir.x, dir.y));
            float Ground(float2 p) => field != null ? field.AltitudeAt(p.x, p.y) : 0f;
            SelectionColliders.Box(group, "Base station", SelectionColliders.World(_session.Profile, b, Ground(b) + 4f), yaw, new Vector3(10f, 8f, 16f));
            SelectionColliders.Box(group, "Top station", SelectionColliders.World(_session.Profile, t, Ground(t) + 4f), yaw, new Vector3(10f, 8f, 16f));
            var cable = new List<Vector3>();
            for (var i = 0; i < supports.Count; i++)
            {
                var p = b + dir * supports[i].Along;
                var head = SelectionColliders.World(_session.Profile, p, supports[i].Altitude);
                cable.Add(head);
                if (i > 0 && i < supports.Count - 1)
                {
                    SelectionColliders.Capsule(group, "Tower " + i, SelectionColliders.World(_session.Profile, p, Ground(p)), head, MastRadius);
                }
            }

            Spans(group, cable);
            return group;
        }

        private static void Spans(WorldSelectable group, List<Vector3> points)
        {
            for (var i = 1; i < points.Count; i++)
            {
                SelectionColliders.Capsule(group, "Span " + i, points[i - 1], points[i], CableRadius);
            }
        }
    }
}
