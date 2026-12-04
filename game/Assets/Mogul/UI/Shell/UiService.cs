using System;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.UI.Shell
{
    /// <summary>
    /// Owns the run-time copy of the Mogul <see cref="PanelSettings"/> that every document uses.
    /// UI scale changes the copy's reference resolution; the asset in the project is never modified.
    /// </summary>
    public sealed class UiService : IDisposable
    {
        public const string PanelSettingsResource = "MogulPanelSettings";
        public static readonly Vector2Int BaseReferenceResolution = new(1920, 1080);

        private readonly ThemeService _theme;

        public UiService(PanelSettings template, ThemeService theme)
        {
            _theme = theme;
            Panel = template != null ? Object.Instantiate(template) : ScriptableObject.CreateInstance<PanelSettings>();
            Panel.name = "MogulPanelSettings (runtime)";
            Panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            Panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            Panel.match = 0.5f;
            Panel.referenceResolution = BaseReferenceResolution;
        }

        public PanelSettings Panel { get; }

        /// <summary>Where safe-area containers read the safe area from; tests replace it.</summary>
        public Func<SafeAreaInfo> SafeAreaSource { get; set; } = SafeAreaInfo.FromScreen;

        /// <summary>Points the document at the shared run-time panel. Call before the document is enabled.</summary>
        public void Attach(UIDocument document)
        {
            if (document != null && document.panelSettings != Panel)
            {
                document.panelSettings = Panel;
            }
        }

        /// <summary>Applies the theme and safe area to a document's tree.</summary>
        public void Register(UIDocument document)
        {
            Attach(document);
            var root = document.rootVisualElement;
            _theme.Register(root);
            root.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            root.UnregisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
            root.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            root.RegisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
            root.Query<SafeAreaContainer>().ForEach(c =>
            {
                c.Source = () => SafeAreaSource();
                c.Refresh();
            });
        }

        public void Unregister(UIDocument document)
        {
            if (document != null && document.rootVisualElement != null)
            {
                _theme.Unregister(document.rootVisualElement);
                document.rootVisualElement.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
                document.rootVisualElement.UnregisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
            }

            TextInputFocus.Active = false;
        }

        /// <summary>
        /// True while a text field in a registered document has keyboard focus (game-hud-resort-menu design §10); game
        /// keyboard shortcuts such as the camera keys ignore keys then. Mirrored to <see cref="TextInputFocus"/>.
        /// </summary>
        public bool IsTextInputFocused => TextInputFocus.Active;

        private static bool IsTextInput(IEventHandler target) =>
            target is VisualElement element && (element is TextField || element.GetFirstAncestorOfType<TextField>() != null);

        private static void OnFocusIn(FocusInEvent evt) => TextInputFocus.Active = IsTextInput(evt.target);

        private static void OnFocusOut(FocusOutEvent evt)
        {
            if (IsTextInput(evt.target) && !IsTextInput(evt.relatedTarget))
            {
                TextInputFocus.Active = false;
            }
        }

        /// <summary>Sets UI scale in percent: the layout is computed at 1920×1080 divided by the scale.</summary>
        public void ApplyUiScale(float factor)
        {
            Panel.referenceResolution = new Vector2Int(
                Mathf.RoundToInt(BaseReferenceResolution.x / factor),
                Mathf.RoundToInt(BaseReferenceResolution.y / factor));
        }

        public void Dispose()
        {
            if (Panel != null)
            {
                Object.Destroy(Panel);
            }
        }
    }
}
