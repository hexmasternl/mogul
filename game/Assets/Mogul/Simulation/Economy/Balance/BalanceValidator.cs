using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;

namespace Mogul.Simulation.Economy
{
    /// <summary>The catalogue ids a balance file must price (design §4).</summary>
    public sealed class BalanceCatalogues
    {
        public BalanceCatalogues(IEnumerable<string> liftIds, IEnumerable<string> buildingIds, IEnumerable<string> optionKeys, IEnumerable<string> areaIds,
            IEnumerable<string> inspectionKeys = null, IEnumerable<string> venueIds = null)
        {
            VenueIds = (venueIds ?? Enumerable.Empty<string>()).ToArray();
            InspectionKeys = (inspectionKeys ?? ((Maintenance.LiftKind[])Enum.GetValues(typeof(Maintenance.LiftKind))).Select(k => BalanceFile.KeyOf(k.ToString()))).ToArray();
            LiftIds = (liftIds ?? Enumerable.Empty<string>()).ToArray();
            BuildingIds = (buildingIds ?? Enumerable.Empty<string>()).ToArray();
            OptionKeys = (optionKeys ?? Enumerable.Empty<string>()).ToArray();
            AreaIds = (areaIds ?? Enumerable.Empty<string>()).ToArray();
        }

        public IReadOnlyList<string> LiftIds { get; }

        public IReadOnlyList<string> BuildingIds { get; }

        public IReadOnlyList<string> OptionKeys { get; }

        /// <summary>Every food and drink design id, legacy included: each needs a spend per visit.</summary>
        public IReadOnlyList<string> VenueIds { get; }

        public IReadOnlyList<string> AreaIds { get; }

        /// <summary>The lift kind keys that need an inspection fee.</summary>
        public IReadOnlyList<string> InspectionKeys { get; }

        /// <summary>
        /// The game's catalogues: every lift type; the hotel, apartment, lodging, retail, amenity and parking designs;
        /// every accommodation option; and every lockable area of the unlock table.
        /// </summary>
        public static BalanceCatalogues Game => new BalanceCatalogues(
            TowLiftCatalogue.All.Select(t => t.Id)
                .Concat(ChairLiftCatalogue.All.Select(t => t.Id))
                .Concat(DetachableLiftCatalogue.All.Select(t => t.Id))
                .Concat(GondolaLiftCatalogue.All.Select(t => t.Id))
                .Concat(CableCarCatalogue.All.Select(t => t.Id)),
            HotelCatalogue.All.Select(d => d.Id)
                .Concat(ApartmentCatalogue.All.Select(d => d.Id))
                .Concat(LodgingCatalogue.All.Select(d => d.Id))
                .Concat(Services.Retail.RetailCatalogue.All.Select(d => d.Id))
                .Concat(Services.Amenities.AmenityCatalogue.All.Select(d => d.Id))
                .Concat(new[] { Visitors.ParkingLotDesign.Id })
                .Concat(Services.FoodAndDrink.VenueCatalogue.All.Select(d => d.Id)),
            ((AccommodationOption[])Enum.GetValues(typeof(AccommodationOption))).Select(AccommodationOptionTable.KeyOf),
            Progression.AreaUnlockSettings.Default.Offers.Select(o => o.AreaId),
            venueIds: Services.FoodAndDrink.VenueCatalogue.All.Select(d => d.Id));
    }

    /// <summary>
    /// Checks a balance file (balance-parameters spec "The balance file is checked", design §4) and returns every
    /// problem as text that names the value it is about; an empty list means the file is clean.
    /// </summary>
    public static class BalanceValidator
    {
        /// <summary>The lift tiers that must rise in every figure, cheapest first (build-costs "Bigger and more luxurious costs more").</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string>> LiftTiers = new IReadOnlyList<string>[]
        {
            new[]
            {
                TowLiftCatalogue.ButtonId, TowLiftCatalogue.TBarId, ChairLiftCatalogue.DoubleId, ChairLiftCatalogue.TripleId,
                ChairLiftCatalogue.QuadId, DetachableLiftCatalogue.QuadId, DetachableLiftCatalogue.SixId, DetachableLiftCatalogue.EightId,
                GondolaLiftCatalogue.Gondola8Id, GondolaLiftCatalogue.Gondola10Id,
            },
            new[] { CableCarCatalogue.CableCar80Id, CableCarCatalogue.CableCar100Id, CableCarCatalogue.CableCar150Id },
        };

