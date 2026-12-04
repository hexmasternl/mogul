using System;
using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>
    /// Feeds the game's visitors to <see cref="VisitorRenderer"/> (game-play-visitor-spawning 7.2): every visitor
    /// outside (walking, queueing, riding, skiing, stuck, leaving) at its position interpolated between the last two
    /// simulation steps, on the ground, facing where it moves, with a pose for its state and its appearance's character
    /// and colours. Visitors in their accommodation or a venue are not drawn. The SimulationRunner adds one to itself.
    /// </summary>
    public sealed class VisitorRenderSource : MonoBehaviour, IVisitorRenderSource
    {
        private readonly Dictionary<int, (ulong Seed, VisitorAppearance Look, int Character)> _looks =
            new Dictionary<int, (ulong, VisitorAppearance, int)>();

        private readonly Dictionary<int, float> _yaw = new Dictionary<int, float>();
        private readonly Dictionary<string, int> _clips = new Dictionary<string, int>();
        private readonly HashSet<int> _towLifts = new HashSet<int>();
        private readonly HashSet<int> _chairLifts = new HashSet<int>();
        private VisitorRenderInstance[] _items = new VisitorRenderInstance[64];
        private VisitorRenderer _renderer;
        private VisitorCharacterSet _set;
        private bool _triedAssets;
        private SimulationRunner _runner;

        public int Count { get; private set; }

        public ReadOnlySpan<VisitorRenderInstance> Instances => new ReadOnlySpan<VisitorRenderInstance>(_items, 0, Count);

        /// <summary>The ids drawn this frame, in order (for tests).</summary>
        public IEnumerable<int> DrawnIds
        {
            get
            {
                for (var i = 0; i < Count; i++)
                {
                    yield return _items[i].Id;
                }
            }
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>CPU time of the last frame's <see cref="Fill"/> and draw call, in milliseconds (for profiling).</summary>
        public double LastFrameMilliseconds { get; private set; }

        private readonly System.Diagnostics.Stopwatch _watch = new System.Diagnostics.Stopwatch();

        private void LateUpdate()
        {
            _watch.Restart();
            Fill();
            if (Count > 0 && _renderer != null)
            {
                _renderer.Draw(Camera.main, Time.time);
            }

            LastFrameMilliseconds = _watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Builds this frame's instances from the session's visitors.</summary>
        public void Fill()
        {
            Count = 0;
            if (_runner == null)
            {
                _runner = GetComponent<SimulationRunner>() ?? SimulationRunner.Current;
            }

            var session = _runner != null ? _runner.Session : null;
            if (session == null || session.Visitors.Registry.Count == 0)
            {
                return;
            }

            EnsureAssets();
            var alpha = Mathf.Clamp01(_runner.Alpha);
            var field = session.Field;
            IndexLifts(session);
            foreach (var v in session.Visitors.Registry.All)
            {
                if (!v.IsOutside)
                {
                    continue;
                }

                var p = math.lerp(v.PreviousPosition, v.Position, alpha);
                var move = v.Position - v.PreviousPosition;
                if (math.lengthsq(move) > 1e-6f)
                {
                    _yaw[v.Id] = math.atan2(move.x, move.y);
                }

                _yaw.TryGetValue(v.Id, out var yaw);
                var look = Look(v);
                var ground = field != null ? field.AltitudeAt(p.x, p.y) : 0f;
                if (Count == _items.Length)
                {
                    Array.Resize(ref _items, _items.Length * 2);
                }

                _items[Count++] = new VisitorRenderInstance
                {
                    Id = v.Id,
                    Position = new Vector3(p.x, BaseMapLoader.WorldY(ground), p.y),
                    Yaw = yaw,
                    HeightScale = look.Look.HeightScale,
                    Character = look.Character,
                    Clip = Clip(PoseOf(v, session), v.Sport),
                    Colours = look.Look.PackedColours,
                    Turn = v.State == VisitorState.Skiing ? math.clamp(v.Offset, -1f, 1f) * 0.3f : 0f,
                    Mirror = false,
                };
            }
        }

        private string PoseOf(Visitor v, GameSession session)
        {
            switch (v.State)
            {
                case VisitorState.Skiing:
                    return "Run_Straight";
                case VisitorState.Queueing:
                case VisitorState.Stuck:
                    return "Stand_Hold";
                case VisitorState.Riding:
                {
                    var edge = session.Visitors.Network.Edge(v.Edge);
                    var lift = edge?.RefId ?? -1;
                    return _chairLifts.Contains(lift) ? "Ride_Chair" : _towLifts.Contains(lift) ? "Ride_TBar" : "Ride_Chair";
                }

                default:
                    return "Walk_Carry";
            }
        }

        private void IndexLifts(GameSession session)
        {
            _towLifts.Clear();
            _chairLifts.Clear();
            foreach (var l in session.Lifts.TowLifts)
            {
                _towLifts.Add(l.Id);
            }

            foreach (var l in session.Lifts.ChairLifts)
            {
                _chairLifts.Add(l.Id);
            }

            foreach (var l in session.Lifts.DetachableLifts)
            {
                _chairLifts.Add(l.Id);
            }
        }

        private (ulong Seed, VisitorAppearance Look, int Character) Look(Visitor v)
        {
            if (_looks.TryGetValue(v.Id, out var cached) && cached.Seed == v.AppearanceSeed)
            {
                return cached;
            }

            var look = v.Appearance;
            var character = _set != null ? math.max(0, _set.IndexOf(look.CharacterId)) : 0;
            cached = (v.AppearanceSeed, look, character);
            _looks[v.Id] = cached;
            return cached;
        }

        private int Clip(string pose, VisitorSport sport)
        {
            var key = pose + (sport == VisitorSport.Snowboard ? "_Board" : "_Ski");
            if (_clips.TryGetValue(key, out var clip))
            {
                return clip;
            }

            clip = 0;
            if (_set != null && _set.Bones != null)
            {
                clip = _set.Bones.IndexOf(key, VisitorSex.Male);
                if (clip < 0)
                {
                    clip = math.max(0, _set.Bones.IndexOf(pose, VisitorSex.Male));
                }
            }

            _clips[key] = clip;
            return clip;
        }

        private void EnsureAssets()
        {
            if (_triedAssets)
            {
                return;
            }

            _triedAssets = true;
            var assets = VisitorRenderAssets.Load();
            if (assets == null)
            {
                return;
            }

            _set = assets.CharacterSet;
            if (SystemInfo.supportsComputeShaders)
            {
                _renderer = assets.CreateRenderer();
                if (_renderer != null)
                {
                    _renderer.Source = this;
                }
            }
        }

        private void OnDestroy()
        {
            _renderer?.Dispose();
            _renderer = null;
        }
    }
}
