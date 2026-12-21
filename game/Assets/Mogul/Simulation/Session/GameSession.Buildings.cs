using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services.SkiSchool;

namespace Mogul.Simulation.Session
{
    /// <summary>Ski gardens and ski schools, and the one footprint set every building check uses (assets-ski-school design §4–5).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The ski gardens built in this game.</summary>
        public SkiGardenRegistry SkiGardens { get; } = new SkiGardenRegistry();

        /// <summary>The ski schools built in this game, with their instructors.</summary>
        public SkiSchoolRegistry SkiSchools { get; } = new SkiSchoolRegistry();

        /// <summary>
        /// The footprints of every built apartment, lodging building, service building, retail building, amenity, parking lot,
        /// ski garden and ski school (a new list per call):
        /// the one overlap set of the apartment, service building, garden and school checks and of the flatten check,
        /// so each sees all the others. Lifts and pistes are not in it.
        /// </summary>
        public IReadOnlyList<BuildingFootprint> BuildingFootprints()
        {
            var all = new List<BuildingFootprint>(Apartments.Footprints.Count + ServiceBuildings.Footprints.Count
                                                  + SkiGardens.Footprints.Count + SkiSchools.Footprints.Count);
            all.AddRange(Apartments.Footprints);
            all.AddRange(ServiceBuildings.Footprints);
            all.AddRange(SkiGardens.Footprints);
            all.AddRange(SkiSchools.Footprints);
            all.AddRange(ParkingLots.Footprints);
            all.AddRange(Retail.Footprints);
            all.AddRange(Lodging.Footprints);
            all.AddRange(Amenities.Footprints);
            all.AddRange(Venues.Footprints);
            all.AddRange(Hotels.Footprints);
            return all;
        }
    }
}
