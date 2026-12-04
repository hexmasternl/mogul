using System;
using UnityEngine.UIElements;

namespace Mogul.UI.Saving
{
    /// <summary>
    /// A modal message with a primary and an optional secondary answer (game-save-game): reachable by click, tap and
    /// keyboard (Enter answers the primary, Escape the secondary, or closes when there is only one answer).
    /// </summary>
    public sealed class MessagePanel
    {
        private Action _onPrimary;
        private Action _onSecondary;

        public MessagePanel(VisualElement container)
        {
            Container = container ?? throw new ArgumentNullException(nameof(container));
            Scrim = container.Q("message-scrim");
            Panel = container.Q("message-panel");
            Title = container.Q<Label>("message-title");
            Text = container.Q<Label>("message-text");
            PrimaryButton = container.Q<Button>("message-primary");
            SecondaryButton = container.Q<Button>("message-secondary");
            PrimaryButton.clicked += () => Answer(_onPrimary);
            SecondaryButton.clicked += () => Answer(_onSecondary);
            Panel.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                Answer(_onPrimary);
                evt.StopPropagation();
            });
            Panel.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                Answer(_onSecondary);
                evt.StopPropagation();
            });
            Scrim.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            Hide();
        }

        public VisualElement Container { get; }

        public VisualElement Scrim { get; }

        public VisualElement Panel { get; }

        public Label Title { get; }

        public Label Text { get; }

        public Button PrimaryButton { get; }

        public Button SecondaryButton { get; }

        public bool IsOpen { get; private set; }

        /// <summary>Shows the message; <paramref name="secondary"/> null gives one answer.</summary>
        public void Show(string title, string text, string primary, Action onPrimary, string secondary = null, Action onSecondary = null)
        {
            Title.text = title;
            Text.text = text;
            PrimaryButton.text = primary;
            _onPrimary = onPrimary;
            _onSecondary = onSecondary;
            SecondaryButton.text = secondary ?? string.Empty;
            SecondaryButton.style.display = secondary == null ? DisplayStyle.None : DisplayStyle.Flex;
            Container.style.display = DisplayStyle.Flex;
            IsOpen = true;
            PrimaryButton.Focus();
        }

        public void Hide()
        {
            Container.style.display = DisplayStyle.None;
            IsOpen = false;
        }

        private void Answer(Action action)
        {
            if (!IsOpen)
            {
                return;
            }

            Hide();
            action?.Invoke();
        }
    }
}
