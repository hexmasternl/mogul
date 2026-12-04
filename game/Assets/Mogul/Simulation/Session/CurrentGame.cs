using System;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The game session of the loaded Game scene, published by the Presentation's <c>SimulationRunner</c> so the UI
    /// (which cannot see Presentation) can read it and send it commands. Null outside a game.
    /// </summary>
    public static class CurrentGame
    {
        private static GameSession _session;

        public static GameSession Session => _session;

        /// <summary>Raised when a session is published or cleared (with null).</summary>
        public static event Action<GameSession> Changed;

        public static void Publish(GameSession session)
        {
            if (ReferenceEquals(_session, session))
            {
                return;
            }

            _session = session;
            Changed?.Invoke(session);
        }

        /// <summary>Clears the session and every listener (play mode start, no domain reload).</summary>
        public static void Reset()
        {
            _session = null;
            Changed = null;
        }
    }
}
