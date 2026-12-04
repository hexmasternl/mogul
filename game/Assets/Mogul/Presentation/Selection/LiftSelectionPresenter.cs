using System.Collections.Generic;
using Mogul.Presentation.Session;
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
                _session = session;
            }

            if (session == null)
            {
                return;
            }

            var lifts = session.Lifts;
            if (lifts.TowLifts.Count + lifts.ChairLifts.Count + lifts.DetachableLifts.Count == _groups.Count)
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

            Physics.SyncTransforms();
        }

        private WorldSelectable Build(TowLift lift)
        {
            var plan = lift.Plan;
            var group = SelectionColliders.Group(transform, "Lift " + lift.Id + " picks", SelectionKind.Lift, lift.Id);
            var b = plan.Request.Base;
            var t = plan.Request.Top;
            var yaw = math.degrees(math.atan2(t.x - b.x, t.y - b.y));
            SelectionColliders.Box(group, "Base station", SelectionColliders.World(b, plan.BaseAltitude + 2.5f), yaw, new Vector3(7f, 5f, 9f));
            SelectionColliders.Box(group, "Top station", SelectionColliders.World(t, plan.TopAltitude + 2.5f), yaw, new Vector3(7f, 5f, 9f));
            var cable = new List<Vector3> { SelectionColliders.World(b, plan.BaseWheel.y) };
            for (var i = 0; i < plan.Poles.Length; i++)
            {
                var p = plan.Poles[i];
                var foot = SelectionColliders.World(p.Position, p.GroundAltitude);
                var head = SelectionColliders.World(p.Position, p.CableAltitude);
                SelectionColliders.Capsule(group, "Pole " + (i + 1), foot, head, MastRadius);
                cable.Add(head);
            }

            cable.Add(SelectionColliders.World(t, plan.TopWheel.y));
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
            SelectionColliders.Box(group, "Base station", SelectionColliders.World(b, Ground(b) + 4f), yaw, new Vector3(10f, 8f, 16f));
            SelectionColliders.Box(group, "Top station", SelectionColliders.World(t, Ground(t) + 4f), yaw, new Vector3(10f, 8f, 16f));
            var cable = new List<Vector3>();
            for (var i = 0; i < supports.Count; i++)
            {
                var p = b + dir * supports[i].Along;
                var head = SelectionColliders.World(p, supports[i].Altitude);
                cable.Add(head);
                if (i > 0 && i < supports.Count - 1)
                {
                    SelectionColliders.Capsule(group, "Tower " + i, SelectionColliders.World(p, Ground(p)), head, MastRadius);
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
