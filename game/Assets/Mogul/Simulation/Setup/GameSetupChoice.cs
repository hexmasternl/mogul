namespace Mogul.Simulation.Setup
{
    /// <summary>
    /// The setup the next new game starts with (game-play-new-game-setup design §1): the New game screen sets it next to
    /// <see cref="Mogul.Simulation.Terrain.MapChoice.Pending"/>, the Game scene's runner takes it when it creates the
    /// session (null means <see cref="GameSetup.CareerNormal"/>). A continued game ignores it: its setup comes from the
    /// save. A small static hand-off like <see cref="Mogul.Simulation.Terrain.MapChoice"/>, because the UI cannot see the
    /// Presentation assembly.
    /// </summary>
    public static class GameSetupChoice
    {
        /// <summary>The setup of the next new game; null for Career, Normal.</summary>
        public static GameSetup Pending { get; set; }

        /// <summary>Returns <see cref="Pending"/> and clears it, so the setup is used by one game only.</summary>
        public static GameSetup Take()
        {
            var setup = Pending;
            Pending = null;
            return setup;
        }

        /// <summary>
        /// The resort name the next new game starts with (new-game-setup "Resort name on the setup step"); null for the
        /// default "New Resort". The Game scene gives the new game this name with its slug made unique.
        /// </summary>
        public static string PendingResortName { get; set; }

        /// <summary>Returns <see cref="PendingResortName"/> and clears it.</summary>
        public static string TakeResortName()
        {
            var name = PendingResortName;
            PendingResortName = null;
            return name;
        }

        /// <summary>Clears the choice (play mode start, no domain reload).</summary>
        public static void Reset()
        {
            Pending = null;
            PendingResortName = null;
        }
    }
}