        /// <summary>Checks <paramref name="balance"/> against the game's catalogues.</summary>
        public static List<string> Check(BalanceParameters balance) => Check(balance, BalanceCatalogues.Game);

        public static List<string> Check(BalanceParameters balance, BalanceCatalogues catalogues)
        {
            if (balance == null)
            {
                throw new ArgumentNullException(nameof(balance));
            }

            catalogues ??= BalanceCatalogues.Game;
            var problems = new List<string>();
            Coverage(problems, "lifts", "lift type", catalogues.LiftIds, balance.Lifts.Keys);
            Coverage(problems, "buildings", "building design", catalogues.BuildingIds, balance.Buildings.Keys);
            Coverage(problems, "options", "accommodation option", catalogues.OptionKeys, balance.Options.Keys);
            Coverage(problems, "venues", "venue design", catalogues.VenueIds, balance.VenueSpendPerVisitTaler.Keys);
            foreach (var pair in balance.VenueSpendPerVisitTaler)
            {
                Positive(problems, BalanceFile.PathOf("venues", pair.Key) + ".spendPerVisitTaler", pair.Value);
            }

            VenueRunningCosts(problems, balance, catalogues.VenueIds);
            Coverage(problems, "areas", "area", catalogues.AreaIds, balance.AreaLandTaler.Keys);

            Positive(problems, "start.balanceTaler", balance.Start.BalanceTaler);
            foreach (var pair in balance.Lifts)
            {
                var path = BalanceFile.PathOf("lifts", pair.Key);
                Positive(problems, path + ".stationTaler", pair.Value.StationTaler);
                Positive(problems, path + ".perMetreTaler", pair.Value.PerMetreTaler);
                Positive(problems, path + ".runningPerHourTaler", pair.Value.RunningPerHourTaler);
            }

            foreach (var pair in balance.Buildings)
            {
                var path = BalanceFile.PathOf("buildings", pair.Key);
                Positive(problems, path + ".buildTaler", pair.Value.BuildTaler);
                Positive(problems, path + ".runningPerHourTaler", pair.Value.RunningPerHourTaler);
            }

            foreach (var pair in balance.Options)
            {
                var path = BalanceFile.PathOf("options", pair.Key);
                Positive(problems, path + ".buildTaler", pair.Value.BuildTaler);
                Positive(problems, path + ".runningPerDayTaler", pair.Value.RunningPerDayTaler);
            }

            foreach (var pair in balance.AreaLandTaler)
            {
                Positive(problems, BalanceFile.PathOf("areas", pair.Key) + ".landTaler", pair.Value);
            }

            var t = balance.Terrain;
            Positive(problems, "terrain.perTreeTaler", t.PerTreeTaler);
            Positive(problems, "terrain.perRockTaler", t.PerRockTaler);
            Positive(problems, "terrain.perCubicMetreTaler", t.PerCubicMetreTaler);
            Positive(problems, "terrain.perSquareMetreTaler", t.PerSquareMetreTaler);
            Positive(problems, "terrain.perSlopeMetreTaler", t.PerSlopeMetreTaler);
            Positive(problems, "staff.mechanicWagePerDayTaler", balance.Staff.MechanicWagePerDayTaler);
            Positive(problems, "staff.winchGroomerConversionTaler", balance.Staff.WinchGroomerConversionTaler);
            Positive(problems, "staff.instructorWagePerDayTaler", balance.Staff.InstructorWagePerDayTaler);
            Coverage(problems, "inspections", "lift kind", catalogues.InspectionKeys, balance.InspectionFeeTaler.Keys);
            foreach (var pair in balance.InspectionFeeTaler)
            {
                Positive(problems, BalanceFile.PathOf("inspections", pair.Key), pair.Value);
            }
            if (balance.Research.TalerPerPoint <= 0)
            {
                problems.Add("research.talerPerPoint must be above zero.");
            }

            TierOrder(problems, balance);
            BuildingOrder(problems, balance);
            var stepsOk = RoundingSteps(problems, balance.RoundingSteps);
            if (stepsOk)
            {
                Round(problems, balance.RoundingSteps, "start.balanceTaler", balance.Start.BalanceTaler);
                foreach (var pair in balance.Buildings)
                {
                    Round(problems, balance.RoundingSteps, BalanceFile.PathOf("buildings", pair.Key) + ".buildTaler", pair.Value.BuildTaler);
                }

                foreach (var pair in balance.Options)
                {
                    Round(problems, balance.RoundingSteps, BalanceFile.PathOf("options", pair.Key) + ".buildTaler", pair.Value.BuildTaler);
                }

                foreach (var pair in balance.AreaLandTaler)
                {
                    Round(problems, balance.RoundingSteps, BalanceFile.PathOf("areas", pair.Key) + ".landTaler", pair.Value);
                }

                foreach (var pair in balance.InspectionFeeTaler)
                {
                    Round(problems, balance.RoundingSteps, BalanceFile.PathOf("inspections", pair.Key), pair.Value);
                }
            }

            PlayerPrices(problems, balance.PlayerPrices);
            SeasonPasses(problems, balance.SeasonPasses);
            NightlyValues(problems, balance.NightlyValues, balance.Visitors.PriceReputationWeight);
            problems.AddRange(balance.Parking.Problems(Visitors.ParkingLotTypes.Small.Id, Visitors.ParkingLotTypes.Large.Id,
                Visitors.ParkingLotTypes.Small.DefaultSpaces, Visitors.ParkingLotTypes.Large.DefaultSpaces));
            problems.AddRange(balance.Bank.Problems());
            problems.AddRange(balance.Snow.Problems());
            problems.AddRange(balance.Rescue.Problems());
            return problems;
        }

