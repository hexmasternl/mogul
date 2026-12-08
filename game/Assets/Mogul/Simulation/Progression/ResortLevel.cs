using System;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Progression
{
    /// <summary>
    /// The resort level (game-play-area-unlocks design §5, resort-level spec): the number of revealed areas, with a title
    /// from the unlock settings. Derived, so it needs no save field; <see cref="Changed"/> is raised for a reveal in play,
    /// never for a load.
    /// </summary>
    public sealed class ResortLevel
    {
        private readonly GameSession _session;

        public ResortLevel(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>Told the new level when it changes in play.</summary>
        public event Action<int> Changed;

        /// <summary>1 with only the start area (or without a play area), up to the number of areas.</summary>
        public int Value => Math.Max(1, _session.PlayArea?.Revealed.Count ?? 1);

        public string Title => _session.UnlockSettings.TitleOf(Value);

        /// <summary>"Level 2 · Lower mountain".</summary>
        public string Text => $"Level {Value} · {Title}";

        internal void RaiseChanged() => Changed?.Invoke(Value);
    }
}
