using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Achievements
{
    /// <summary>
    /// The achievements of a running game (game-play-achievements design §4): evaluated every night after the
    /// milestones, straight after a lift, slope or building is built, and with the season-end checks at each season end.
    /// It walks the catalogue in its fixed order, offers counted values to the player profile as progress and unlocks
    /// what the profile does not have yet. Nothing is evaluated while a save is restored, without a profile, or in a
    /// game that is not eligible.
    /// </summary>
    public sealed class AchievementSystem
    {
        [Mogul.Simulation.Saving.NotSaved("The catalogue is a rule of the game.")]
        private readonly IReadOnlyList<AchievementDefinition> _catalogue;

        [Mogul.Simulation.Saving.NotSaved("Reads the session; rebuilt with it.")]
        private readonly AchievementContext _context;

        [Mogul.Simulation.Saving.NotSaved("The real clock for unlock dates; unlocks are stored in the player profile, not the save.")]
        private readonly Func<DateTime> _utcNow;

        /// <param name="utcNow">The real-world clock for unlock dates; <see cref="DateTime.UtcNow"/> when null.</param>
        public AchievementSystem(IReadOnlyList<AchievementDefinition> catalogue, AchievementContext context, Func<DateTime> utcNow = null)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>The achievements in evaluation order.</summary>
        public IReadOnlyList<AchievementDefinition> Catalogue => _catalogue;

        /// <summary>The player profile unlocks go to; null until the scene attaches one (then nothing is evaluated).</summary>
        [Mogul.Simulation.Saving.NotSaved("The player profile is an app-wide service, attached by the scene.")]
        public AchievementProfile Profile { get; private set; }

        /// <summary>
        /// Whether achievements can unlock in this game (design §6): true by default, false for a sandbox game and after the
        /// first debug cheat. Once false it never becomes true again for this game; an ineligible game unlocks nothing and
        /// raises no progress. Saved (format 48).
        /// </summary>
        public bool Enabled { get; private set; } = true;

        /// <summary>Makes this game ineligible for good (sandbox mode at the start, or a debug cheat).</summary>
        public void Disable() => Enabled = false;

        /// <summary>Puts back the saved eligibility (a restore only; an older save is eligible).</summary>
        public void RestoreEnabled(bool enabled) => Enabled = enabled;

        /// <summary>While true, <see cref="Evaluate"/> does nothing (a save being restored rebuilds its lifts through the build path).</summary>
        [Mogul.Simulation.Saving.NotSaved("Only set while a save is restored.")]
        public bool Suspended { get; set; }

        /// <summary>Evaluations that ran (for tests: none while restoring, one after).</summary>
        [Mogul.Simulation.Saving.NotSaved("A test counter.")]
        public int Evaluations { get; private set; }

        /// <summary>Raised with the achievements one evaluation unlocked, in catalogue order (never empty).</summary>
        public event Action<IReadOnlyList<AchievementDefinition>> Unlocked;

        /// <summary>
        /// Attaches the player profile and evaluates once, so a game restored before the scene attached it (or a new
        /// game) unlocks what it already meets. Attaching the same profile again changes nothing.
        /// </summary>
        public void Attach(AchievementProfile profile)
        {
            if (profile == Profile)
            {
                return;
            }

            Profile = profile;
            Evaluate();
        }

        /// <summary>
        /// Evaluates every achievement once in catalogue order; the season-end checks only with
        /// <paramref name="endedSeason"/> (the facts of the season that just ended). Counted values are offered as
        /// progress; met conditions the profile does not have yet are unlocked now, with one profile write. Returns the
        /// newly unlocked achievements in catalogue order.
        /// </summary>
        public IReadOnlyList<AchievementDefinition> Evaluate(SeasonEndFacts? endedSeason = null)
        {
            var profile = Profile;
            if (Suspended || profile == null || !Enabled)
            {
                return Array.Empty<AchievementDefinition>();
            }

            Evaluations++;
            var unlocked = new List<AchievementDefinition>();
            var now = _utcNow();
            using (profile.Batch())
            {
                foreach (var a in _catalogue)
                {
                    if (a.IsSeasonEnd && !endedSeason.HasValue)
                    {
                        continue;
                    }

                    var measure = AchievementMetrics.Measure(a, _context, endedSeason);
                    if (a.IsCounted)
                    {
                        profile.OfferProgress(a.Id, measure);
                    }

                    if (measure >= a.Target && profile.Unlock(a.Id, now))
                    {
                        unlocked.Add(a);
                    }
                }
            }

            if (unlocked.Count > 0)
            {
                Unlocked?.Invoke(unlocked);
            }

            return unlocked;
        }
    }
}
