using System.Collections.Generic;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Demolition
{
    /// <summary>
    /// What demolishing one structure means (structure-demolition "Demolition confirmation", game-play-demolish-move-structures
    /// design §1): its refund, fee and net, the network warnings and the guests and staff affected. Confirm books exactly
    /// <see cref="NetTaler"/>.
    /// </summary>
    public sealed class DemolitionQuote
    {
        public DemolitionQuote(StructureRef structure, string name, bool exists)
        {
            Structure = structure;
            Name = name;
            Exists = exists;
        }

        public StructureRef Structure { get; }

        public string Name { get; }

        /// <summary>False when the structure is gone (or never existed): nothing can be demolished.</summary>
        public bool Exists { get; }

        public long BuildValueTaler { get; internal set; }

        public long RefundTaler { get; internal set; }

        /// <summary>The lift demolition fee; 0 for everything else.</summary>
        public long FeeTaler { get; internal set; }

        /// <summary>Refund minus fee: positive is received, negative is paid.</summary>
        public long NetTaler => RefundTaler - FeeTaler;

        /// <summary>The network warnings: stranded slopes, lifts without a way down, the last loop (game-play-demolish-move-structures design §4).</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>Stay guests who move to another accommodation.</summary>
        public int GuestsRehoused { get; internal set; }

        /// <summary>Stay guests who get their remaining nights back and leave.</summary>
        public int GuestsRefunded { get; internal set; }

        /// <summary>The remaining nights refunded to stay guests (an accommodation expense on Confirm).</summary>
        public long GuestRefundTaler { get; internal set; }

        /// <summary>"mechanics" or "instructors"; null when the structure has no staff.</summary>
        public string StaffNoun { get; internal set; }

        public int StaffMoved { get; internal set; }

        public int StaffDismissed { get; internal set; }

        /// <summary>Whether Confirm is allowed at <paramref name="balanceTaler"/> (structure-demolition "Paying and receiving on confirm").</summary>
        public bool CanConfirm(long balanceTaler) => Exists && (NetTaler >= 0 || (balanceTaler >= 0 && -NetTaler <= balanceTaler));

        /// <summary>The reason Confirm is disabled at <paramref name="balanceTaler"/>; null when it is enabled.</summary>
        public string BlockedText(long balanceTaler) =>
            !Exists ? "This structure is gone."
            : CanConfirm(balanceTaler) ? null
            : "Not enough money: " + Taler(-NetTaler) + " needed.";

        /// <summary><c>Tl 5,000</c>.</summary>
        public static string Taler(long amount) =>
            (amount < 0 ? "−Tl " : "Tl ") + System.Math.Abs(amount).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>What <c>GameSession.Demolish</c> did.</summary>
    public enum DemolitionOutcome
    {
        /// <summary>Removed at once.</summary>
        Removed,

        /// <summary>Paid and emptying: a lift with riders or a slope with skiers, removed once empty.</summary>
        Emptying,

        /// <summary>Nothing changed: the structure does not exist.</summary>
        Unknown,

        /// <summary>Nothing changed: the fee cannot be paid.</summary>
        NotEnoughMoney,
    }
}
