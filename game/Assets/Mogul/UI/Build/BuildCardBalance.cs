using System;
using Mogul.Simulation.Economy;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// Keeps a picker's cards in step with the balance while the picker is shown (game-ui-build-cards design §4,
    /// build-cards "Money comes in while open"): the picker's cards get the balance when it is watched, again whenever
    /// the ledger's balance changes while the picker's root is on a panel, and the watch lets go of the ledger as soon
    /// as the root leaves the panel (the picker closes), so a closed picker is never kept alive by the ledger.
    /// </summary>
    public sealed class BuildCardBalance
    {
        private readonly VisualElement _root;
        private readonly Ledger _ledger;
        private readonly Action<long> _apply;
        private bool _subscribed;

        private BuildCardBalance(VisualElement root, Ledger ledger, Action<long> apply)
        {
            _root = root;
            _ledger = ledger;
            _apply = apply;
        }

        /// <summary>Whether the watch currently listens to the ledger.</summary>
        public bool IsListening => _subscribed;

        /// <summary>
        /// Applies <paramref name="ledger"/>'s balance through <paramref name="apply"/> now and on every change while
        /// <paramref name="root"/> is on a panel. Returns null (and does nothing) without a ledger.
        /// </summary>
        public static BuildCardBalance Watch(VisualElement root, Ledger ledger, Action<long> apply)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (apply == null)
            {
                throw new ArgumentNullException(nameof(apply));
            }

            if (ledger == null)
            {
                return null;
            }

            var watch = new BuildCardBalance(root, ledger, apply);
            root.RegisterCallback<AttachToPanelEvent>(_ => watch.Subscribe());
            root.RegisterCallback<DetachFromPanelEvent>(_ => watch.Unsubscribe());
            apply(ledger.SpendableTaler);
            if (root.panel != null)
            {
                watch.Subscribe();
            }

            return watch;
        }

        private void Subscribe()
        {
            if (_subscribed)
            {
                return;
            }

            _subscribed = true;
            _ledger.BalanceChanged += OnBalance;
            _apply(_ledger.SpendableTaler);
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            _subscribed = false;
            _ledger.BalanceChanged -= OnBalance;
        }

        private void OnBalance(long balanceTaler)
        {
            if (_root.panel == null)
            {
                Unsubscribe();
                return;
            }

            _apply(balanceTaler);
        }
    }
}
