using System.Collections.Generic;

namespace Mogul.Simulation.Research
{
    /// <summary>
    /// The active upgrade effects (game-research-tree design §6, research-tree spec "Upgrade effects"): one multiplier
    /// per effect key, 1.0 by default. Several effects on one key multiply. Follows only from the invented projects:
    /// rebuilt at load and updated on each invention, so nothing extra is saved.
    /// </summary>
    public sealed class ResearchEffects
    {
        private readonly Dictionary<string, double> _multipliers = new Dictionary<string, double>();

        /// <summary>The multiplier of <paramref name="key"/> (1.0 when no invented project changes it).</summary>
        public double Multiplier(string key) => key != null && _multipliers.TryGetValue(key, out var m) ? m : 1.0;

        /// <summary>The lift wear rate multiplier (<see cref="ResearchEffectKeys.LiftWearRate"/>).</summary>
        public double LiftWearRate => Multiplier(ResearchEffectKeys.LiftWearRate);

        /// <summary>The mechanic work time multiplier (<see cref="ResearchEffectKeys.MechanicWorkTime"/>).</summary>
        public double MechanicWorkTime => Multiplier(ResearchEffectKeys.MechanicWorkTime);

        /// <summary>Multiplies every groomer's hectares per hour (1.25 with Grooming basics).</summary>
        public double GroomerSpeed => Multiplier(ResearchEffectKeys.GroomerSpeed);

        /// <summary>Applies <paramref name="project"/>'s effects (it was just invented).</summary>
        public void Apply(ResearchProject project)
        {
            if (project == null)
            {
                return;
            }

            foreach (var e in project.Effects)
            {
                _multipliers[e.Key] = Multiplier(e.Key) * e.Multiplier;
            }
        }

        /// <summary>Starts again from the projects in <paramref name="invented"/> (at load).</summary>
        public void Rebuild(IEnumerable<ResearchProject> invented)
        {
            _multipliers.Clear();
            foreach (var p in invented)
            {
                Apply(p);
            }
        }
    }
}
