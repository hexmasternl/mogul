using Mogul.Simulation.Rescue;
using Mogul.Simulation.Visitors;

namespace Mogul.Simulation.Session
{
    /// <summary>The ski patrol, injuries and medical care in the game (game-play-ski-patrol-rescue).</summary>
    public sealed partial class GameSession
    {
        private RescueSystem _rescue;

        /// <summary>Patrollers, rescues and the medical centres' day statistics.</summary>
        public RescueSystem Rescue => _rescue ??= CreateRescue();

        /// <summary>
        /// "Injure a visitor" (debug, game-play-ski-patrol-rescue 5.2): a moderate injury for a random visitor skiing now, where they
        /// are, and the alarm. False, changing nothing, when nobody skis.
        /// </summary>
        public bool InjureRandomSkier()
        {
            _ = Rescue; // the alarm needs the patrol wired
            return Visitors.InjureRandomSkier(Calendar.GameSeconds);
        }

        /// <summary>The rescue system, wired to the visitors' alarms and treatments and to the night's reputation update.</summary>
        private RescueSystem CreateRescue()
        {
            var rescue = new RescueSystem(this);
            Visitors.ModerateInjury += rescue.Alarm;
            Visitors.TreatmentFinished += rescue.OnTreatmentFinished;
            Visitors.RescueAttached = true;
            Visitors.TreatmentFees = Balance.Rescue;
            Visitors.InjuryConditions = new SessionInjuryConditions(this);
            ResortValue.NightPenalty = rescue.TakeNightPenalty; // after the nightly move (design §6)
            rescue.RescueCompleted += CountRescue; // ski-patrol treatments (game-play-achievements)
            return rescue;
        }

        /// <summary>
        /// The injury conditions of the game (design §3): the village snowfall rate now, no avalanche danger until
        /// game-play-avalanche-control provides it, surface factor 1.0.
        /// </summary>
        private sealed class SessionInjuryConditions : IInjuryConditions
        {
            private readonly GameSession _s;

            public SessionInjuryConditions(GameSession session) => _s = session;

            public double SnowfallCmPerHour => _s.WeatherAt(_s.WeatherHeights.Village).SnowCm;

            public int? EffectiveAvalancheDanger(int slopeId) => null;

            public double SurfaceFactor(int slopeId) => 1.0;
        }
    }
}
