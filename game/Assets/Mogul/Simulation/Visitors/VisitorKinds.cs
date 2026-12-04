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

    /// <summary>Where a visitor sleeps or parks.</summary>
    public enum VisitorHomeKind
    {
        Apartment,
        Hotel,
        ParkingLot,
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
