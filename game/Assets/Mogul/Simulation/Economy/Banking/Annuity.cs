using System;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>
    /// The annuity maths (bank-loans "Monthly annuity payment", design §4): monthly rate r = yearly rate / 12, payment
    /// P × r / (1 − (1 + r)^−n) rounded away from zero, each payment's interest the remaining principal × r rounded, the
    /// rest principal, and the last payment the whole remaining principal.
    /// </summary>
    public static class Annuity
    {
        public const int PaymentsPerSeason = 12;

        public static double MonthlyRate(int rateBp) => rateBp / 10_000.0 / 12.0;

        /// <summary>The fixed monthly payment of <paramref name="principalTaler"/> over <paramref name="payments"/> months.</summary>
        public static long Payment(long principalTaler, int rateBp, int payments)
        {
            if (payments <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(payments));
            }

            var r = MonthlyRate(rateBp);
            if (r <= 0)
            {
                return (principalTaler + payments - 1) / payments;
            }

            return (long)Math.Round(principalTaler * r / (1.0 - Math.Pow(1.0 + r, -payments)), MidpointRounding.AwayFromZero);
        }

        /// <summary>The interest part of a payment on <paramref name="remainingTaler"/>.</summary>
        public static long Interest(long remainingTaler, int rateBp) =>
            (long)Math.Round(remainingTaler * MonthlyRate(rateBp), MidpointRounding.AwayFromZero);

        /// <summary>The interest and principal of the next payment of a loan; the last one pays off the remaining principal.</summary>
        public static (long interest, long principal) Split(long remainingTaler, long paymentTaler, int rateBp, bool last)
        {
            var interest = Interest(remainingTaler, rateBp);
            var principal = last ? remainingTaler : Math.Min(remainingTaler, Math.Max(0, paymentTaler - interest));
            return (interest, principal);
        }

        /// <summary>The total interest of the whole schedule, run the same way the payments are taken (the preview).</summary>
        public static long TotalInterest(long principalTaler, int rateBp, int payments)
        {
            var payment = Payment(principalTaler, rateBp, payments);
            var remaining = principalTaler;
            long total = 0;
            for (var k = 0; k < payments && remaining > 0; k++)
            {
                var (interest, principal) = Split(remaining, payment, rateBp, k == payments - 1);
                total += interest;
                remaining -= principal;
            }

            return total;
        }
    }
}
