using System.Collections.Generic;
using Mogul.Simulation.Visitors;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The lift hours gate (lift-opening-hours spec, design D2): before the lifts move each step, every lift that is able
    /// to run is started at opening time, stopped outside the hours, or kept running while it empties after closing.
    /// Faults and works keep their own stops and starts; the gate only acts on lifts that are able to run.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>The lifts emptying after closing or on a late restart (saved; everything else follows the clock).</summary>
        private readonly SortedSet<int> _emptyingLifts = new SortedSet<int>();

        /// <summary>
        /// The lifts the gate itself stopped for the hours: they start again inside the hours even when the clock jumped
        /// over the opening (a load or a test setting the calendar). Not saved: after a load the opening time starts them.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("Derived: after a load the next opening time starts every able lift.")]
        private readonly HashSet<int> _stoppedForHours = new HashSet<int>();

        /// <summary>The lifts emptying after closing or on a late restart, by id.</summary>
        public IReadOnlyCollection<int> EmptyingLifts => _emptyingLifts;

        /// <summary>Whether lift <paramref name="liftId"/> is emptying after closing or on a late restart.</summary>
        public bool IsEmptying(int liftId) => _emptyingLifts.Contains(liftId);

        /// <summary>
        /// Whether lift <paramref name="liftId"/> is able to run: not broken down or closed for safety, allowed to run by
        /// its certificate, not under works and not closed by the player (lift-opening-hours "Lifts open at opening time").
        /// A test for faults alone is <see cref="HasFault"/>.
        /// </summary>
        public bool IsAbleToRun(int liftId) => !HasFault(liftId) && !IsClosedByPlayer(liftId);

        /// <summary>Lift <paramref name="liftId"/>'s operating state now (design D2).</summary>
        public LiftOperatingState OperatingStateOf(int liftId)
        {
            if (HasFault(liftId))
            {
                return LiftOperatingState.Fault; // a fault reads before a player closure (design §2)
            }

            if (IsClosedByPlayer(liftId))
            {
                return ClosureStateOf(liftId);
            }

            if (LiftHours.IsOpen(Calendar.GameSeconds))
            {
                return LiftOperatingState.Open;
            }

            return _emptyingLifts.Contains(liftId) ? LiftOperatingState.Emptying : LiftOperatingState.ClosedForHours;
        }

        /// <summary>The visitors in lift <paramref name="liftId"/>'s queue (every leg of a gondola) plus those riding it.</summary>
        public int VisitorsAtLift(int liftId)
        {
            var n = RidersOn(liftId);
            foreach (var id in NetworkLiftIds(liftId))
            {
                if (Visitors.Queues.TryGetValue(id, out var queue))
                {
                    n += queue.Count;
                }
            }

            return n;
        }

        /// <summary>
        /// One step of the lift hours gate, after the calendar moved to <paramref name="now"/> and before the lifts move
        /// (so a lift built or restarted outside the hours never moves a tick). Lifts in ascending id.
        /// </summary>
        private void StepLiftHours(long before, long now)
        {
            Maintenance.State.Sync(Lifts);
            var hours = LiftHours;
            var open = hours.IsOpen(now);
            var opens = hours.OpensBetween(before, now);
            var afterClosing = hours.IsAfterClosing(now);
            var conditions = Maintenance.State.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                var c = conditions[i];
                var id = c.LiftId;
                if (!IsAbleToRun(id))
                {
                    _emptyingLifts.Remove(id); // a fault, works or player stop takes over; a late restart decides again
                    if (IsClosedByPlayer(id) && !HasFault(id))
                    {
                        StepClosedLift(c.Lift, id);
                    }

                    continue;
                }

                if (open)
                {
                    _emptyingLifts.Remove(id);
                    var stoppedForHours = _stoppedForHours.Remove(id);
                    if ((opens || stoppedForHours) && !c.Lift.IsDriveOn)
                    {
                        c.Lift.Start(); // the morning opening: every able lift starts smoothly
                    }

                    continue;
                }

                if (_emptyingLifts.Contains(id))
                {
                    if (VisitorsAtLift(id) == 0)
                    {
                        _emptyingLifts.Remove(id);
                        StopForHours(c.Lift, id); // empty: the normal smooth stop
                    }
                    else if (!c.Lift.IsDriveOn)
                    {
                        c.Lift.Start();
                    }

                    continue;
                }

                if (!c.Lift.IsDriveOn)
                {
                    continue; // closed for the hours and standing still
                }

                // A running lift outside the hours: the closing crossing, or a lift that was just built or became able to
                // run again (repaired, serviced, inspected, out of works). After closing it empties when visitors wait
                // or ride; otherwise, and always before opening, it stops until the next opening.
                if (afterClosing && VisitorsAtLift(id) > 0)
                {
                    _emptyingLifts.Add(id);
                }
                else
                {
                    StopForHours(c.Lift, id);
                }
            }

            if (_emptyingLifts.Count > 0)
            {
                _emptyingLifts.RemoveWhere(id => Maintenance.ConditionOf(id) == null);
            }
        }

        /// <summary>
        /// Puts the saved emptying lifts back (format 41); null (an older save): none emptying, the hours decide. Unknown
        /// lift ids are dropped.
        /// </summary>
        private void RestoreEmptyingLifts(IEnumerable<int> liftIds)
        {
            _emptyingLifts.Clear();
            _stoppedForHours.Clear();
            if (liftIds == null)
            {
                return;
            }

            foreach (var id in liftIds)
            {
                if (Lifts.TypeIdOf(id) != null)
                {
                    _emptyingLifts.Add(id);
                }
            }
        }

        private void StopForHours(Mogul.Simulation.Maintenance.MaintainedLift lift, int liftId)
        {
            lift.Stop();
            _stoppedForHours.Add(liftId);
        }
    }
}
