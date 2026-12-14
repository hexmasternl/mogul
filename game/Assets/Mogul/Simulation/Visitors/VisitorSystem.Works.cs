using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Lifts whose queue is closed for works (game-play-lift-upgrades design §3, lift-works "Starting works"): nobody
    /// boards or joins them, they count as Stopped in the lift choice, and closing a queue sends the visitors in it to
    /// choose again.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>
        /// Whether the lift with this network lift id has its queue closed; set by the session from its lift works. Null:
        /// no lift is closed.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A view of the session's lift works, which are saved there.")]
        public Func<int, bool> LiftClosed { get; set; }

        /// <summary>
        /// The lift hours state of the lift with this network lift id (game-play-lift-opening-hours design D2); set by the
        /// session. Null: every lift counts as open.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A view of the session's lift hours gate: derived from the clock, the faults and the saved emptying lifts.")]
        public Func<int, LiftOperatingState> LiftOperatingStateOf { get; set; }

        /// <summary>The lift hours state of lift <paramref name="liftId"/> (Open without a session).</summary>
        public LiftOperatingState OperatingStateOf(int liftId) => LiftOperatingStateOf?.Invoke(liftId) ?? LiftOperatingState.Open;

        /// <summary>Whether lift <paramref name="liftId"/> is able to run but stopped by the lift hours.</summary>
        public bool IsClosedForHours(int liftId) => LiftOperatingStateOf != null && LiftOperatingStateOf(liftId) == LiftOperatingState.ClosedForHours;

        /// <summary>Whether visitors may join a lift queue at <paramref name="t"/>: from early queueing up to closing.</summary>
        public bool QueuesOpenAt(double t) => Tuning.LiftHours.IsQueueingTime((long)t);

        /// <summary>Whether lift <paramref name="liftId"/>'s queue is closed for works.</summary>
        public bool IsLiftClosed(int liftId) => LiftClosed != null && LiftClosed(liftId);

        /// <summary>A lift the visitor may take: its queue is open and the visitor can get down from its top.</summary>
        private bool LiftUsable(int liftId, VisitorSkill skill) => !IsLiftClosed(liftId) && _network.LiftAllowed(liftId, skill);

        /// <summary>
        /// Closes lift <paramref name="liftId"/>'s queue at once: everyone in it leaves the queue and chooses again where
        /// they stand. Riders already on the lift ride on. The caller makes <see cref="LiftClosed"/> report the lift first.
        /// </summary>
        public void CloseQueue(IVisitorWorld world, int liftId, long now)
        {
            _world = world;
            SyncNetwork(world, now);
            _stoppedLifts.Add(liftId);
            if (!Queues.TryGetValue(liftId, out var queue) || queue.Count == 0)
            {
                return;
            }

            OnLiftStopped(liftId, false, now);

            var leaving = new List<int>(queue);
            queue.Clear();
            foreach (var id in leaving)
            {
                var v = Registry.Find(id);
                if (v == null)
                {
                    continue;
                }

                v.Route.Clear();
                v.Edge = -1;
                v.State = VisitorState.Walking;
                Decide(world, v, now);
            }
        }
    }
}
