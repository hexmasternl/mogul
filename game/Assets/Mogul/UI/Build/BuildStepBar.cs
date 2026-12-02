using System;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The step bar of a build tool (tow lifts design §8): title, figures, a state line with an icon and a reason
    /// (valid and invalid, never by colour alone), and Back / Confirm / Cancel. Confirm is disabled while the
    /// state is invalid; Back shows only in steps that have one.
    /// </summary>
    public sealed class BuildStepBar
    {
        public const string ValidClass = "step-bar__state--valid";
        public const string InvalidClass = "step-bar__state--invalid";
        public const string ValidIcon = "✓";
        public const string InvalidIcon = "!";

        private readonly Label _title;
        private readonly Label _figures;
        private readonly VisualElement _state;
        private readonly Label _icon;
        private readonly Label _reason;

        public BuildStepBar(VisualTreeAsset asset)
        {
            Root = asset.Instantiate();
            Root.name = "step-bar-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            _title = Root.Q<Label>("step-bar-title");
            _figures = Root.Q<Label>("step-bar-figures");
            _state = Root.Q("step-bar-state");
            _icon = Root.Q<Label>("step-bar-icon");
            _reason = Root.Q<Label>("step-bar-reason");
            BackButton = Root.Q<Button>("step-bar-back");
            ConfirmButton = Root.Q<Button>("step-bar-confirm");
            CancelButton = Root.Q<Button>("step-bar-cancel");
            BackButton.clicked += () => Back?.Invoke();
            ConfirmButton.clicked += () =>
            {
                if (IsValid)
                {
                    Confirmed?.Invoke();
                }
            };
            CancelButton.clicked += () => Cancelled?.Invoke();
        }

        public VisualElement Root { get; }

        public Button BackButton { get; }

        public Button ConfirmButton { get; }

        public Button CancelButton { get; }

        public string Title => _title.text;

        public string Figures => _figures.text;

        public string Reason => _reason.text;

        public string Icon => _icon.text;

        public bool IsValid { get; private set; }

        public event Action Confirmed;

        public event Action Back;

        public event Action Cancelled;

        public void SetStep(string title, bool showBack)
        {
            _title.text = title;
            BackButton.style.display = showBack ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetFigures(string figures)
        {
            _figures.text = figures ?? string.Empty;
            _figures.style.display = string.IsNullOrEmpty(figures) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Valid: a tick and <paramref name="text"/>. Invalid: the warning icon and the reason; Confirm disabled.</summary>
        public void SetState(bool valid, string text)
        {
            IsValid = valid;
            _state.EnableInClassList(ValidClass, valid);
            _state.EnableInClassList(InvalidClass, !valid);
            _icon.text = valid ? ValidIcon : InvalidIcon;
            _reason.text = text ?? string.Empty;
            ConfirmButton.SetEnabled(valid);
        }

        /// <summary>Keyboard Submit: confirms when Confirm is enabled.</summary>
        public void Submit()
        {
            if (IsValid)
            {
                Confirmed?.Invoke();
            }
        }
    }
}
