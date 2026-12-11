using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// Demolition and moving (format 39, game-play-demolish-move-structures design §9): every structure's recorded build
    /// value, the slopes still emptying for demolition and the next id of every structure list, so an id freed by a
    /// demolition is never given out again after a load. Lifts emptying for demolition are saved as lift works
    /// (<c>Demolition</c>); moved buildings need nothing new, their footprint is already saved. An older save has none: no
    /// build values (the price-list fallback), no slope emptying and the counters worked out from the ids in the save.
    /// </summary>
    public sealed class DemolitionSnapshot
    {
        public List<BuildValueSnapshot> BuildValues = new List<BuildValueSnapshot>();

        /// <summary>The slopes closed to new skiers that go once their last skier is down.</summary>
        public List<int> ClosingSlopes = new List<int>();

        public int NextApartmentId = 1;
        public int NextHotelId = 1;
        public int NextLodgingId = 1;
        public int NextVenueId = 1;
        public int NextRetailId = 1;
        public int NextAmenityId = 1;
        public int NextServiceBuildingId = 1;
        public int NextVehicleId = 1;
        public int NextSkiGardenId = 1;
        public int NextSkiSchoolId = 1;
        public int NextParkingLotId = 1;
        public int NextSlopeId = 1;
        public int NextSlopeZoneId = 1;
    }

    public sealed class BuildValueSnapshot
    {
        public int Kind;
        public int Id;
        public long Taler;
    }

    /// <summary>Captures and restores the <see cref="DemolitionSnapshot"/>.</summary>
    internal static class DemolitionSaving
    {
        internal static DemolitionSnapshot Capture(GameSession session)
        {
            var s = new DemolitionSnapshot
            {
                ClosingSlopes = new List<int>(session.ClosingSlopes),
                NextApartmentId = session.Apartments.NextId,
                NextHotelId = session.Hotels.NextId,
                NextLodgingId = session.Lodging.NextId,
                NextVenueId = session.Venues.NextId,
                NextRetailId = session.Retail.NextId,
                NextAmenityId = session.Amenities.NextId,
                NextServiceBuildingId = session.ServiceBuildings.NextId,
                NextVehicleId = session.ServiceBuildings.NextVehicleId,
                NextSkiGardenId = session.SkiGardens.NextId,
                NextSkiSchoolId = session.SkiSchools.NextId,
                NextParkingLotId = session.ParkingLots.NextId,
                NextSlopeId = session.SlopeNetwork.NextSlopeId,
                NextSlopeZoneId = session.SlopeNetwork.NextZoneId,
            };
            foreach (var pair in session.BuildValues.Sorted())
            {
                s.BuildValues.Add(new BuildValueSnapshot { Kind = (int)pair.Key.Kind, Id = pair.Key.Id, Taler = pair.Value });
            }

            return s;
        }

        /// <summary>
        /// Restores after every structure list: a counter never goes below what the restored ids need. Null (an older save)
        /// leaves no build values and no slope emptying.
        /// </summary>
        internal static void Restore(GameSession session, DemolitionSnapshot s)
        {
            session.BuildValues.Clear();
            session.RestoreClosingSlopes(null);
            if (s == null)
            {
                return;
            }

            foreach (var v in s.BuildValues ?? new List<BuildValueSnapshot>())
            {
                session.BuildValues.Record(new StructureRef((StructureKind)v.Kind, v.Id), v.Taler);
            }

            session.RestoreClosingSlopes(s.ClosingSlopes);
            session.Apartments.NextId = Math.Max(session.Apartments.NextId, s.NextApartmentId);
            session.Hotels.NextId = Math.Max(session.Hotels.NextId, s.NextHotelId);
            session.Lodging.NextId = Math.Max(session.Lodging.NextId, s.NextLodgingId);
            session.Venues.NextId = Math.Max(session.Venues.NextId, s.NextVenueId);
            session.Retail.NextId = Math.Max(session.Retail.NextId, s.NextRetailId);
            session.Amenities.NextId = Math.Max(session.Amenities.NextId, s.NextAmenityId);
            session.ServiceBuildings.NextId = Math.Max(session.ServiceBuildings.NextId, s.NextServiceBuildingId);
            session.ServiceBuildings.NextVehicleId = Math.Max(session.ServiceBuildings.NextVehicleId, s.NextVehicleId);
            session.SkiGardens.NextId = Math.Max(session.SkiGardens.NextId, s.NextSkiGardenId);
            session.SkiSchools.NextId = Math.Max(session.SkiSchools.NextId, s.NextSkiSchoolId);
            session.ParkingLots.NextId = Math.Max(session.ParkingLots.NextId, s.NextParkingLotId);
            session.SlopeNetwork.NextSlopeId = Math.Max(session.SlopeNetwork.NextSlopeId, s.NextSlopeId);
            session.SlopeNetwork.NextZoneId = Math.Max(session.SlopeNetwork.NextZoneId, s.NextSlopeZoneId);
        }
    }
}
