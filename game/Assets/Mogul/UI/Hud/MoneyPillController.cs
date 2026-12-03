using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The money pill (spec game-hud): the balance as <c>Tl 1,000,000</c>, a warning icon and a leading minus when
    /// it is negative, so an overdraft reads without colour.
    /// </summary>
    public sealed class MoneyPillController
    {
        public const string NegativeClass = "hud-pill--negative";

        private static readonly System.Func<long, string> Format = HudFormat.Taler;

        public MoneyPillController(VisualElement pill)
        {
            Root = pill;
            Value = new HudLabel(pill.Q<Label>("money-value"));
            Warning = pill.Q("money-warning");
        }

        public VisualElement Root { get; }

        public HudLabel Value { get; }

        public VisualElement Warning { get; }

        public bool HasValue { get; private set; }

        public long Balance { get; private set; }

        public bool ShowsWarning => !Warning.ClassListContains("hud--hidden");

        /// <summary>Shows a balance; returns true if it differs from the one shown before.</summary>
        public bool Show(long balance)
        {
            var changed = !HasValue || balance != Balance;
            HasValue = true;
            Balance = balance;
            Value.Show(balance, balance, Format);
            var negative = balance < 0;
            Warning.EnableInClassList("hud--hidden", !negative);
            Root.EnableInClassList(NegativeClass, negative);
            return changed;
        }
    }
}
