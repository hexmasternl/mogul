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

        /// <summary>In a ski school session in the garden (game-play-ski-school-lessons design §4): drawn skiing, no own decisions.</summary>
        InLesson,

        /// <summary>Waiting at a bus stop for a shuttle line (game-play-parking-roads-shuttle): drawn standing at the stop.</summary>
        AtBusStop,

        /// <summary>Riding a shuttle bus: hidden inside it until the stop where they get off.</summary>
        OnBus,

        /// <summary>Lying moderately injured at the injury point, waiting for the ski patrol (game-play-ski-patrol-rescue).</summary>
        Injured,

        /// <summary>On a patroller's rescue sled, taken down to a medical centre or the station.</summary>
        Carried,

        /// <summary>Being treated inside a medical centre: not drawn.</summary>
        InTreatment,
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

        /// <summary>The highest skill points (game-play-ski-school-lessons design §1).</summary>
        public const int MaxPoints = 100;

        /// <summary>The level of <paramref name="points"/>: Beginner 0–19, Novice 20–39, Intermediate 40–64, Advanced 65–84, Expert 85–100.</summary>
        public static VisitorSkill LevelOf(int points) => points < 20 ? VisitorSkill.Beginner
            : points < 40 ? VisitorSkill.Novice
            : points < 65 ? VisitorSkill.Intermediate
            : points < 85 ? VisitorSkill.Advanced
            : VisitorSkill.Expert;

        /// <summary>The lowest and highest points of <paramref name="skill"/>'s band.</summary>
        public static (int Min, int Max) BandOf(VisitorSkill skill) => skill switch
        {
            VisitorSkill.Beginner => (0, 19),
            VisitorSkill.Novice => (20, 39),
            VisitorSkill.Intermediate => (40, 64),
            VisitorSkill.Advanced => (65, 84),
            _ => (85, 100),
        };

        /// <summary>The middle of <paramref name="skill"/>'s band (10, 30, 52, 75 or 92): an older save's points.</summary>
        public static byte MiddleOf(VisitorSkill skill) => skill switch
        {
            VisitorSkill.Beginner => 10,
            VisitorSkill.Novice => 30,
            VisitorSkill.Intermediate => 52,
            VisitorSkill.Advanced => 75,
            _ => 92,
        };

        /// <summary>
        /// Points drawn uniformly in <paramref name="skill"/>'s band from <paramref name="seed"/> (the visitor's
        /// appearance seed): a hash rather than a draw from the generator stream, so the visitors a seed generates stay
        /// exactly as before and the level mix is unchanged.
        /// </summary>
        public static byte PointsFor(VisitorSkill skill, ulong seed)
        {
            var (min, max) = BandOf(skill);
            var h = Unity.Mathematics.math.hash(new Unity.Mathematics.uint3((uint)seed, (uint)(seed >> 32), PointsSalt));
            return (byte)(min + h % (uint)(max - min + 1));
        }

        private const uint PointsSalt = 0x736b696cu; // "skil"
    }
}