        /// <summary>A venue's running cost per hour may be at most this many Tl per Tl 100,000 of its build cost.</summary>
        public const long VenueMaxRunningPerHundredThousand = 2;

        /// <summary>
        /// "Fairly low running cost" (game-play-food-drink-catalogue-expansion design §2): every venue's running cost per
        /// hour is at most Tl 2 per Tl 100,000 of build cost.
        /// </summary>
        private static void VenueRunningCosts(List<string> problems, BalanceParameters balance, IReadOnlyList<string> venueIds)
        {
            foreach (var id in venueIds)
            {
                if (balance.Buildings.TryGetValue(id, out var price)
                    && price.RunningPerHourTaler * 100_000L > VenueMaxRunningPerHundredThousand * price.BuildTaler)
                {
                    problems.Add($"{BalanceFile.PathOf("buildings", id)}.runningPerHourTaler is above Tl {VenueMaxRunningPerHundredThousand} per Tl 100,000 of build cost for a venue.");
                }
            }
        }

        /// <summary>Whether <paramref name="taler"/> is already a multiple of the step for its size.</summary>
        public static bool IsRound(long taler, IReadOnlyList<RoundingStep> steps)
        {
            if (taler <= 0)
            {
                return taler == 0;
            }

            foreach (var s in steps)
            {
                if (taler >= s.FromTaler)
                {
                    return s.StepTaler > 0 && taler % s.StepTaler == 0;
                }
            }

            return true;
        }

        private static void Coverage(List<string> problems, string section, string what, IReadOnlyList<string> catalogue, IEnumerable<string> entries)
        {
            var have = new HashSet<string>(entries, StringComparer.Ordinal);
            foreach (var id in catalogue)
            {
                if (!have.Contains(id))
                {
                    problems.Add($"{id} has no balance entry ({what}, section '{section}').");
                }
            }

            var known = new HashSet<string>(catalogue, StringComparer.Ordinal);
            foreach (var id in have)
            {
                if (!known.Contains(id))
                {
                    problems.Add($"{BalanceFile.PathOf(section, id)} is not a known {what}.");
                }
            }
        }

        private static void Positive(List<string> problems, string path, long value)
        {
            if (value <= 0)
            {
                problems.Add($"{path} must be above zero (is {value}).");
            }
        }

