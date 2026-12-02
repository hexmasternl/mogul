using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The HUD's Build button and its menu (GameHud.uxml "build", "build-menu", "build-tool-layer"): one entry per
    /// registered <see cref="IBuildTool"/> plus Close. Choosing an entry closes the menu, hides the Build button
    /// and starts the tool; when the tool ends the Build button is shown again.
    /// </summary>
    public sealed class BuildMenu
    {
        public const string HiddenClass = "build--hidden";

        private readonly List<IBuildTool> _tools = new List<IBuildTool>();
        private readonly VisualElement _entries;

        public BuildMenu(VisualElement hud)
        {
            BuildButton = hud.Q<Button>("build");
            Menu = hud.Q("build-menu");
            Layer = hud.Q("build-tool-layer");
            _entries = hud.Q("build-menu-entries");
            BuildButton.clicked += Open;
            hud.Q<Button>("build-menu-close").clicked += Close;
            Close();
        }

        public Button BuildButton { get; }

        public VisualElement Menu { get; }

        /// <summary>Where the active tool puts its UI.</summary>
        public VisualElement Layer { get; }

        /// <summary>The running tool, if any.</summary>
        public IBuildTool Active { get; private set; }

        public bool IsOpen => !Menu.ClassListContains(HiddenClass);

        public bool BuildButtonVisible => !BuildButton.ClassListContains(HiddenClass);

        public IReadOnlyList<IBuildTool> Tools => _tools;

        /// <summary>The menu entry button of a tool.</summary>
        public Button EntryOf(string id) => _entries.Q<Button>("build-entry-" + id);

        public void Register(IBuildTool tool)
        {
            if (_tools.Contains(tool))
            {
                return;
            }

            _tools.Add(tool);
            var entry = new Button(() => Start(tool)) { name = "build-entry-" + tool.Id, text = tool.Label };
            entry.AddToClassList("mogul-button");
            entry.AddToClassList("build-menu__entry");
            _entries.Add(entry);
        }

        public void Open()
        {
            if (Active != null)
            {
                return;
            }

            Menu.RemoveFromClassList(HiddenClass);
            (_entries.childCount > 0 ? _entries[0] : Menu.Q<Button>("build-menu-close")).Focus();
        }

        public void Close() => Menu.AddToClassList(HiddenClass);

        /// <summary>Starts a tool (as choosing its menu entry does).</summary>
        public void Start(IBuildTool tool)
        {
            if (Active != null)
            {
                return;
            }

            Close();
            Active = tool;
            BuildButton.AddToClassList(HiddenClass);
            tool.Ended += OnEnded;
            tool.Begin(Layer);
        }

        private void OnEnded()
        {
            if (Active == null)
            {
                return;
            }

            Active.Ended -= OnEnded;
            Active = null;
            Layer.Clear();
            BuildButton.RemoveFromClassList(HiddenClass);
            BuildButton.Focus();
        }

        /// <summary>The menu of the HUD controller in the loaded game scene (set by GameSceneController).</summary>
        public static BuildMenu Current { get; internal set; }

        /// <summary>Raised when <see cref="Current"/> is set, so tools can register however they start up.</summary>
        public static event Action<BuildMenu> Ready;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Ready = null;
        }

        internal static void Publish(BuildMenu menu)
        {
            Current = menu;
            Ready?.Invoke(menu);
        }
    }
}
