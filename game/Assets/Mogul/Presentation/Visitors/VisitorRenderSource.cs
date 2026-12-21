using System;
using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services.FoodAndDrink;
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
    /// Riders are drawn on their carrier as the lift view placed it this frame (game-play-real-time-motion design §3),
    /// so this runs after the lift views.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class VisitorRenderSource : MonoBehaviour, IVisitorRenderSource
    {
        private readonly Dictionary<int, (ulong Seed, VisitorAppearance Look, int Character)> _looks =
            new Dictionary<int, (ulong, VisitorAppearance, int)>();

        private readonly Dictionary<int, float> _yaw = new Dictionary<int, float>();
        private readonly Dictionary<string, int> _clips = new Dictionary<string, int>();
        private readonly HashSet<int> _towLifts = new HashSet<int>();
        private readonly HashSet<int> _chairLifts = new HashSet<int>();
        private readonly HashSet<int> _buttonLifts = new HashSet<int>();
        private readonly Dictionary<long, int> _places = new Dictionary<long, int>();
        private readonly Dictionary<int, Vector3> _ridingPoints = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, int> _terraceCounts = new Dictionary<int, int>();
        private VisitorRenderInstance[] _items = new VisitorRenderInstance[64];
        private readonly Mogul.Presentation.Staff.StaffRenderSource _staff = new Mogul.Presentation.Staff.StaffRenderSource();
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

        /// <summary>The world point rider <paramref name="visitorId"/> held on their carrier in the last <see cref="Fill"/> (tests).</summary>
        public bool TryRidingPoint(int visitorId, out Vector3 point) => _ridingPoints.TryGetValue(visitorId, out point);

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
            if (session == null)
            {
                return;
            }

            EnsureAssets();
            FillVisitors(session);

            // Staff (instructors, mechanics) after the visitors, on the same draw path (game-art-detail-staff-uniforms 2.2).
            _staff.Fill(_set);
            var count = Count;
            _staff.AppendTo(ref _items, ref count);
            Count = count;
        }

        private void FillVisitors(GameSession session)
        {
            if (session.Visitors.Registry.Count == 0)
            {
                return;
            }

            var alpha = Mathf.Clamp01(_runner.Alpha);
            var field = session.Field;
            IndexLifts(session);
            _places.Clear();
            _ridingPoints.Clear();
            _terraceCounts.Clear();
            foreach (var v in session.Visitors.Registry.All)
            {
                if (v.State == VisitorState.InVenue)
                {
                    if (TryTerrace(v, session, out var guest))
                    {
                        Add(guest);
                    }

                    continue;
                }

                if (v.State is VisitorState.Injured or VisitorState.Carried)
                {
                    if (TryCasualty(v, session, alpha, out var casualty))
                    {
                        Add(casualty);
                    }

                    continue;
                }

                if (!v.IsOutside)
                {
                    continue;
                }

                if (TryRider(v, out var rider))
                {
                    Add(rider);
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
                Add(new VisitorRenderInstance
                {
                    Id = v.Id,
                    Position = new Vector3(p.x, session.Profile.ToWorldY(ground), p.y),
                    Yaw = yaw,
                    HeightScale = look.Look.HeightScale,
                    Character = look.Character,
                    Clip = Clip(PoseOf(v, session), v.Sport),
                    Colours = look.Look.PackedColours,
                    Turn = v.State == VisitorState.Skiing ? math.clamp(v.Offset, -1f, 1f) * 0.3f : 0f,
                    Mirror = false,
                });
            }
        }

        private void Add(in VisitorRenderInstance item)
        {
            if (Count == _items.Length)
            {
                Array.Resize(ref _items, _items.Length * 2);
            }

            _items[Count++] = item;
        }

        /// <summary>
        /// A partygoer on a slopeside terrace (game-play-food-drink-catalogue-expansion 6.3): on a seeded spot of the deck,
        /// facing the building, in a dancing or drinking pose without gear; up to the terrace places are drawn, the
        /// rest are indoors and hidden. <paramref name="drawnSoFar"/> counts the venue's guests already placed.
        /// </summary>
        public static bool TryTerracePlace(Visitor v, BuiltVenue venue, int drawnSoFar, out float2 spot, out float yaw, out string pose)
        {
            spot = default;
            yaw = 0f;
            pose = null;
            if (v.State != VisitorState.InVenue || v.VenueStop != VisitorSystem.StopParty || venue == null || !venue.Position.HasValue
                || !venue.Design.HasTerrace || drawnSoFar >= venue.Design.TerracePlaces)
            {
                return false;
            }

            var centre = venue.Position.Value;
            spot = VenueTerraceSpots.Spot(venue.Design, centre, venue.YawDegrees, v.Id);
            yaw = VenueTerraceSpots.FacingYaw(spot, centre);
            pose = VenueTerraceSpots.PoseOf(v.Id);
            return true;
        }

        private bool TryTerrace(Visitor v, GameSession session, out VisitorRenderInstance item)
        {
            item = default;
            if (v.VenueStop != VisitorSystem.StopParty)
            {
                return false;
            }

            var venue = session.Venues.Find(v.VenueId);
            _terraceCounts.TryGetValue(v.VenueId, out var drawn);
            if (!TryTerracePlace(v, venue, drawn, out var spot, out var yaw, out var pose))
            {
                return false;
            }

            _terraceCounts[v.VenueId] = drawn + 1;
            var look = Look(v);
            var floor = venue.FloorHeight > 0f ? venue.FloorHeight : session.Field != null ? session.Field.AltitudeAt(spot.x, spot.y) : 0f;
            item = new VisitorRenderInstance
            {
                Id = v.Id,
                Position = new Vector3(spot.x, session.Profile.ToWorldY(floor), spot.y),
                Yaw = yaw,
                HeightScale = look.Look.HeightScale,
                Character = look.Character,
                Clip = Clip(pose, v.Sport),
                Colours = look.Look.PackedColours,
                Turn = 0f,
                Mirror = false,
            };
            return true;
        }

        /// <summary>
        /// The pose of an injured skier (game-play-ski-patrol-rescue task 4.2). The figure library has no lying clip and
        /// the instance has no roll, so a casualty sits: down in the snow where they fell, or on the patroller's sled.
        /// </summary>
        public const string CasualtyPose = "Rest_Sit";

        /// <summary>How far below the ground the sitting clip's origin goes for a skier down in the snow, metres.</summary>
        public const float SitInSnowDepth = 0.4f;

        /// <summary>An injured skier: sitting in the snow where they fell, or on the sled of the patroller bringing them in.</summary>
        private bool TryCasualty(Visitor v, GameSession session, float alpha, out VisitorRenderInstance item)
        {
            item = default;
            Vector3 position;
            float yaw;
            if (v.State == VisitorState.Carried)
            {
                if (!Mogul.Presentation.Rescue.PatrollerPresenter.TryPatientPlace(session, v.Id, alpha, out position, out yaw))
                {
                    return false;
                }
            }
            else
            {
                var ground = session.Field != null ? session.Field.AltitudeAt(v.Position.x, v.Position.y) : 0f;
                position = new Vector3(v.Position.x, session.Profile.ToWorldY(ground) - SitInSnowDepth, v.Position.y);
                _yaw.TryGetValue(v.Id, out yaw);
            }

            var look = Look(v);
            item = new VisitorRenderInstance
            {
                Id = v.Id,
                Position = position,
                Yaw = yaw,
                HeightScale = look.Look.HeightScale,
                Character = look.Character,
                Clip = Clip(CasualtyPose, v.Sport),
                Colours = look.Look.PackedColours,
                Turn = 0f,
                Mirror = false,
            };
            return true;
        }

        /// <summary>A rider on a carrier of a drawn lift: placed on the carrier's riding point or seat, in the lift's pose.</summary>
        private bool TryRider(Visitor v, out VisitorRenderInstance item)
        {
            item = default;
            if (v.State != VisitorState.Riding || v.LiftId < 0 || v.Carrier < 0 || !LiftRiderAnchors.TryGet(v.LiftId, out var anchor))
            {
                return false;
            }

            var key = ((long)v.LiftId << 32) | (uint)v.Carrier;
            _places.TryGetValue(key, out var place);
            _places[key] = place + 1;
            var look = Look(v);
            if (!anchor.TryPlace(v.Carrier, place, v.Sport, look.Look.HeightScale, out var placed))
            {
                return false;
            }

            _ridingPoints[v.Id] = placed.RidingPoint;
            item = new VisitorRenderInstance
            {
                Id = v.Id,
                Position = placed.Origin,
                Yaw = placed.Yaw,
                HeightScale = placed.HeightScale,
                Character = look.Character,
                Clip = Clip(anchor.RidePose, v.Sport),
                Colours = look.Look.PackedColours,
                Turn = 0f,
                Mirror = placed.Mirror,
            };
            return true;
        }

        /// <summary>The clip pose of a visitor on the ground; a glide through a zone is drawn skiing (game-play-piste-lift-connections 6.2).</summary>
        public static string GroundPose(Visitor v) =>
            v.State is VisitorState.Skiing or VisitorState.InLesson || VisitorSystem.IsGliding(v) ? "Run_Straight"
            : v.State is VisitorState.Queueing or VisitorState.Stuck or VisitorState.AtBusStop ? "Stand_Hold" : "Walk_Carry";

        private string PoseOf(Visitor v, GameSession session)
        {
            switch (v.State)
            {
                case VisitorState.Skiing:
                case VisitorState.InLesson:
                    return "Run_Straight";
                case VisitorState.Queueing:
                case VisitorState.Stuck:
                    return "Stand_Hold";
                case VisitorState.Riding:
                {
                    var edge = session.Visitors.Network.Edge(v.Edge);
                    var lift = edge?.RefId ?? -1;
                    return _chairLifts.Contains(lift) ? "Ride_Chair" : _buttonLifts.Contains(lift) ? "Ride_Button" : _towLifts.Contains(lift) ? "Ride_TBar" : "Ride_Chair";
                }

                default:
                    return GroundPose(v);
            }
        }

        private void IndexLifts(GameSession session)
        {
            _towLifts.Clear();
            _chairLifts.Clear();
            _buttonLifts.Clear();
            foreach (var l in session.Lifts.TowLifts)
            {
                _towLifts.Add(l.Id);
                if (l.Type.Id == Mogul.Simulation.Lifts.Tow.TowLiftCatalogue.ButtonId)
                {
                    _buttonLifts.Add(l.Id);
                }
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
