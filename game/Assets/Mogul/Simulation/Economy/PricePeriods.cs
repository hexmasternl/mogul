using System;
using Mogul.Simulation.Visitors;

namespace Mogul.Simulation.Economy
{
    /// <summary>The lift-pass price periods of the season (lift-pass-periods spec). The values index saved arrays; never reorder.</summary>
    public enum PricePeriod
    {
        Low = 0,
        Standard = 1,
        Peak = 2,
    }

    /// <summary>
    /// The price period of a date (game-play-lift-pass-types-periods design §2), from the season phases: peak at Christmas
    /// and New Year, in the February holidays and around Easter; low in the early season, January and the closing weeks;
    /// standard in spring (and outside the season, where no passes sell).
    /// </summary>
    public static class PricePeriods
    {
        /// <summary>The periods in panel order: peak, standard, low.</summary>
        public static readonly PricePeriod[] PanelOrder = { PricePeriod.Peak, PricePeriod.Standard, PricePeriod.Low };

        public static PricePeriod Of(DateTime date) => Of(SeasonPhases.Of(date));

        public static PricePeriod Of(SeasonPhase phase)
        {
            switch (phase)
            {
                case SeasonPhase.Christmas:
                case SeasonPhase.FebruaryHolidays:
                case SeasonPhase.Easter:
                    return PricePeriod.Peak;
                case SeasonPhase.Early:
                case SeasonPhase.January:
                case SeasonPhase.Closing:
                    return PricePeriod.Low;
                default:
                    return PricePeriod.Standard;
            }
        }

        /// <summary>The last date of the period run <paramref name="date"/> is in (12 January 2027 → 31 January 2027).</summary>
        public static DateTime Until(DateTime date)
        {
            var d = date.Date;
            var period = Of(d);
            for (var i = 0; i < 366; i++)
            {
                var next = d.AddDays(1);
                if (Of(next) != period)
                {
                    return d;
                }

                d = next;
            }

            return d;
        }

        /// <summary>The display name: "Peak", "Standard" or "Low".</summary>
        public static string NameOf(PricePeriod period) => period.ToString();

        /// <summary>The period's date ranges in words, for the Lift passes panel.</summary>
        public static string RangesOf(PricePeriod period)
        {
            switch (period)
            {
                case PricePeriod.Peak: return "20 Dec – 6 Jan, 1 Feb – 10 Mar, Easter weeks";
                case PricePeriod.Low: return "1 Nov – 19 Dec, 7 – 31 Jan, 17 – 30 Apr";
                default: return "Spring: the other season days";
            }
        }

        /// <summary>
        /// The lowest and highest base demand (share of peak) of the season phases in <paramref name="period"/> (design §2):
        /// peak 0.8–1.0, standard 0.6, low 0.25–0.5. A static preview, not a sales forecast.
        /// </summary>
        public static (float Min, float Max) DemandOf(PricePeriod period)
        {
            var min = float.MaxValue;
            var max = 0f;
            foreach (SeasonPhase phase in Enum.GetValues(typeof(SeasonPhase)))
            {
                if (phase == SeasonPhase.Off || Of(phase) != period)
                {
                    continue;
                }

                var demand = SeasonDemand.Of(phase);
                min = Math.Min(min, demand);
                max = Math.Max(max, demand);
            }

            return min == float.MaxValue ? (0f, 0f) : (min, max);
        }

        /// <summary>The demand preview as text: "80–100 % of peak" or "60 % of peak".</summary>
        public static string DemandText(PricePeriod period)
        {
            var (min, max) = DemandOf(period);
            var lo = (int)Math.Round(min * 100f, MidpointRounding.AwayFromZero);
            var hi = (int)Math.Round(max * 100f, MidpointRounding.AwayFromZero);
            return (lo == hi ? lo + " %" : lo + "–" + hi + " %") + " of peak demand";
        }
    }
}
