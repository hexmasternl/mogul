using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;

namespace Mogul.Editor.Balance
{
    /// <summary>
    /// The daily money report of a starter resort run (starter-resort-economy "Daily money report", design D4): one row
    /// per day with every finance category, the result, the balance, the visitor counts and the reputation; the season
    /// totals per category; and the target summary. Written as CSV: a header row, a row per day, a totals row, then
    /// one row per target.
    /// </summary>
    public sealed class StarterResortReport
    {
        public StarterResortReport(IReadOnlyList<StarterResortDay> days, BalanceParameters balance, TimeSpan runTime = default)
        {
            Days = days ?? throw new ArgumentNullException(nameof(days));
            RunTime = runTime;
            var totals = new long[FinanceCategories.Count];
            foreach (var day in days)
            {
                for (var i = 0; i < totals.Length; i++)
                {
                    totals[i] += day.ByCategory[i];
                }
            }

            Totals = totals;
            Targets = StarterResortTargets.Evaluate(days, balance ?? BalanceCatalogue.Shipped);
        }

        /// <summary>The report of a finished run, with the session's balance values.</summary>
        public static StarterResortReport Of(StarterResortRun run) => new StarterResortReport(run.Days, run.Session.Balance, run.Elapsed);

        public IReadOnlyList<StarterResortDay> Days { get; }

        /// <summary>The season total per finance category (index = <see cref="FinanceCategory"/>).</summary>
        public IReadOnlyList<long> Totals { get; }

        public IReadOnlyList<StarterResortTargetResult> Targets { get; }

        public TimeSpan RunTime { get; }

        public long Total(FinanceCategory category) => Totals[(int)category];

        public long Income => Days.Sum(d => d.Income);

        public long OperatingCosts => Days.Sum(d => d.OperatingCosts);

        public long Result => Days.Sum(d => d.Result);

        public bool AllTargetsMet => Targets.All(t => t.Met);

        private static readonly FinanceCategory[] Columns = FinanceCategories.All
            .Where(c => !FinanceCategories.IsFinancing(c))
            .OrderBy(c => FinanceCategories.IsIncome(c) ? 0 : 1)
            .ThenBy(c => (int)c)
            .ToArray();

        /// <summary>The CSV text (invariant culture, comma separated, quoted names).</summary>
        public string ToCsv()
        {
            var c = CultureInfo.InvariantCulture;
            var text = new StringBuilder();
            text.Append("Date");
            foreach (var column in Columns)
            {
                text.Append(',').Append(Quote(FinanceCategories.DisplayName(column)));
            }

            text.AppendLine(",Income,Expenses (no construction),Result,Balance,Day visitors,Stay guests,Turned away,Reputation");
            foreach (var day in Days)
            {
                text.Append(day.Date.ToString("yyyy-MM-dd", c));
                foreach (var column in Columns)
                {
                    text.Append(',').Append(day.Of(column).ToString(c));
                }

                text.Append(',').Append(day.Income.ToString(c))
                    .Append(',').Append(day.OperatingCosts.ToString(c))
                    .Append(',').Append(day.Result.ToString(c))
                    .Append(',').Append(day.Balance.ToString(c))
                    .Append(',').Append(day.DayVisitors.ToString(c))
                    .Append(',').Append(day.StayGuests.ToString(c))
                    .Append(',').Append(day.TurnedAway.ToString(c))
                    .Append(',').Append(day.Reputation.ToString("0.00", c))
                    .AppendLine();
            }

            text.Append("Total");
            foreach (var column in Columns)
            {
                text.Append(',').Append(Total(column).ToString(c));
            }

            text.Append(',').Append(Income.ToString(c))
                .Append(',').Append(OperatingCosts.ToString(c))
                .Append(',').Append(Result.ToString(c))
                .Append(',').Append(Days.Count > 0 ? Days[Days.Count - 1].Balance.ToString(c) : "")
                .Append(',').Append(Days.Sum(d => d.DayVisitors).ToString(c))
                .Append(',').Append(Days.Sum(d => d.StayGuests).ToString(c))
                .Append(',').Append(Days.Sum(d => d.TurnedAway).ToString(c))
                .Append(',').Append(Days.Count > 0 ? Days[Days.Count - 1].Reputation.ToString("0.00", c) : "")
                .AppendLine();
            text.AppendLine();
            text.AppendLine("Target,Required,Measured,Met");
            foreach (var target in Targets)
            {
                text.Append(Quote(target.Name)).Append(',').Append(Quote(target.Required)).Append(',').Append(Quote(target.Measured))
                    .Append(',').AppendLine(target.Met ? "met" : "not met");
            }

            return text.ToString();
        }

        /// <summary>Writes <see cref="ToCsv"/> to <paramref name="path"/> (UTF-8), creating its folder.</summary>
        public void WriteCsv(string path)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(path, ToCsv(), new UTF8Encoding(false));
        }

        /// <summary>A short Markdown summary: season totals per category, the targets, the biggest cost drains and the run time.</summary>
        public string ToMarkdown()
        {
            var c = CultureInfo.InvariantCulture;
            var text = new StringBuilder();
            text.AppendLine("| Category | Season total (Tl) |");
            text.AppendLine("|---|---:|");
            foreach (var column in Columns.Where(col => Total(col) != 0))
            {
                text.AppendLine($"| {FinanceCategories.DisplayName(column)} | {Total(column).ToString("N0", c)} |");
            }

            text.AppendLine($"| **Income** | {Income.ToString("N0", c)} |");
            text.AppendLine($"| **Expenses (no construction)** | {OperatingCosts.ToString("N0", c)} |");
            text.AppendLine($"| **Result (no construction)** | {Result.ToString("N0", c)} |");
            text.AppendLine();
            text.AppendLine("| Target | Required | Measured | Met |");
            text.AppendLine("|---|---|---|---|");
            foreach (var t in Targets)
            {
                text.AppendLine($"| {t.Name} | {t.Required} | {t.Measured} | {(t.Met ? "met" : "not met")} |");
            }

            return text.ToString();
        }

        private static string Quote(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
