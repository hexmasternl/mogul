using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Visitors;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Lift works (game-play-lift-upgrades design §3, lift-works spec): starting them closes the lift's queue, the lift
    /// runs until its riders are off and stops, the work time counts down in game time, and the lift reopens inside its
    /// opening hours with the upgrade fitted or the replacement built.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>
        /// The lifts' shared opening hours (lift-opening-hours spec): early queueing 08:00, opening 08:30, closing 17:30,
        /// read from the visitor tuning so every system uses one set of values.
        /// </summary>
        public LiftHours LiftHours => VisitorTuning.LiftHours ??= LiftHours.CreateDefault();

        /// <summary>The works of every lift.</summary>
        public LiftWorks LiftWorks { get; } = new LiftWorks();

        /// <summary>Raised with the lift id when a lift's works start.</summary>
        public event Action<int> LiftWorksStarted;

        /// <summary>Raised with the lift id when a lift reopens after its works (lift-works "Reopening").</summary>
        public event Action<int> LiftReopened;

        /// <summary>
        /// Raised with the lift id when a lift was taken out of the game (a replaced lift, before its successor is built
        /// under the same id): views drop it.
        /// </summary>
        public event Action<int> LiftRemoved;

        /// <summary>
        /// Starts upgrade works on lift <paramref name="liftId"/> without charging (scenarios, tests and the purchase
        /// once paid): false when the lift is unknown, already has works, or the upgrade does not fit, is fitted or
        /// needs another upgrade first.
        /// </summary>
        public bool StartUpgradeWorks(int liftId, string upgradeId)
        {
            var typeId = Lifts.TypeIdOf(liftId);
            if (typeId == null || LiftWorks.HasWorks(liftId) || !LiftUpgradeCatalogue.TryGet(upgradeId, out var upgrade)
                || !upgrade.FitsFamily(LiftFamilyOf.Get(typeId)) || LiftUpgrades.IsFitted(liftId, upgradeId)
                || (upgrade.NeedsId != null && !LiftUpgrades.IsFitted(liftId, upgrade.NeedsId)))
            {
                return false;
            }

            StartWorks(new LiftWorksJob(liftId, LiftWorksKind.Upgrade, upgradeId, upgrade.WorkDays * LiftWorksJob.SecondsPerDay));
            return true;
        }

        /// <summary>
        /// Starts <paramref name="job"/> (lift-works "Starting works"): the queue closes at once; a running lift empties
        /// its line first, a stopped one starts the work time at once.
        /// </summary>
        internal void StartWorks(LiftWorksJob job)
        {
            if (!LiftWorks.Add(job))
            {
                return;
            }

            if (job.Kind == LiftWorksKind.Replacement || job.Kind == LiftWorksKind.Demolition)
            {
                Maintenance.CancelJobsFor(job.LiftId);
            }

            var now = Calendar.GameSeconds;
            foreach (var id in NetworkLiftIds(job.LiftId))
            {
                Visitors.CloseQueue(VisitorWorld, id, now);
            }

            var lift = Maintenance.ConditionOf(job.LiftId)?.Lift;
            job.Phase = lift != null && lift.IsDriveOn ? LiftWorksPhase.Emptying : LiftWorksPhase.Working;
            if (job.Phase == LiftWorksPhase.Emptying && RidersOn(job.LiftId) == 0)
            {
                lift.Stop();
                job.Phase = LiftWorksPhase.Working;
            }

            LiftWorks.RaiseChanged();
            LiftWorksStarted?.Invoke(job.LiftId);
        }

        /// <summary>The visitors riding lift <paramref name="liftId"/> now (any leg of a gondola).</summary>
        public int RidersOn(int liftId)
        {
            var n = 0;
            foreach (var v in Visitors.Registry.All)
            {
                if (v.State == VisitorState.Riding && v.LiftId >= 0 && LiftOfNetworkId(v.LiftId) == liftId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>The ids the visitors know lift <paramref name="liftId"/> by: a gondola's legs, else the lift id.</summary>
        private IEnumerable<int> NetworkLiftIds(int liftId)
        {
            var gondola = Lifts.FindGondolaLift(liftId);
            return gondola != null ? GondolaLegs.IdsOf(gondola) : new[] { liftId };
        }

        /// <summary>The lift a visitor network lift id belongs to (a gondola leg's gondola).</summary>
        private static int LiftOfNetworkId(int networkLiftId) =>
            GondolaLegs.TryDecode(networkLiftId, out var gondolaId, out _, out _) ? gondolaId : networkLiftId;

        /// <summary>Whether the visitors' lift <paramref name="networkLiftId"/> has its queue closed for works.</summary>
        private bool IsQueueClosedForWorks(int networkLiftId) => LiftWorks.Count > 0 && LiftWorks.IsUnderWorks(LiftOfNetworkId(networkLiftId));

        /// <summary>One step of every lift's works, in ascending lift id (after the visitors moved).</summary>
        private void StepLiftWorks(long before, long now)
        {
            if (LiftWorks.Count == 0)
            {
                return;
            }

            foreach (var job in LiftWorks.All.ToList())
            {
                if (job.Kind == LiftWorksKind.Demolition)
                {
                    if (job.Phase != LiftWorksPhase.Emptying || RidersOn(job.LiftId) == 0)
                    {
                        FinishLiftDemolition(job.LiftId); // empty (or stopped): it goes now (structure-demolition "Riders finish")
                    }

                    continue;
                }

                switch (job.Phase)
                {
                    case LiftWorksPhase.Emptying:
                        if (RidersOn(job.LiftId) == 0)
                        {
                            Maintenance.ConditionOf(job.LiftId)?.Lift.Stop();
                            job.Phase = LiftWorksPhase.Working; // the work time counts from now
                            LiftWorks.RaiseChanged();
                        }

                        break;

                    case LiftWorksPhase.Working:
                        var days = job.DaysLeft;
                        job.SecondsLeft = Math.Max(0L, job.SecondsLeft - (now - before));
                        if (job.SecondsLeft == 0)
                        {
                            FinishWorks(job, now);
                        }
                        else if (job.DaysLeft != days)
                        {
                            LiftWorks.RaiseChanged();
                        }

                        break;

                    case LiftWorksPhase.Reopening:
                        if (LiftHours.IsOpen(now))
                        {
                            Reopen(job);
                        }

                        break;
                }
            }
        }

        /// <summary>The work time has passed: the upgrade takes effect or the replacement is built, then the lift reopens.</summary>
        private void FinishWorks(LiftWorksJob job, long now)
        {
            if (job.Kind == LiftWorksKind.Upgrade)
            {
                if (LiftUpgrades.Fit(job.LiftId, job.UpgradeId))
                {
                    ApplyUpgrades(job.LiftId); // the loop is rebuilt while the lift is stopped and empty (design §2)
                }
            }
            else
            {
                FinishReplacement(job);
            }

            // Inside the hours it reopens now; after closing it restarts late only for visitors still queued or riding
            // (lift-opening-hours "Late restart"; the hours gate then empties it), otherwise it opens at the next opening.
            if (LiftHours.IsOpen(now) || LiftHours.IsAfterClosing(now) && VisitorsAtLift(job.LiftId) > 0)
            {
                Reopen(job);
            }
            else
            {
                job.Phase = LiftWorksPhase.Reopening;
                LiftWorks.RaiseChanged();
            }
        }

        /// <summary>The lift opens: it starts when its condition lets it run, and its queue opens again.</summary>
        private void Reopen(LiftWorksJob job)
        {
            LiftWorks.Remove(job.LiftId);
            var c = Maintenance.ConditionOf(job.LiftId);
            if (c != null && c.Status == Mogul.Simulation.Maintenance.LiftStatus.Running && Inspections.MayRun(job.LiftId)
                && !IsClosedByPlayer(job.LiftId))
            {
                c.Lift.Start();
            }

            LiftReopened?.Invoke(job.LiftId);
        }

        /// <summary>Builds a replacement from its stored plan (game-play-lift-upgrades task 5.3).</summary>
        partial void FinishReplacement(LiftWorksJob job);
    }
}
