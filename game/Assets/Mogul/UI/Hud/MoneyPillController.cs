using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The money pill (spec game-hud): the balance as <c>Tl 1,000,000</c>, a warning icon and a leading minus when
    /// it is negative, so an overdraft reads without colour, and a short <c>ember</c> flash when money comes in. In a
    /// Sandbox game (<see cref="Mogul.Simulation.Views.ResortStatus.UnlimitedBalance"/>) it reads "Unlimited" and never flashes.
    /// </summary>
    public sealed class MoneyPillController
    {
        public const string NegativeClass = "hud-pill--negative";

        /// <summary>The class that turns the pill <c>ember</c> while it flashes (spec game-hud, Income flash).</summary>
        public const string FlashClass = "hud-pill--flash";

        /// <summary>Keeps the colour transition on while the pill fades back from <c>ember</c>.</summary>
        public const string FadingClass = "hud-pill--flash-fading";

        /// <summary>How long the fade back takes (s), a little over the 200 ms transition.</summary>
        public const double FadeSeconds = 0.25;

        /// <summary>How long the pill stays <c>ember</c> before fading back (s); with the 200 ms transitions well under 1 s.</summary>
        public const double FlashHoldSeconds = 0.4;

        /// <summary>At most one flash starts per this many seconds.</summary>
        public const double FlashIntervalSeconds = 1.0;

        /// <summary>The pill's text in a Sandbox game (sandbox-mode "Money pill reads Unlimited").</summary>
        public const string UnlimitedText = "Unlimited";

        private static readonly System.Func<long, string> Format = b => b == Mogul.Simulation.Views.ResortStatus.UnlimitedBalance ? UnlimitedText : HudFormat.Taler(b);

        private double _lastFlash = double.NegativeInfinity;
        private double _flashEnds = double.NegativeInfinity;
        private double _fadeEnds = double.NegativeInfinity;

        public MoneyPillController(VisualElement pill)
        {
            Root = pill;
            Value = HudLabel.Reserving(pill.Q<Label>("money-value"), HudFormat.TalerTemplate, UnlimitedText);
            Warning = pill.Q("money-warning");
        }

        public VisualElement Root { get; }

        public HudLabel Value { get; }

        public VisualElement Warning { get; }

        public bool HasValue { get; private set; }

        public long Balance { get; private set; }

        /// <summary>
        /// Hides the warning icon while keeping it in layout, so the pill's width does not change when the balance
        /// crosses zero (game-ui-hud-stable-widths design §4).
        /// </summary>
        public const string InvisibleClass = "hud--invisible";

        /// <summary>True only while the balance is negative; the icon's room is reserved either way.</summary>
        public bool ShowsWarning => !Warning.ClassListContains(InvisibleClass);

        public bool IsFlashing => Root.ClassListContains(FlashClass);

        /// <summary>How many flashes have started (for tests).</summary>
        public int Flashes { get; private set; }

        /// <summary>
        /// Shows a balance at real time <paramref name="now"/> (s). An increase flashes the pill unless a flash started
        /// less than a second ago; a decrease never does; without a time (NaN) nothing flashes. Returns true if the
        /// balance differs from the one shown before.
        /// </summary>
        public bool Show(long balance, double now = double.NaN)
        {
            var changed = !HasValue || balance != Balance;
            var unlimited = balance == Mogul.Simulation.Views.ResortStatus.UnlimitedBalance;
            if (HasValue && !unlimited && balance > Balance && !double.IsNaN(now) && now - _lastFlash >= FlashIntervalSeconds)
            {
                _lastFlash = now;
                _flashEnds = now + FlashHoldSeconds;
                Flashes++;
                Root.RemoveFromClassList(FadingClass);
                Root.AddToClassList(FlashClass);
            }

            HasValue = true;
            Balance = balance;
            Value.Show(balance, balance, Format);
            var negative = balance < 0;
            Warning.EnableInClassList(InvisibleClass, !negative);
            Root.EnableInClassList(NegativeClass, negative);
            return changed;
        }

        /// <summary>Ends a flash once its time is up; called every frame with real time (s).</summary>
        public void Tick(double now)
        {
            if (IsFlashing && now >= _flashEnds)
            {
                Root.RemoveFromClassList(FlashClass);
                Root.AddToClassList(FadingClass);
                _fadeEnds = now + FadeSeconds;
            }
            else if (now >= _fadeEnds && Root.ClassListContains(FadingClass))
            {
                Root.RemoveFromClassList(FadingClass);
            }
        }
    }
}
