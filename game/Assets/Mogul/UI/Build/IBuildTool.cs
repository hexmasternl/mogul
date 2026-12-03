using System;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// A tool started from the build menu (game-player-hud design §6), registered for a <see cref="BuildCategory"/>
    /// with the game's <see cref="BuildToolRegistry"/>. While it runs the Build button is hidden; the tool raises
    /// <see cref="Ended"/> when it is done (built, cancelled or ended from outside) and the Build button comes back.
    /// </summary>
    public interface IBuildTool
    {
        /// <summary>Stable id, e.g. "lifts" (used by the old build menu until task 5.2 replaces it).</summary>
        string Id { get; }

        /// <summary>The old build menu's entry text (until task 5.2).</summary>
        string Label { get; }

        bool IsActive { get; }

        /// <summary>Starts the tool; its UI goes into <paramref name="layer"/> (a full-screen, safe-area layer).</summary>
        void Begin(VisualElement layer);

        /// <summary>Ends the tool without building anything (no-op if it is not active).</summary>
        void End();

        event Action Ended;
    }
}
