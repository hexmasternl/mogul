using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Saving;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Saving lift upgrades and works (game-play-lift-upgrades design §7, format 22): each lift's fitted upgrade ids and
    /// kept name, and each lift's works with its phase, work time and a replacement's stored plan.
    /// </summary>
    public sealed partial class GameSession
    {
        private void CaptureLiftUpgrades(SaveSnapshot s)
        {
            foreach (var id in LiftUpgrades.LiftIds.Concat(LiftUpgrades.NamedLiftIds).Distinct().OrderBy(i => i))
            {
                s.LiftUpgrades.Add(new LiftUpgradeSnapshot
                {
                    LiftId = id,
                    UpgradeIds = LiftUpgrades.FittedOn(id).ToList(),
                    Name = LiftUpgrades.NameOf(id),
                });
            }

            foreach (var job in LiftWorks.All)
            {
                var plan = job.Replacement;
                s.LiftWorks.Add(new LiftWorksSnapshot
                {
                    LiftId = job.LiftId,
                    Kind = job.Kind.ToString(),
                    UpgradeId = job.UpgradeId,
                    Replace = plan == null ? null : new LiftReplacePlanSnapshot
                    {
                        TargetTypeId = plan.TargetTypeId,
                        Base = new Vec2 { X = plan.Base.x, Y = plan.Base.y },
                        Top = new Vec2 { X = plan.Top.x, Y = plan.Top.y },
                        Towers = plan.Towers.ToList(),
                        MidAlong = float.IsNaN(plan.MidAlong) ? (float?)null : plan.MidAlong,
                        Price = plan.Price,
                    },
                    Phase = job.Phase.ToString(),
                    TotalSeconds = job.TotalSeconds,
                    SecondsLeft = job.SecondsLeft,
                });
            }
        }

        /// <summary>Puts the fitted upgrades and kept names back; runs before the lifts are built so they are built with them.</summary>
        private void RestoreLiftUpgrades(SaveSnapshot snapshot)
        {
            foreach (var u in (snapshot.LiftUpgrades ?? new List<LiftUpgradeSnapshot>()).OrderBy(u => u.LiftId))
            {
                LiftUpgrades.Restore(u.LiftId, (u.UpgradeIds ?? new List<string>()).Where(id => LiftUpgradeCatalogue.TryGet(id, out _)), u.Name);
            }
        }

        /// <summary>Puts the works back as saved (after the lifts and maintenance); jobs of unknown lifts are dropped.</summary>
        private void RestoreLiftWorks(SaveSnapshot snapshot)
        {
            foreach (var w in (snapshot.LiftWorks ?? new List<LiftWorksSnapshot>()).OrderBy(w => w.LiftId))
            {
                if (Lifts.TypeIdOf(w.LiftId) == null || !Enum.TryParse<LiftWorksKind>(w.Kind, out var kind))
                {
                    continue;
                }

                var job = new LiftWorksJob(w.LiftId, kind, w.UpgradeId, w.TotalSeconds)
                {
                    Phase = Enum.TryParse<LiftWorksPhase>(w.Phase, out var phase) ? phase : LiftWorksPhase.Working,
                    SecondsLeft = Math.Max(0L, Math.Min(w.SecondsLeft, w.TotalSeconds)),
                };
                if (w.Replace != null && !string.IsNullOrEmpty(w.Replace.TargetTypeId))
                {
                    var r = w.Replace;
                    job.Replacement = new LiftReplacePlan(r.TargetTypeId, new float2(r.Base.X, r.Base.Y), new float2(r.Top.X, r.Top.Y),
                        r.Towers, r.MidAlong ?? float.NaN, r.Price);
                }

                if (kind == LiftWorksKind.Replacement && job.Replacement == null
                    || kind == LiftWorksKind.Upgrade && !LiftUpgradeCatalogue.TryGet(w.UpgradeId, out _))
                {
                    continue;
                }

                LiftWorks.Add(job);
            }
        }
    }
}
