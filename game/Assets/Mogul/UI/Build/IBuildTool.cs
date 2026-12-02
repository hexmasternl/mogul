using System;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// A tool started from the build menu (tow lifts design §8; a stand-in until game-player-hud brings its own
    /// tool registry). While a tool runs the Build button is hidden; the tool raises <see cref="Ended"/> when it is
    /// done (built, cancelled or ended from outside) and the Build button comes back.
    /// </summary>
    public interface IBuildTool
    {
        /// <summary>Stable id, e.g. "lifts".</summary>
        string Id { get; }

        /// <summary>The build menu entry, e.g. "Lifts".</summary>
        string Label { get; }

        bool IsActive { get; }

        /// <summary>Starts the tool; its UI goes into <paramref name="layer"/> (a full-screen, safe-area layer).</summary>
        void Begin(VisualElement layer);

        /// <summary>Ends the tool without building anything (no-op if it is not active).</summary>
        void End();

        event Action Ended;
    }
}
