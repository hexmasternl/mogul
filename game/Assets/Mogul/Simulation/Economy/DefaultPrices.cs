using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The placeholder price table (game-play-economy design §2), keyed by the catalogues' stable ids. Tuning the
    /// economy is a change to this table only. A new catalogue type needs an entry here (a test names the missing one).
    /// </summary>
    public static class DefaultPrices
    {
        public const long PerTreeTaler = 400;
        public const long PerRockTaler = 1_500;
        public const long PerCubicMetreTaler = 25;
        public const long PerSquareMetreTaler = 4;

        /// <summary>Slope preparation and markers per metre of centre line (game-play-slope-creator design §6).</summary>
        public const long PerSlopeMetreTaler = 30;

        /// <summary>Provisional parking lot build and running prices (game-play-visitor-spawning design §7).</summary>
        public const long ParkingLotTaler = 40_000;

        public const long ParkingLotRunningPerHourTaler = 8;

        /// <summary>The game's price list.</summary>
        public static readonly PriceList List = Build();

        private static PriceList Build()
        {
            var lifts = new Dictionary<string, LiftPrice>
            {
                [TowLiftCatalogue.ButtonId] = new LiftPrice(50_000, 250, 60),
                [TowLiftCatalogue.TBarId] = new LiftPrice(150_000, 600, 90),
                [ChairLiftCatalogue.DoubleId] = new LiftPrice(400_000, 1_200, 200),
                [ChairLiftCatalogue.TripleId] = new LiftPrice(500_000, 1_500, 240),
                [ChairLiftCatalogue.QuadId] = new LiftPrice(600_000, 1_800, 280),
                [DetachableLiftCatalogue.QuadId] = new LiftPrice(2_500_000, 4_000, 500),
                [DetachableLiftCatalogue.SixId] = new LiftPrice(3_000_000, 4_800, 650),
                [DetachableLiftCatalogue.EightId] = new LiftPrice(3_600_000, 5_600, 800),
                [Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola8Id] = new LiftPrice(4_200_000, 6_400, 950),
                [Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola10Id] = new LiftPrice(4_800_000, 7_200, 1_100),
                [Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar80Id] = new LiftPrice(6_000_000, 6_000, 1_200),
                [Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar100Id] = new LiftPrice(7_000_000, 6_500, 1_400),
                [Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar150Id] = new LiftPrice(9_000_000, 7_500, 1_800),
            };

            var buildings = new Dictionary<string, BuildingPrice>();
            Hotel(buildings, HotelSize.Small, 4_000_000, 6_500_000, 120, 200);
            Hotel(buildings, HotelSize.Medium, 9_000_000, 14_000_000, 260, 420);
            Hotel(buildings, HotelSize.Large, 22_000_000, 35_000_000, 600, 950);
            Apartment(buildings, ApartmentSize.Small, 400_000, 650_000, 15, 25);
            Apartment(buildings, ApartmentSize.Medium, 600_000, 950_000, 25, 40);
            Apartment(buildings, ApartmentSize.Double, 900_000, 1_400_000, 35, 55);
            Apartment(buildings, ApartmentSize.Large, 1_300_000, 2_000_000, 50, 80);
            // Lodging (lodging-catalogue "Lodging in the price list"): Small, Medium, Large build cost, then running cost per hour.
            Lodging(buildings, LodgingType.Chalet, 700_000, 1_000_000, 1_600_000, 30, 45, 70);
            Lodging(buildings, LodgingType.Guesthouse, 500_000, 800_000, 1_200_000, 20, 35, 50);
            Lodging(buildings, LodgingType.Hostel, 600_000, 1_100_000, 1_800_000, 25, 45, 70);
            buildings[Mogul.Simulation.Visitors.ParkingLotDesign.Id] = new BuildingPrice(ParkingLotTaler, ParkingLotRunningPerHourTaler);

            // Provisional retail prices (retail-catalogue spec): the village design of each kind costs more.
            buildings[Mogul.Simulation.Services.Retail.RetailCatalogue.SkiRentalId] = new BuildingPrice(250_000, 20);
            buildings[Mogul.Simulation.Services.Retail.RetailCatalogue.SlopeSideRentalId] = new BuildingPrice(150_000, 14);
            buildings[Mogul.Simulation.Services.Retail.RetailCatalogue.SportsShopId] = new BuildingPrice(180_000, 15);
            buildings[Mogul.Simulation.Services.Retail.RetailCatalogue.SlopeSideShopId] = new BuildingPrice(90_000, 10);

            // Provisional amenity prices (amenity-catalogue spec).
            buildings[Mogul.Simulation.Services.Amenities.AmenityCatalogue.PassOfficeId] = new BuildingPrice(80_000, 8);
            buildings[Mogul.Simulation.Services.Amenities.AmenityCatalogue.LockersId] = new BuildingPrice(60_000, 4);
            buildings[Mogul.Simulation.Services.Amenities.AmenityCatalogue.ToiletsId] = new BuildingPrice(40_000, 5);
            return new PriceList(lifts, buildings, PerTreeTaler, PerRockTaler, PerCubicMetreTaler, PerSquareMetreTaler, PerSlopeMetreTaler);
        }

        private static void Hotel(Dictionary<string, BuildingPrice> to, HotelSize size, long regular, long luxurious, long regularRun, long luxuriousRun)
        {
            to[HotelCatalogue.IdOf(size, HotelVariant.Regular)] = new BuildingPrice(regular, regularRun);
            to[HotelCatalogue.IdOf(size, HotelVariant.Luxurious)] = new BuildingPrice(luxurious, luxuriousRun);
        }

        private static void Lodging(Dictionary<string, BuildingPrice> to, LodgingType type, long small, long medium, long large,
            long smallRun, long mediumRun, long largeRun)
        {
            to[LodgingCatalogue.IdOf(type, LodgingSize.Small)] = new BuildingPrice(small, smallRun);
            to[LodgingCatalogue.IdOf(type, LodgingSize.Medium)] = new BuildingPrice(medium, mediumRun);
            to[LodgingCatalogue.IdOf(type, LodgingSize.Large)] = new BuildingPrice(large, largeRun);
        }

        private static void Apartment(Dictionary<string, BuildingPrice> to, ApartmentSize size, long regular, long luxurious, long regularRun,
            long luxuriousRun)
        {
            to[ApartmentCatalogue.IdOf(size, ApartmentVariant.Regular)] = new BuildingPrice(regular, regularRun);
            to[ApartmentCatalogue.IdOf(size, ApartmentVariant.Luxurious)] = new BuildingPrice(luxurious, luxuriousRun);
        }
    }
}
