using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Simulation.Visitors
{
    /// <summary>Stay guests sleep in an apartment or hotel; day visitors come by car to a parking lot (visitor-arrivals spec).</summary>
    public enum VisitorKind
    {
        StayGuest,
        DayVisitor,
    }

    /// <summary>Skill levels (simulator.md §4), each matching the hardest colour the visitor can ski.</summary>
    public enum VisitorSkill
    {
        Beginner,
        Novice,
        Intermediate,
        Advanced,
        Expert,
    }

    /// <summary>Where a visitor sleeps or parks. Saved by name; new kinds are only ever appended.</summary>
    public enum VisitorHomeKind
    {
        Apartment,
        Hotel,
        ParkingLot,

        /// <summary>A chalet, guesthouse or hostel (game-play-chalets-guesthouses-hostels).</summary>
        Lodging,
    }

    /// <summary>How a home kind maps onto structures and network places.</summary>
    public static class VisitorHomeKinds
    {
        /// <summary>The structure an accommodation home is (a parking lot maps to nothing useful and is never asked).</summary>
        public static Mogul.Simulation.Structures.StructureRef StructureOf(VisitorHomeKind kind, int id) =>
            new Mogul.Simulation.Structures.StructureRef(kind switch
            {
                VisitorHomeKind.Hotel => Mogul.Simulation.Structures.StructureKind.Hotel,
                VisitorHomeKind.Lodging => Mogul.Simulation.Structures.StructureKind.Lodging,
                _ => Mogul.Simulation.Structures.StructureKind.Apartment,
            }, id);

        /// <summary>The home kind of an accommodation structure kind (apartment, hotel or lodging).</summary>
        public static VisitorHomeKind Of(Mogul.Simulation.Structures.StructureKind kind) => kind switch
        {
            Mogul.Simulation.Structures.StructureKind.Hotel => VisitorHomeKind.Hotel,
            Mogul.Simulation.Structures.StructureKind.Lodging => VisitorHomeKind.Lodging,
            _ => VisitorHomeKind.Apartment,
        };

        public static NetworkPlaceKind PlaceKindOf(VisitorHomeKind kind) => kind switch
        {
            VisitorHomeKind.Hotel => NetworkPlaceKind.Hotel,
            VisitorHomeKind.ParkingLot => NetworkPlaceKind.ParkingLot,
            VisitorHomeKind.Lodging => NetworkPlaceKind.Lodging,
            _ => NetworkPlaceKind.Apartment,
        };
    }

    /// <summary>The agent states (game-play-visitor-spawning design §4, a subset of simulator.md §5).</summary>
    public enum VisitorState
    {
        /// <summary>Not yet arrived (an accepted group waiting for its arrival time).</summary>
        Expected,
        InAccommodation,
        Walking,
        Queueing,
        Riding,
        Skiing,
        InVenue,
        Stuck,
        Leaving,
    }

    public static class VisitorSkills
    {
        /// <summary>The hardest colour a skill level can ski (simulator.md §4).</summary>
        public static PisteColour Hardest(VisitorSkill skill) => skill switch
        {
            VisitorSkill.Beginner => PisteColour.Green,
            VisitorSkill.Novice => PisteColour.Blue,
            VisitorSkill.Intermediate => PisteColour.Red,
            _ => PisteColour.Black,
        };

        /// <summary>Whether <paramref name="skill"/> enjoys <paramref name="colour"/> most (simulator.md §4).</summary>
        public static bool Enjoys(VisitorSkill skill, PisteColour colour) => skill switch
        {
            VisitorSkill.Beginner => colour == PisteColour.Green,
            VisitorSkill.Novice => colour <= PisteColour.Blue,
            VisitorSkill.Intermediate => colour == PisteColour.Blue || colour == PisteColour.Red,
            VisitorSkill.Advanced => colour >= PisteColour.Red,
            _ => colour == PisteColour.Black,
        };

        public static bool CanSki(VisitorSkill skill, PisteColour colour) => colour <= Hardest(skill);
    }
}
