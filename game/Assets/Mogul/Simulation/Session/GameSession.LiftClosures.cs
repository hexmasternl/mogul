using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Lifts closed by the player (lift-closures spec, game-play-close-lift design §1–§4): a closed lift boards nobody, runs
    /// on until its riders are off, stops and stays stopped until the player opens it again. Closing and opening are
    /// commands, so they take effect at once, also while the game is paused.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>The lifts closed by the player, by id (saved).</summary>
        private readonly SortedSet<int> _closedByPlayer = new SortedSet<int>();

        /// <summary>Raised with the lift id when the player closes or opens a lift.</summary>
        public event Action<int> LiftClosureChanged;

        /// <summary>The lifts closed by the player, by id.</summary>
        public IReadOnlyCollection<int> ClosedLifts => _closedByPlayer;

        /// <summary>Whether lift <paramref name="liftId"/> is closed by the player.</summary>
        public bool IsClosedByPlayer(int liftId) => _closedByPlayer.Count > 0 && _closedByPlayer.Contains(liftId);

        /// <summary>
        /// Closes lift <paramref name="liftId"/> (lift-closures "The player closes and opens a lift"): false when the lift is
        /// unknown, under works or already closed.
        /// </summary>
        public bool CloseLift(int liftId)
        {
            if (Lifts.TypeIdOf(liftId) == null || LiftWorks.HasWorks(liftId) || !_closedByPlayer.Add(liftId))
            {
                return false;
            }

            // The queue closes at once on every leg (lift-closures "Closing clears the queue"): its visitors choose again.
            _emptyingLifts.Remove(liftId);
            var now = Calendar.GameSeconds;
            foreach (var id in NetworkLiftIds(liftId))
            {
                Visitors.CloseQueue(VisitorWorld, id, now);
            }

            // Nobody on it: it stops at once with its normal smooth stop ("A closing lift winds down"); else the gate
            // stops it once the last rider is off.
            if (!HasFault(liftId))
            {
                var lift = Maintenance.ConditionOf(liftId)?.Lift;
                if (lift != null)
                {
                    StepClosedLift(lift, liftId);
                }
            }

            LiftClosureChanged?.Invoke(liftId);
            return true;
        }

        /// <summary>Whether the visitors' lift <paramref name="networkLiftId"/> has its queue closed for works or by the player.</summary>
        private bool IsQueueClosed(int networkLiftId) =>
            IsQueueClosedForWorks(networkLiftId) || _closedByPlayer.Count > 0 && _closedByPlayer.Contains(LiftOfNetworkId(networkLiftId));

        /// <summary>Opens lift <paramref name="liftId"/> the player closed (lift-closures "Opening a lift"): false when it was not closed.</summary>
        public bool OpenLift(int liftId)
        {
            if (!_closedByPlayer.Remove(liftId))
            {
                return false;
            }

            // The next gate step treats it as any able lift (design §4): a stopped one starts inside the hours (also one
            // that stopped for a fault while closed), a still-running one keeps running and boards again; outside the
            // hours the gate stops or empties it as usual. Its queue opens with the closure gone.
            var lift = Maintenance.ConditionOf(liftId)?.Lift;
            if (lift != null && !lift.IsDriveOn)
            {
                _stoppedForHours.Add(liftId);
            }

            LiftClosureChanged?.Invoke(liftId);
            return true;
        }

        /// <summary>
        /// Puts the saved closed lifts back (format 44); null (an older save): no lift closed. Unknown lift ids are dropped.
        /// A closed lift with riders keeps winding down: the gate stops it once they are off.
        /// </summary>
        private void RestoreClosedLifts(IEnumerable<int> liftIds)
        {
            _closedByPlayer.Clear();
            if (liftIds == null)
            {
                return;
            }

            foreach (var id in liftIds)
            {
                if (Lifts.TypeIdOf(id) != null)
                {
                    _closedByPlayer.Add(id);
                }
            }
        }

        /// <summary>A demolished lift is no longer closed.</summary>
        private void ForgetClosure(int liftId) => _closedByPlayer.Remove(liftId);

        /// <summary>
        /// Whether lift <paramref name="liftId"/> has a fault that keeps it stopped: broken down or closed for safety, not
        /// allowed to run by its certificate, or under works (lift-opening-hours "Lifts open at opening time").
        /// </summary>
        public bool HasFault(int liftId)
        {
            var c = Maintenance.ConditionOf(liftId);
            return c == null || c.Status != Mogul.Simulation.Maintenance.LiftStatus.Running || !Inspections.MayRun(liftId)
                || LiftWorks.HasWorks(liftId);
        }

        /// <summary>
        /// One gate step of a lift closed by the player and free of faults (design §3): it runs on while riders are on it
        /// and stops with its normal smooth stop once they are off; the hours gate starts it again once it is opened.
        /// </summary>
        private void StepClosedLift(Mogul.Simulation.Maintenance.MaintainedLift lift, int liftId)
        {
            if (lift.IsDriveOn && RidersOn(liftId) == 0)
            {
                StopForHours(lift, liftId);
            }
        }

        /// <summary>The player-closure state of a closed lift: closing while its drive runs with riders on it, else closed.</summary>
        private Mogul.Simulation.Visitors.LiftOperatingState ClosureStateOf(int liftId)
        {
            var lift = Maintenance.ConditionOf(liftId)?.Lift;
            return lift != null && lift.IsDriveOn && RidersOn(liftId) > 0
                ? Mogul.Simulation.Visitors.LiftOperatingState.ClosingByPlayer
                : Mogul.Simulation.Visitors.LiftOperatingState.ClosedByPlayer;
        }
    }
}
