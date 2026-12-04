using System;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// Marks session state a save deliberately leaves out, with the reason (game-save-game design §2). The
    /// completeness test fails on any field reachable from <c>GameSession</c> that is neither saved nor marked.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Event, AllowMultiple = false)]
    public sealed class NotSavedAttribute : Attribute
    {
        public NotSavedAttribute(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Say why the state is not saved.", nameof(reason));
            }

            Reason = reason;
        }

        public string Reason { get; }
    }
}
