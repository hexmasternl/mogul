using Mogul.Simulation.Session;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// Hires a mechanic into the resort-wide pool (maintenance-mechanics spec "Hiring a mechanic"): one mechanic and one
    /// snowmobile on the forecourt of the garage with the fewest mechanics, and the first day's wage (Tl 230) booked at
    /// once. Refused (null, nothing changes) without a garage or at 4 mechanics per garage.
    /// <para>
    /// The garage form (<c>new HireMechanicCommand(garageId)</c>) bases the mechanic at that garage; scenarios and tests
    /// use it to set up a resort. It is refused for an unknown building, a building that is not a maintenance garage,
    /// or a garage with 4 mechanics.
    /// </para>
    /// </summary>
    public sealed class HireMechanicCommand
    {
        /// <summary>A hire into the pool (the player's command).</summary>
        public HireMechanicCommand() => GarageId = 0;

        /// <summary>A hire at garage <paramref name="garageId"/> (scenarios and tests).</summary>
        public HireMechanicCommand(int garageId) => GarageId = garageId;

        /// <summary>The garage to hire at; 0 for the pool's choice.</summary>
        public int GarageId { get; }

        public Mechanic Execute(GameSession session) => GarageId == 0 ? session.Mechanics.Hire() : session.Maintenance.Hire(GarageId);
    }

    /// <summary>
    /// Dismisses a mechanic (maintenance-mechanics spec "Dismissing a mechanic"): the mechanic and their snowmobile go
    /// at once, the claimed job is freed, and the lift keeps its condition and status. False for an unknown id and for a
    /// mechanic driving a groomer tonight.
    /// </summary>
    public sealed class DismissMechanicCommand
    {
        public DismissMechanicCommand(int mechanicId) => MechanicId = mechanicId;

        public int MechanicId { get; }

        public bool Execute(GameSession session) => session.Mechanics.Dismiss(MechanicId);
    }

    /// <summary>When a new game day starts, for wages (design §4). The calendar's local date by default; tests drive their own.</summary>
    public interface IDayClock
    {
        /// <summary>The current game day as a number that goes up by one at each day start.</summary>
        long DayIndex { get; }
    }

    /// <summary>Where wages are booked (design §4); the session's ledger by default.</summary>
    public interface IWageSink
    {
        /// <summary>Books <paramref name="taler"/> of wages as an expense; the balance may go below zero.</summary>
        void PayWages(long taler);
    }

    /// <summary>The calendar's local date: a new day starts at midnight.</summary>
    public sealed class CalendarDayClock : IDayClock
    {
        private readonly Time.GameCalendar _calendar;

        public CalendarDayClock(Time.GameCalendar calendar) => _calendar = calendar;

        public long DayIndex => Time.GameCalendar.DayIndexAt(_calendar.GameSeconds);
    }

    /// <summary>Books wages through the economy ledger (game-play-economy).</summary>
    public sealed class LedgerWageSink : IWageSink
    {
        private readonly Economy.Ledger _ledger;

        public LedgerWageSink(Economy.Ledger ledger) => _ledger = ledger;

        public void PayWages(long taler) => _ledger.Book(taler, Economy.Finance.FinanceCategory.Wages);
    }
}
