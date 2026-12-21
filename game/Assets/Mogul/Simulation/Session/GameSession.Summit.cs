using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Summit lifts and the Summit view mark (summit-stations, cable car design §6): derived from the built lifts and
    /// venues whenever asked, so they follow every build and load; only whether a summit lift was ever built is saved,
    /// so the first-summit-lift event is raised once per game.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Raised the first time in a game that a summit lift is built (never again, also not after a load).</summary>
        public event Action<int> FirstSummitLiftBuilt;

        /// <summary>Whether a summit lift has been built in this game (saved, format 20).</summary>
        public bool SummitReached { get; private set; }

        [Mogul.Simulation.Saving.NotSaved("The lift count the summit was last checked at; rebuilt from the lifts after a load.")]
        private int _summitCheckedLifts;

        /// <summary>The built lifts whose top station is a summit station, in build order, with their exits.</summary>
        public List<(int LiftId, float2 Exit)> SummitLifts() =>
            SummitStations.Summits(SummitStations.TopExits(Lifts), p => TowTerrain.AltitudeAt(p.x, p.y), Profile);

        /// <summary>Whether any built lift reaches the summit.</summary>
        public bool ReachesSummit => SummitLifts().Count > 0;

        public bool IsSummitLift(int liftId) => SummitLifts().Exists(s => s.LiftId == liftId);

        /// <summary>Whether venue <paramref name="venueId"/> is a Panorama restaurant with the Summit view mark.</summary>
        public bool HasSummitView(int venueId) =>
            SummitStations.HasSummitView(Venues.Find(venueId), SummitLifts().ConvertAll(s => s.Exit));

        /// <summary>Raises <see cref="FirstSummitLiftBuilt"/> when the first summit lift of the game stands.</summary>
        private void CheckSummit()
        {
            _summitCheckedLifts = Lifts.Count;
            if (SummitReached)
            {
                return;
            }

            var summits = SummitLifts();
            if (summits.Count == 0)
            {
                return;
            }

            SummitReached = true;
            FirstSummitLiftBuilt?.Invoke(summits[0].LiftId);
        }

        /// <summary>A lift added outside the build commands (sandboxes) is caught on the next step.</summary>
        private void CheckSummitIfLiftsChanged()
        {
            if (Lifts.Count != _summitCheckedLifts)
            {
                CheckSummit();
            }
        }

        /// <summary>After a load: the saved flag, or for an older save whether its lifts already reach the summit; no event.</summary>
        private void RestoreSummit(bool saved)
        {
            SummitReached = saved || SummitLifts().Count > 0;
            _summitCheckedLifts = Lifts.Count;
        }
    }
}
