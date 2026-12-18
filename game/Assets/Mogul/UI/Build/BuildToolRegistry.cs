using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The build tools of one game (game-player-hud design §6): at most one per <see cref="BuildCategory"/>, which
    /// one runs, and when it ends. Tools in <c>Mogul.Tools</c> register here; the build menu shows a category as
    /// available once a tool is registered for it and starts it through <see cref="Start"/>. Created per game by
    /// <c>HudSession</c>; <see cref="Current"/> points at the running game's registry so scene tools can find it.
    /// </summary>
    public sealed class BuildToolRegistry
    {
        private readonly Dictionary<BuildCategory, IBuildTool> _tools = new Dictionary<BuildCategory, IBuildTool>();

        /// <summary>Raised when a category gains, changes or loses its tool.</summary>
        public event Action<BuildCategory> Registered;

        /// <summary>Raised when a tool starts or ends; <see cref="Active"/> holds the new state.</summary>
        public event Action ActiveToolChanged;

        /// <summary>The running tool, or null.</summary>
        public IBuildTool Active { get; private set; }

        /// <summary>The category of the running tool (meaningful only while <see cref="Active"/> is set).</summary>
        public BuildCategory ActiveCategory { get; private set; }

        /// <summary>Where a starting tool puts its UI (the HUD's full-screen tool layer); may be null in tests.</summary>
        public VisualElement ToolLayer { get; set; }

        public void Register(BuildCategory category, IBuildTool tool)
        {
            if (tool == null)
            {
                throw new ArgumentNullException(nameof(tool));
            }

            if (_tools.TryGetValue(category, out var existing) && existing == tool)
            {
                return;
            }

            _tools[category] = tool;
            Registered?.Invoke(category);
        }

        /// <summary>Removes the category's tool (its option turns inert); false if it had none or the tool is running.</summary>
        public bool Unregister(BuildCategory category)
        {
            if (!_tools.TryGetValue(category, out var tool) || tool == Active)
            {
                return false;
            }

            _tools.Remove(category);
            Registered?.Invoke(category);
            return true;
        }

        public bool IsAvailable(BuildCategory category) => _tools.ContainsKey(category);

        public IBuildTool ToolFor(BuildCategory category) => _tools.TryGetValue(category, out var tool) ? tool : null;

        /// <summary>Starts the category's tool; false if it has none or another tool is running.</summary>
        public bool Start(BuildCategory category)
        {
            if (Active != null || !_tools.TryGetValue(category, out var tool))
            {
                return false;
            }

            Active = tool;
            ActiveCategory = category;
            tool.Ended += OnEnded;
            ActiveToolChanged?.Invoke();
            tool.Begin(ToolLayer);
            return true;
        }

        /// <summary>
        /// Starts <paramref name="tool"/>, which belongs to no build category (the move tool of
        /// game-play-demolish-move-structures); false when another tool is running.
        /// </summary>
        public bool StartTool(IBuildTool tool)
        {
            if (Active != null || tool == null)
            {
                return false;
            }

            Active = tool;
            tool.Ended += OnEnded;
            ActiveToolChanged?.Invoke();
            tool.Begin(ToolLayer);
            return true;
        }

        private void OnEnded()
        {
            if (Active == null)
            {
                return;
            }

            Active.Ended -= OnEnded;
            Active = null;
            ToolLayer?.Clear();
            ActiveToolChanged?.Invoke();
        }

        /// <summary>The registry of the game that is running, set by the Game scene; null on the main menu.</summary>
        public static BuildToolRegistry Current { get; private set; }

        /// <summary>Raised when <see cref="Current"/> is set, so tools can register however they start up.</summary>
        public static event Action<BuildToolRegistry> Ready;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Ready = null;
        }

        /// <summary>Makes <paramref name="registry"/> the running game's registry (null when the game ends).</summary>
        public static void Publish(BuildToolRegistry registry)
        {
            Current = registry;
            if (registry != null)
            {
                Ready?.Invoke(registry);
            }
        }
    }
}
