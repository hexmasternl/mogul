using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// Piste grooming (game-play-piste-grooming design §1–§5): the grooming record of every built slope, the groomer
    /// fleet of the maintenance garages and the night run. Owned by the <see cref="GameSession"/> and stepped once per
    /// fixed step with the calendar time the step covered; pure and deterministic in game time.
    /// </summary>
    public sealed partial class GroomingSystem
    {
        [Mogul.Simulation.Saving.NotSaved("The owning session, not state.")]
        private readonly GameSession _session;

        private readonly SortedDictionary<int, SlopeGrooming> _slopes = new SortedDictionary<int, SlopeGrooming>();

        [Mogul.Simulation.Saving.NotSaved("A cache key: the network's slope version at the last sync.")]
        private int? _syncedVersion;

        public GroomingSystem(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>The grooming records in ascending slope id, brought up to date with the built slopes.</summary>
        public IEnumerable<SlopeGrooming> Slopes
        {
            get
            {
                Sync();
                return _slopes.Values;
            }
        }

        /// <summary>The grooming record of slope <paramref name="slopeId"/>; null for an unknown slope.</summary>
        public SlopeGrooming Of(int slopeId)
        {
            Sync();
            return _slopes.TryGetValue(slopeId, out var g) ? g : null;
        }

        /// <summary>Mornings passed since slope <paramref name="slopeId"/> was last groomed (0 for an unknown slope).</summary>
        public int DaysUngroomed(int slopeId)
        {
            var g = Of(slopeId);
            return g == null ? 0 : GroomingRules.DaysUngroomed(g.LastGroomedDay, _session.Calendar.GameSeconds);
        }

        /// <summary>The slope's mogul level 0–3, derived from its days ungroomed.</summary>
        public int MogulLevel(int slopeId) => GroomingRules.MogulLevel(DaysUngroomed(slopeId));

        /// <summary>The colour <paramref name="slope"/> skis as now (one harder with moguls).</summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour CurrentColour(Slope slope) =>
            GroomingRules.CurrentColour(slope.Colour, MogulLevel(slope.Id));

        /// <summary>
        /// Switches grooming of slope <paramref name="slopeId"/> on or off (slope-grooming "Grooming switch per slope");
        /// takes effect from the next run. False for an unknown slope.
        /// </summary>
        public bool SetGrooming(int slopeId, bool on)
        {
            var g = Of(slopeId);
            if (g == null)
            {
                return false;
            }

            g.GroomingOn = on;
            return true;
        }

        /// <summary>The slopes with grooming on, in the run's order (design §4), as they stand now.</summary>
        public List<GroomingCandidate> Candidates()
        {
            var list = new List<GroomingCandidate>();
            var network = _session.SlopeNetwork;
            foreach (var g in Slopes)
            {
                var slope = network.FindSlope(g.SlopeId);
                if (!g.GroomingOn || slope == null)
                {
                    continue;
                }

                var start = network.FindZone(slope.StartZoneId)?.Centre ?? slope.ControlPoints[0];
                var end = network.FindZone(slope.EndZoneId)?.Centre ?? slope.ControlPoints[slope.ControlPoints.Count - 1];
                list.Add(new GroomingCandidate(slope.Id, slope.SteepnessColour, MogulLevel(slope.Id), g.LastGroomedDay,
                    slope.Length * slope.Width / 10_000.0, start, end, LastGroomedSeconds(g)));
            }

            list.Sort(GroomingCandidate.Compare);
            return list;
        }

        /// <summary>
        /// The slope's last groomed moment (game-play-grooming-order design D1): when its last grooming ended, else its
        /// build moment, else null (00:00 on its last groomed date).
        /// </summary>
        private long? LastGroomedSeconds(SlopeGrooming g) =>
            g.GroomedAtSeconds ?? _session.BuildDates.Of(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, g.SlopeId));

        /// <summary>Starts the record of a newly built slope: grooming on, last groomed on its build day.</summary>
        public SlopeGrooming Track(Slope slope)
        {
            if (_slopes.TryGetValue(slope.Id, out var existing))
            {
                return existing;
            }

            var today = GameCalendar.DayIndexAt(_session.Calendar.GameSeconds);
            var record = new SlopeGrooming(slope.Id, slope.BuiltOnDay, slope.BuiltOnDay ?? today);
            _slopes[slope.Id] = record;
            return record;
        }

        /// <summary>
        /// Drops records of slopes that no longer exist and adds missing ones (last groomed today), matched by slope id
        /// (game-play-grooming-order design D5); skipped while the network's slope set is unchanged since the last sync.
        /// </summary>
        private void Sync()
        {
            var network = _session.SlopeNetwork;
            if (_syncedVersion == network.SlopesVersion)
            {
                return;
            }

            _syncedVersion = network.SlopesVersion;
            var ids = new HashSet<int>();
            foreach (var slope in network.Slopes)
            {
                ids.Add(slope.Id);
                Track(slope);
            }

            var gone = new List<int>();
            foreach (var id in _slopes.Keys)
            {
                if (!ids.Contains(id))
                {
                    gone.Add(id);
                }
            }

            foreach (var id in gone)
            {
                _slopes.Remove(id);
            }

            if (gone.Count > 0)
            {
                DropFromReport(ids);
            }
        }
    }
}
