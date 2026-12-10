using Mogul.Simulation.Economy.Banking;

namespace Mogul.Simulation.Session
{
    /// <summary>The bank: loans, overdraft interest and the debt rules (game-play-bank-loans design §1, §2).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The resort's loans, days below zero, debt status and collateral.</summary>
        public Bank Bank { get; private set; }

        private void InitBanking() => Bank = new Bank(Ledger, Finance, Balance.Bank);

        /// <summary>
        /// A save from before format 34 (game-play-bank-loans design §7): no loans, a count of 0 and a normal status (the
        /// restore already cleared the bank), and a collateral register of every standing structure at its current
        /// price-list quote (no clearing) plus the land price of every bought area.
        /// </summary>
        private void MigrateBank(Mogul.Simulation.Saving.SaveSnapshot snapshot)
        {
            foreach (var pair in BuildDates.Sorted())
            {
                Bank.Collateral.Add(pair.Key, ListPriceOf(pair.Key));
            }

            var revealed = snapshot.Progression?.RevealedAreas;
            if (revealed == null)
            {
                return;
            }

            foreach (var area in revealed)
            {
                if (Balance.TryGetLandTaler(area, out var land))
                {
                    Bank.Collateral.AddLand(land);
                }
            }
        }

        /// <summary>The current price-list price of a standing structure without clearing: a lift's line, a building's design.</summary>
        public long ListPriceOf(Mogul.Simulation.Structures.StructureRef structure)
        {
            var prices = Prices;
            string design;
            switch (structure.Kind)
            {
                case Mogul.Simulation.Structures.StructureKind.Lift:
                    return Lifts.TypeIdOf(structure.Id) != null ? LinePriceOf(structure.Id) : 0;
                case Mogul.Simulation.Structures.StructureKind.Apartment:
                    design = Apartments.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.Hotel:
                    design = Hotels.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.Lodging:
                    design = Lodging.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.Venue:
                    design = Venues.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.ServiceBuilding:
                    design = ServiceBuildings.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.Retail:
                    design = Retail.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.Amenity:
                    design = Amenities.Find(structure.Id)?.DesignId;
                    break;
                case Mogul.Simulation.Structures.StructureKind.SkiSchool:
                    design = SkiSchools.Find(structure.Id) != null ? Mogul.Simulation.Services.SkiSchool.SkiSchoolCatalogue.SkiSchoolId : null;
                    break;
                default:
                    return 0;
            }

            return design != null && prices.TryGetBuilding(design, out var p) ? p.BuildTaler : 0;
        }
    }
}