        private static void TierOrder(List<string> problems, BalanceParameters balance)
        {
            foreach (var tier in LiftTiers)
            {
                for (var i = 1; i < tier.Count; i++)
                {
                    if (!balance.Lifts.TryGetValue(tier[i - 1], out var lower) || !balance.Lifts.TryGetValue(tier[i], out var higher))
                    {
                        continue;
                    }

                    if (higher.StationTaler <= lower.StationTaler)
                    {
                        problems.Add($"Lift tier order for the station price: {tier[i]} must cost more than {tier[i - 1]}.");
                    }

                    if (higher.PerMetreTaler <= lower.PerMetreTaler)
                    {
                        problems.Add($"Lift tier order for the price per metre: {tier[i]} must cost more than {tier[i - 1]}.");
                    }

                    if (higher.RunningPerHourTaler <= lower.RunningPerHourTaler)
                    {
                        problems.Add($"Lift tier order for the running cost: {tier[i]} must cost more than {tier[i - 1]}.");
                    }
                }
            }
        }

        private static void BuildingOrder(List<string> problems, BalanceParameters balance)
        {
            var hotelSizes = new[] { HotelSize.Small, HotelSize.Medium, HotelSize.Large };
            foreach (var variant in new[] { HotelVariant.Regular, HotelVariant.Luxurious })
            {
                Rising(problems, balance, hotelSizes.Select(s => HotelCatalogue.IdOf(s, variant)).ToArray());
            }

            foreach (var size in hotelSizes)
            {
                Rising(problems, balance, HotelCatalogue.IdOf(size, HotelVariant.Regular), HotelCatalogue.IdOf(size, HotelVariant.Luxurious));
            }

            var apartmentSizes = new[] { ApartmentSize.Small, ApartmentSize.Medium, ApartmentSize.Double, ApartmentSize.Large };
            foreach (var variant in new[] { ApartmentVariant.Regular, ApartmentVariant.Luxurious })
            {
                Rising(problems, balance, apartmentSizes.Select(s => ApartmentCatalogue.IdOf(s, variant)).ToArray());
            }

            foreach (var size in apartmentSizes)
            {
                Rising(problems, balance, ApartmentCatalogue.IdOf(size, ApartmentVariant.Regular), ApartmentCatalogue.IdOf(size, ApartmentVariant.Luxurious));
            }
        }

        private static void Rising(List<string> problems, BalanceParameters balance, params string[] ids)
        {
            for (var i = 1; i < ids.Length; i++)
            {
                if (!balance.Buildings.TryGetValue(ids[i - 1], out var lower) || !balance.Buildings.TryGetValue(ids[i], out var higher))
                {
                    continue;
                }

                if (higher.BuildTaler <= lower.BuildTaler)
                {
                    problems.Add($"Building order for the build cost: {ids[i]} must cost more than {ids[i - 1]}.");
                }

                if (higher.RunningPerHourTaler <= lower.RunningPerHourTaler)
                {
                    problems.Add($"Building order for the running cost: {ids[i]} must cost more than {ids[i - 1]}.");
                }
            }
        }

        private static bool RoundingSteps(List<string> problems, IReadOnlyList<RoundingStep> steps)
        {
            var before = problems.Count;
            if (steps.Count == 0)
            {
                problems.Add("rounding.steps is empty.");
                return false;
            }

            for (var i = 0; i < steps.Count; i++)
            {
                if (steps[i].StepTaler <= 0)
                {
                    problems.Add($"rounding.steps[{i}].step must be above zero.");
                }

                if (i > 0 && steps[i].FromTaler >= steps[i - 1].FromTaler)
                {
                    problems.Add($"rounding.steps[{i}].from must be below the step before it (descending order).");
                }
            }

            if (steps[steps.Count - 1].FromTaler != 0)
            {
                problems.Add("rounding.steps needs a last step from 0.");
            }

            return problems.Count == before;
        }

        private static void Round(List<string> problems, IReadOnlyList<RoundingStep> steps, string path, long value)
        {
            if (value > 0 && !IsRound(value, steps))
            {
                problems.Add($"{path} is not round by the rounding steps (is {value}).");
            }
        }

        private static void InRange(List<string> problems, string path, PlayerPriceRange range)
        {
            if (range.MinTaler > range.MaxTaler || range.DefaultTaler < range.MinTaler || range.DefaultTaler > range.MaxTaler)
            {
                problems.Add($"{path} lies outside its limits {range.MinTaler}–{range.MaxTaler}.");
            }
        }

