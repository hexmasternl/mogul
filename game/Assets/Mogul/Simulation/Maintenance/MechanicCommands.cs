using Mogul.Simulation.Session;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// Hires a mechanic at a maintenance garage (maintenance-mechanics spec "Hiring a mechanic"): one mechanic and one
    /// snowmobile on the forecourt, and the first day's wage (Tl 230) booked at once. Refused (null, nothing changes)
    /// for an unknown building, a building that is not a maintenance garage, or a garage with 4 mechanics.
    /// </summary>
    public sealed class HireMechanicCommand
    {
        public HireMechanicCommand(int garageId) => GarageId = garageId;

        public int GarageId { get; }

        public Mechanic Execute(GameSession session) => session.Maintenance.Hire(GarageId);
    }

    /// <summary>
    /// Dismisses a mechanic (maintenance-mechanics spec "Dismissing a mechanic"): the mechanic and their snowmobile go
    /// at once, the claimed job is freed, and the lift keeps its condition and status. False for an unknown id.
    /// </summary>
    public sealed class DismissMechanicCommand
    {
        public DismissMechanicCommand(int mechanicId) => MechanicId = mechanicId;

        public int MechanicId { get; }

        public bool Execute(GameSession session) => session.Maintenance.Dismiss(MechanicId);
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
