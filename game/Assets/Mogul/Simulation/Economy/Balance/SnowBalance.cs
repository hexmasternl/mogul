using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The snow depth rates of the balance file (section <c>snow</c>, game-ui-hud-updates design §2): how fast the Top
    /// and Valley depths melt above 0 °C and settle on dry cold hours. Tunable like the money numbers.
    /// </summary>
    public sealed class SnowBalance
    {
        /// <summary>The starting rates: melt 0.15 cm per °C per hour, settling 0.05 % of the depth per hour.</summary>
        public static readonly SnowBalance Default = new SnowBalance(0.15, 0.0005);

        public SnowBalance(double meltCmPerDegreeHour, double settleFractionPerHour)
        {
            MeltCmPerDegreeHour = meltCmPerDegreeHour;
            SettleFractionPerHour = settleFractionPerHour;
        }

        /// <summary>The depth lost per hour per °C the air is above 0 °C (0.15 cm, about 3.6 cm per °C a day).</summary>
        public double MeltCmPerDegreeHour { get; }

        /// <summary>The share of the depth lost per dry hour at or below 0 °C (0.0005, about 1.2 % a day).</summary>
        public double SettleFractionPerHour { get; }

        /// <summary>The problems of these rates, for <see cref="BalanceValidator"/>: negative rates or a settling of a whole depth per hour.</summary>
        public IEnumerable<string> Problems()
        {
            if (!(MeltCmPerDegreeHour >= 0.0))
            {
                yield return "snow.meltCmPerDegreeHour must be 0 or more.";
            }

            if (!(SettleFractionPerHour >= 0.0 && SettleFractionPerHour < 1.0))
            {
                yield return "snow.settleFractionPerHour must be from 0 to below 1.";
            }
        }
    }
}