        private static void SeasonPasses(List<string> problems, SeasonPassBalance s)
        {
            if (s.LocalBuyersBase < 0)
            {
                problems.Add("seasonPasses.localBuyersBase must not be negative.");
            }

            if (s.FullAcceptanceRatio < 0f || s.ZeroAcceptanceRatio <= s.FullAcceptanceRatio)
            {
                problems.Add("seasonPasses: zeroAcceptanceRatio must be above fullAcceptanceRatio, and both at least 0.");
            }

            if (s.WeekdayVisitRate < 0f || s.WeekdayVisitRate > 1f || s.WeekendVisitRate < 0f || s.WeekendVisitRate > 1f)
            {
                problems.Add("seasonPasses: the visit rates must lie from 0 to 1.");
            }
        }

        private static void PlayerPrices(List<string> problems, PlayerPrices prices)
        {
            foreach (var passId in new[] { PassPrices.OneDayId, PassPrices.ThreeDayId, PassPrices.FiveDayId, PassPrices.SevenDayId, PassPrices.SeasonId })
            {
                if (!prices.LiftPassDefaults.ContainsKey(passId))
                {
                    problems.Add($"{passId} has no balance entry (lift pass, section 'playerPrices.liftPasses').");
                }
            }

            foreach (var pair in prices.LiftPassDefaults)
            {
                if (pair.Value < prices.LiftPassMin || pair.Value > prices.LiftPassMax)
                {
                    problems.Add($"playerPrices.liftPasses.{pair.Key} lies outside its limits {prices.LiftPassMin}–{prices.LiftPassMax}.");
                }
            }

            if (prices.LiftPassMin > prices.LiftPassMax)
            {
                problems.Add("playerPrices.liftPasses: min is above max.");
            }

            var rental = prices.Rental;
            if (rental.MinTaler > rental.MaxTaler || rental.DefaultTaler < rental.MinTaler || rental.DefaultTaler > rental.MaxTaler)
            {
                problems.Add($"playerPrices.rental.default lies outside its limits {rental.MinTaler}–{rental.MaxTaler}.");
            }

            InRange(problems, "playerPrices.lockers.default", prices.Lockers);
            InRange(problems, "playerPrices.lessons.kidsGroup", prices.KidsGroupLesson);
            InRange(problems, "playerPrices.lessons.adultGroup", prices.AdultGroupLesson);
            InRange(problems, "playerPrices.lessons.private", prices.PrivateLesson);
            InRange(problems, "playerPrices.pricePeriods.default", prices.PricePeriodPercent);
            if (prices.PricePeriodStep <= 0 || prices.PricePeriodPercent.MinTaler % Math.Max(1, prices.PricePeriodStep) != 0
                                              || prices.PricePeriodPercent.MaxTaler % Math.Max(1, prices.PricePeriodStep) != 0
                                              || prices.PricePeriodPercent.DefaultTaler % Math.Max(1, prices.PricePeriodStep) != 0)
            {
                problems.Add("playerPrices.pricePeriods: step must be above 0 and divide min, max and default.");
            }

            if (prices.NightlyMin > prices.NightlyMax)
            {
                problems.Add("playerPrices.nightly: min is above max.");
            }
        }

        private static void NightlyValues(List<string> problems, NightlyValueTables tables, float priceReputationWeight)
        {
            if (priceReputationWeight < 0f || priceReputationWeight > 1f)
            {
                problems.Add($"visitors.priceReputationWeight must lie from 0 to 1 (is {priceReputationWeight}).");
            }

            const string section = "accommodation.nightlyValuePerGuest";
            Coverage(problems, section, "accommodation type", NightlyValueTables.Keys, tables.Tables.Keys);
            foreach (var pair in tables.Tables)
            {
                var path = BalanceFile.PathOf(section, pair.Key);
                if (pair.Value.Count == 0)
                {
                    problems.Add($"{path} has no stars.");
                }

                long? previous = null;
                foreach (var star in pair.Value)
                {
                    if (star.Key < 1 || star.Key > 5)
                    {
                        problems.Add($"{path}.{star.Key} is not a star from 1 to 5.");
                    }

                    Positive(problems, $"{path}.{star.Key}", star.Value);
                    if (previous.HasValue && star.Value <= previous.Value)
                    {
                        problems.Add($"{path}.{star.Key} must be above the star below it ({star.Value} is not above {previous.Value}).");
                    }

                    previous = star.Value;
                }
            }
        }
    }
}
