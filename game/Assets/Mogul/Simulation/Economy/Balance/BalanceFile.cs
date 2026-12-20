using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.Banking;
using Newtonsoft.Json.Linq;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// Reads the balance file (game-economy-balance-parameters design §1–§3): JSON with one object per section, parsed
    /// with Newtonsoft like <c>ResearchTree.Parse</c>. A missing or mistyped value throws a <see cref="FormatException"/>
    /// that names its JSON path (<c>lifts['lift.tow.tbar'].stationTaler</c>); content mistakes (zero prices, broken
    /// orders) are left for <see cref="BalanceValidator"/>.
    /// </summary>
    public static class BalanceFile
    {
        /// <summary>Parses a complete balance file.</summary>
        public static BalanceParameters Parse(string json) => Parse(ParseObject(json, "The balance file"));

        /// <summary>Parses an already loaded (and perhaps merged) balance document.</summary>
        public static BalanceParameters Parse(JObject root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            var version = (int)Long(root, "version", string.Empty);
            var start = Section(root, "start", string.Empty);
            var rounding = Section(root, "rounding", string.Empty);
            var steps = new List<RoundingStep>();
            var stepsArray = rounding["steps"] as JArray ?? throw Missing("rounding.steps", "a list");
            for (var i = 0; i < stepsArray.Count; i++)
            {
                var path = $"rounding.steps[{i}]";
                var step = stepsArray[i] as JObject ?? throw Missing(path, "an object");
                steps.Add(new RoundingStep(Long(step, "from", path), Long(step, "step", path)));
            }

            var lifts = new Dictionary<string, LiftPrice>();
            foreach (var (id, o, path) in Entries(root, "lifts"))
            {
                lifts[id] = new LiftPrice(Long(o, "stationTaler", path), Long(o, "perMetreTaler", path), Long(o, "runningPerHourTaler", path));
            }

            var buildings = new Dictionary<string, BuildingPrice>();
            foreach (var (id, o, path) in Entries(root, "buildings"))
            {
                buildings[id] = new BuildingPrice(Long(o, "buildTaler", path), Long(o, "runningPerHourTaler", path));
            }

            var options = new Dictionary<string, OptionBalance>();
            foreach (var (id, o, path) in Entries(root, "options"))
            {
                options[id] = new OptionBalance(Long(o, "buildTaler", path), Long(o, "runningPerDayTaler", path));
            }

            var areas = new Dictionary<string, long>();
            foreach (var (id, o, path) in Entries(root, "areas"))
            {
                areas[id] = Long(o, "landTaler", path);
            }

            var terrain = Section(root, "terrain", string.Empty);
            var research = Section(root, "research", string.Empty);
            var monthly = Section(research, "monthlyTaler", "research");
            var staff = Section(root, "staff", string.Empty);
            var visitors = Section(root, "visitors", string.Empty);
            var player = Section(root, "playerPrices", string.Empty);
            var passes = Section(player, "liftPasses", "playerPrices");
            var rental = Section(player, "rental", "playerPrices");
            var nightly = Section(player, "nightly", "playerPrices");
            var lockers = Section(player, "lockers", "playerPrices");
            var lessons = Section(player, "lessons", "playerPrices");
            var periods = Section(player, "pricePeriods", "playerPrices");
            var seasonPasses = Section(root, "seasonPasses", string.Empty);
            var bank = Section(root, "bank", string.Empty);
            var infra = root["infrastructure"] as JObject;
            var termSection = Section(bank, "termRatesBp", "bank");
            var termRates = new Dictionary<int, int>();
            foreach (var p in termSection.Properties())
            {
                if (!int.TryParse(p.Name, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var term))
                {
                    throw Missing(PathOf("bank.termRatesBp", p.Name), "a term in whole seasons as its key");
                }

                termRates[term] = (int)Long(termSection, p.Name, "bank.termRatesBp");
            }
            var inspectionSection = Section(root, "inspections", string.Empty);
            var inspections = new Dictionary<string, long>();
            foreach (var p in inspectionSection.Properties())
            {
                inspections[p.Name] = Long(inspectionSection, p.Name, "inspections");
            }
            var passDefaults = new Dictionary<string, int>();
            foreach (var p in passes.Properties())
            {
                if (p.Name != "min" && p.Name != "max")
                {
                    passDefaults[p.Name] = (int)Long(passes, p.Name, "playerPrices.liftPasses");
                }
            }

            return new BalanceParameters(
                version,
                new BalanceStart(Long(start, "balanceTaler", "start")),
                steps,
                lifts,
                buildings,
                options,
                new TerrainPrices(Long(terrain, "perTreeTaler", "terrain"), Long(terrain, "perRockTaler", "terrain"),
                    Long(terrain, "perCubicMetreTaler", "terrain"), Long(terrain, "perSquareMetreTaler", "terrain"),
                    Long(terrain, "perSlopeMetreTaler", "terrain")),
                areas,
                new ResearchMoney(Long(monthly, "none", "research.monthlyTaler"), Long(monthly, "low", "research.monthlyTaler"),
                    Long(monthly, "medium", "research.monthlyTaler"), Long(monthly, "high", "research.monthlyTaler"),
                    Double(research, "talerPerPoint", "research")),
                new StaffMoney(Long(staff, "mechanicWagePerDayTaler", "staff"), Long(staff, "instructorWagePerDayTaler", "staff"),
                    Long(staff, "winchGroomerConversionTaler", "staff")),
                new VisitorMoney((float)Double(visitors, "toleranceMin", "visitors"), (float)Double(visitors, "toleranceMax", "visitors"),
                    (int)Long(visitors, "rentalExpectedTaler", "visitors"), (float)Double(visitors, "shopSaleChance", "visitors"),
                    (int)Long(visitors, "shopSaleMinTaler", "visitors"), (int)Long(visitors, "shopSaleMaxTaler", "visitors"),
                    (float)Double(visitors, "shopMargin", "visitors"), (int)Long(visitors, "lockerExpectedTaler", "visitors"),
                    (int)Long(visitors, "kidsGroupLessonValueTaler", "visitors"), (int)Long(visitors, "adultGroupLessonValueTaler", "visitors"),
                    (int)Long(visitors, "privateLessonValueTaler", "visitors"), (float)Double(visitors, "priceReputationWeight", "visitors"),
                    FloatList(visitors, "dayGroupSizeWeights", "visitors")),
                new PlayerPrices(passDefaults, (int)Long(passes, "min", "playerPrices.liftPasses"), (int)Long(passes, "max", "playerPrices.liftPasses"),
                    new PlayerPriceRange((int)Long(rental, "default", "playerPrices.rental"), (int)Long(rental, "min", "playerPrices.rental"),
                        (int)Long(rental, "max", "playerPrices.rental")),
                    (int)Long(nightly, "min", "playerPrices.nightly"), (int)Long(nightly, "max", "playerPrices.nightly"),
                    Range(lockers, "default", "playerPrices.lockers"), Range(lessons, "kidsGroup", "playerPrices.lessons"),
                    Range(lessons, "adultGroup", "playerPrices.lessons"), Range(lessons, "private", "playerPrices.lessons"),
                    Range(periods, "default", "playerPrices.pricePeriods"), (int)Long(periods, "step", "playerPrices.pricePeriods")),
                inspections,
                new SeasonPassBalance((int)Long(seasonPasses, "localBuyersBase", "seasonPasses"), (float)Double(seasonPasses, "fullAcceptanceRatio", "seasonPasses"),
                    (float)Double(seasonPasses, "zeroAcceptanceRatio", "seasonPasses"), (float)Double(seasonPasses, "weekdayVisitRate", "seasonPasses"),
                    (float)Double(seasonPasses, "weekendVisitRate", "seasonPasses")),
                NightlyValues(root),
                new BankTuning(Long(bank, "starterCreditTaler", "bank"), Double(bank, "collateralShare", "bank"), Double(bank, "profitMultiple", "bank"),
                    Long(bank, "amountStepTaler", "bank"), (int)Long(bank, "maxVoluntaryLoans", "bank"), termRates,
                    (int)Long(bank, "earlyRepaymentFeeBp", "bank"), (int)Long(bank, "overdraftRateBp", "bank"), (int)Long(bank, "rescueExtraBp", "bank"),
                    (int)Long(bank, "rescueTermSeasons", "bank"), Long(bank, "rescueTopUpTaler", "bank"), (int)Long(bank, "administrationRateBp", "bank"),
                    (int)Long(bank, "administrationTermSeasons", "bank"), (int)Long(bank, "forcedLoanDay", "bank"), (int)Long(bank, "secondWarningDay", "bank"),
                    (int)Long(bank, "bankruptcyWarningDays", "bank"), (int)Long(bank, "finalWarningDaysLeft", "bank"),
                    Long(bank, "creditRoundingTaler", "bank")),
                infra == null ? null : new InfrastructurePrices(Long(infra, "roadPerMetreTaler", "infrastructure"),
                    Double(infra, "roadRunningPerMetrePerHourTaler", "infrastructure"),
                    Long(infra, "busStopTaler", "infrastructure"),
                    Double(infra, "busStopRunningPerHourTaler", "infrastructure"), Long(infra, "busTaler", "infrastructure"),
                    Double(infra, "busRunningPerHourTaler", "infrastructure")), Parking(root), Demolition(root), Snow(root), Venues(root), Rescue(root));
        }

        /// <summary>The optional <c>rescue</c> section (game-play-ski-patrol-rescue): the patroller wage and treatment fees; null when absent.</summary>
        private static RescueBalance Rescue(JObject root)
        {
            if (!(root["rescue"] is JObject section))
            {
                return null;
            }

            return new RescueBalance(Long(section, "patrollerWagePerDayTaler", "rescue"), Long(section, "moderateTreatmentFeeTaler", "rescue"),
                Long(section, "minorTreatmentFeeTaler", "rescue"));
        }

        /// <summary>The optional <c>snow</c> section (game-ui-hud-updates design §2): the snow depth melt and settling rates; null when absent.</summary>
        private static SnowBalance Snow(JObject root)
        {
            if (!(root["snow"] is JObject section))
            {
                return null;
            }

            return new SnowBalance(Double(section, "meltCmPerDegreeHour", "snow"), Double(section, "settleFractionPerHour", "snow"));
        }

        /// <summary>
        /// The <c>venues</c> section (game-play-food-drink-catalogue-expansion design §2): spend per visit by venue design id.
        /// Optional while parsing (an empty table when absent); the balance check asks for every venue design.
        /// </summary>
        private static Dictionary<string, long> Venues(JObject root)
        {
            var spend = new Dictionary<string, long>();
            if (!(root["venues"] is JObject))
            {
                return spend;
            }

            foreach (var (id, o, path) in Entries(root, "venues"))
            {
                spend[id] = Long(o, "spendPerVisitTaler", path);
            }

            return spend;
        }

        /// <summary>The optional <c>demolition</c> section (game-play-demolish-move-structures): the lift demolition fee; null when absent.</summary>
        private static DemolitionBalance Demolition(JObject root)
        {
            if (!(root["demolition"] is JObject section))
            {
                return null;
            }

            return new DemolitionBalance(Double(section, "liftFeeShare", "demolition"), Long(section, "minimumLiftFeeTaler", "demolition"));
        }

        /// <summary>
        /// Merges a partial override over a base document (design §3) and returns the merged copy; neither input
        /// changes. Objects merge key by key, a number, text or list replaces the base value, and every value the
        /// override does not name keeps its base value. An override key the base does not have throws a
        /// <see cref="FormatException"/> naming it, so typos are caught.
        /// </summary>
        public static JObject Merge(JObject baseDoc, JObject overrideDoc)
        {
            if (baseDoc == null)
            {
                throw new ArgumentNullException(nameof(baseDoc));
            }

            var merged = (JObject)baseDoc.DeepClone();
            if (overrideDoc != null)
            {
                MergeInto(merged, overrideDoc, string.Empty);
            }

            return merged;
        }

        /// <summary>
        /// The base file with every override merged over it in order, parsed and checked. Throws a
        /// <see cref="FormatException"/> for a typo in an override or a merged result that fails
        /// <see cref="BalanceValidator"/>, listing every problem.
        /// </summary>
        public static BalanceParameters Load(string baseJson, params string[] overrides)
        {
            var doc = ParseObject(baseJson, "The balance file");
            if (overrides != null)
            {
                for (var i = 0; i < overrides.Length; i++)
                {
                    doc = Merge(doc, ParseObject(overrides[i], $"Balance override {i + 1}"));
                }
            }

            var balance = Parse(doc);
            var problems = BalanceValidator.Check(balance);
            if (problems.Count > 0)
            {
                throw new FormatException("The merged balance has problems:\n" + string.Join("\n", problems));
            }

            return balance;
        }

        private static void MergeInto(JObject target, JObject source, string path)
        {
            foreach (var p in source.Properties())
            {
                var at = PathOf(path, p.Name);
                var existing = target[p.Name];
                if (existing == null)
                {
                    throw new FormatException($"The balance override has an unknown key '{p.Name}' at '{at}'.");
                }

                if (existing is JObject targetObject && p.Value is JObject sourceObject)
                {
                    MergeInto(targetObject, sourceObject, at);
                }
                else
                {
                    target[p.Name] = p.Value.DeepClone();
                }
            }
        }

        /// <summary>Parses <paramref name="json"/> as one JSON object; <paramref name="what"/> names it in the error.</summary>
        internal static JObject ParseObject(string json, string what)
        {
            try
            {
                return JObject.Parse(json ?? string.Empty);
            }
            catch (Newtonsoft.Json.JsonException e)
            {
                throw new FormatException(what + " is not valid JSON: " + e.Message, e);
            }
        }

        /// <summary>The path of <paramref name="key"/> under <paramref name="parent"/>, bracketed when the key has dots.</summary>
        internal static string PathOf(string parent, string key)
        {
            var part = key.IndexOf('.') >= 0 || key.IndexOf(' ') >= 0 ? "['" + key + "']" : key;
            if (string.IsNullOrEmpty(parent))
            {
                return part;
            }

            return part.StartsWith("[", StringComparison.Ordinal) ? parent + part : parent + "." + part;
        }

        /// <summary>The balance file key of a code name: kebab case (<c>FixedGripChair</c> is <c>fixed-grip-chair</c>).</summary>
        public static string KeyOf(string name)
        {
            name ??= string.Empty;
            var key = new System.Text.StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                {
                    key.Append('-');
                }

                key.Append(char.ToLowerInvariant(name[i]));
            }

            return key.ToString();
        }

        /// <summary>The <c>parking</c> section (game-play-parking-lot-upgrade): lot type prices, the fee, willingness and warning.</summary>
        private static ParkingBalance Parking(JObject root)
        {
            var section = Section(root, "parking", string.Empty);
            var typeSection = Section(section, "types", "parking");
            var types = new Dictionary<string, ParkingTypePrice>(StringComparer.Ordinal);
            foreach (var p in typeSection.Properties())
            {
                var path = PathOf("parking.types", p.Name);
                var o = p.Value as JObject ?? throw Missing(path, "an object");
                types[p.Name] = new ParkingTypePrice(Long(o, "baseTaler", path), Long(o, "perSpaceTaler", path), Double(o, "runningPerSpacePerHourTaler", path));
            }

            var fee = Section(section, "fee", "parking");
            if (!(section["willingness"] is JArray anchorArray))
            {
                throw Missing("parking.willingness", "a list of anchors");
            }

            var anchors = new List<ParkingWillingnessAnchor>();
            for (var i = 0; i < anchorArray.Count; i++)
            {
                var path = $"parking.willingness[{i}]";
                var o = anchorArray[i] as JObject ?? throw Missing(path, "an object");
                anchors.Add(new ParkingWillingnessAnchor((int)Long(o, "lifts", path), Double(o, "taler", path)));
            }

            var warning = Section(section, "tooExpensiveWarning", "parking");
            return new ParkingBalance(types, (int)Long(fee, "default", "parking.fee"), (int)Long(fee, "min", "parking.fee"), (int)Long(fee, "max", "parking.fee"),
                anchors, (int)Long(warning, "threshold", "parking.tooExpensiveWarning"), (int)Long(warning, "periodDays", "parking.tooExpensiveWarning"));
        }
        /// <summary>The <c>accommodation.nightlyValuePerGuest</c> tables: per table key, stars (1–5 as text keys) to Taler.</summary>
        private static NightlyValueTables NightlyValues(JObject root)
        {
            var section = Section(Section(root, "accommodation", string.Empty), "nightlyValuePerGuest", "accommodation");
            var tables = new Dictionary<string, IDictionary<int, long>>(StringComparer.Ordinal);
            foreach (var p in section.Properties())
            {
                var path = PathOf("accommodation.nightlyValuePerGuest", p.Name);
                var table = p.Value as JObject ?? throw Missing(path, "an object of stars to Taler");
                var values = new Dictionary<int, long>();
                foreach (var star in table.Properties())
                {
                    if (!int.TryParse(star.Name, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture,
                            out var stars))
                    {
                        throw Missing(PathOf(path, star.Name), "a star count as its key");
                    }

                    values[stars] = Long(table, star.Name, path);
                }

                tables[p.Name] = values;
            }

            return new NightlyValueTables(tables);
        }

        /// <summary>A player price range: <paramref name="defaultKey"/> of <paramref name="o"/> with the section's min and max.</summary>
        private static PlayerPriceRange Range(JObject o, string defaultKey, string path) =>
            new PlayerPriceRange((int)Long(o, defaultKey, path), (int)Long(o, "min", path), (int)Long(o, "max", path));

        private static FormatException Missing(string path, string what) =>
            new FormatException($"The balance file needs {what} at '{path}'.");

        private static JObject Section(JObject parent, string key, string parentPath)
        {
            var path = PathOf(parentPath, key);
            return parent[key] as JObject ?? throw Missing(path, "a section (object)");
        }

        private static IEnumerable<(string id, JObject entry, string path)> Entries(JObject root, string section)
        {
            var o = Section(root, section, string.Empty);
            var list = new List<(string, JObject, string)>();
            foreach (var p in o.Properties())
            {
                var path = PathOf(section, p.Name);
                list.Add((p.Name, p.Value as JObject ?? throw Missing(path, "an object"), path));
            }

            return list;
        }

        private static long Long(JObject o, string key, string parentPath)
        {
            var token = o[key];
            if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float))
            {
                throw Missing(PathOf(parentPath, key), "a number");
            }

            var value = (double)token;
            if (Math.Abs(value - Math.Round(value)) > 1e-9)
            {
                throw Missing(PathOf(parentPath, key), "a whole number");
            }

            return (long)Math.Round(value);
        }

        /// <summary>An optional list of numbers (null when the key is absent).</summary>
        private static float[] FloatList(JObject o, string key, string parentPath)
        {
            var token = o[key];
            if (token == null || token.Type == JTokenType.Null)
            {
                return null;
            }

            if (!(token is JArray array) || array.Count == 0 || array.Any(t => t.Type != JTokenType.Integer && t.Type != JTokenType.Float))
            {
                throw Missing(PathOf(parentPath, key), "a list of numbers");
            }

            return array.Select(t => (float)(double)t).ToArray();
        }

        private static double Double(JObject o, string key, string parentPath)
        {
            var token = o[key];
            if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float))
            {
                throw Missing(PathOf(parentPath, key), "a number");
            }

            return (double)token;
        }
    }
}
