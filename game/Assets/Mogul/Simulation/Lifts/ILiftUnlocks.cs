namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// Whether a lift type may be built (gondola design §1): the lift type choice asks this before it lets a type be
    /// chosen. The default, <see cref="AllLiftsUnlocked"/>, answers yes for every type; the research tree can replace it
    /// once it unlocks gondolas (its gondola node is still planned).
    /// </summary>
    public interface ILiftUnlocks
    {
        bool IsUnlocked(string liftTypeId);
    }

    /// <summary>A session's answer: its <c>LiftUnlocks</c> and its research together (<c>GameSession.IsLiftUnlocked</c>).</summary>
    public sealed class SessionLiftUnlocks : ILiftUnlocks
    {
        private readonly Session.GameSession _session;

        public SessionLiftUnlocks(Session.GameSession session) => _session = session;

        public bool IsUnlocked(string liftTypeId) => _session.IsLiftUnlocked(liftTypeId);
    }

    /// <summary>The default lift unlocks: every lift type is unlocked.</summary>
    public sealed class AllLiftsUnlocked : ILiftUnlocks
    {
        public static readonly AllLiftsUnlocked Instance = new AllLiftsUnlocked();

        public bool IsUnlocked(string liftTypeId) => true;
    }
}
