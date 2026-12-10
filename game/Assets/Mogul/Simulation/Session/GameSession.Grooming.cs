using Mogul.Simulation.Grooming;

namespace Mogul.Simulation.Session
{
    /// <summary>Piste grooming in the game (game-play-piste-grooming).</summary>
    public sealed partial class GameSession
    {
        private GroomingSystem _grooming;

        /// <summary>Slope grooming records, groomers and the night run.</summary>
        public GroomingSystem Grooming => _grooming ??= new GroomingSystem(this);

        /// <summary>
        /// Switches grooming of a slope on or off (slope-grooming "Grooming switch per slope"). A player command: works
        /// while time is paused; a change after 19:00 counts from the next night run. False for an unknown slope.
        /// </summary>
        public bool SetSlopeGrooming(int slopeId, bool on) => Grooming.SetGrooming(slopeId, on);
    }
}
