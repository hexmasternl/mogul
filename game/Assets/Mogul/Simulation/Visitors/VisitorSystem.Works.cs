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
