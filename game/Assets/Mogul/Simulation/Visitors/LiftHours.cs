using System;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// What the lift hours make of a lift (game-play-lift-opening-hours design D2), in priority order: a fault or works
    /// state keeps its own stop; else the lift is open inside the hours, emptying after closing (or on a late restart)
    /// while visitors are in its queue or on its line, and otherwise closed for the hours.
    /// </summary>
    public enum LiftOperatingState
    {
        /// <summary>Broken down, closed for safety, without a valid certificate (or awaiting an incident inspection) or under works.</summary>
        Fault,

        /// <summary>Inside the lift hours: it runs and boards.</summary>
        Open,

        /// <summary>After closing (or a late restart): it runs and boards only the visitors already in its queue.</summary>
        Emptying,

        /// <summary>Able to run but stopped by the lift hours.</summary>
        ClosedForHours,

        /// <summary>Closed by the player and winding down: it runs on for its riders and boards nobody (lift-closures).</summary>
        ClosingByPlayer,

        /// <summary>Closed by the player and stopped until the player opens it (lift-closures).</summary>
        ClosedByPlayer,
    }

    /// <summary>Read-outs of a <see cref="LiftOperatingState"/>.</summary>
    public static class LiftOperatingStates
    {
        /// <summary>
        /// Whether a lift in <paramref name="state"/> reports its wait as Closed (lift-queues "Closed wait"): stopped by the
        /// lift hours, or closed by the player while winding down and once stopped.
        /// </summary>
        public static bool ReadsClosed(LiftOperatingState state) =>
            state == LiftOperatingState.ClosedForHours || IsPlayerClosure(state);

        /// <summary>Whether <paramref name="state"/> is a closure by the player, winding down or stopped.</summary>
        public static bool IsPlayerClosure(LiftOperatingState state) =>
            state == LiftOperatingState.ClosingByPlayer || state == LiftOperatingState.ClosedByPlayer;
    }

    /// <summary>
    /// The lifts' shared opening hours (lift-opening-hours spec "One set of lift hours", game-play-lift-opening-hours
    /// design D1): visitors may queue from <see cref="EarlyQueueHour"/>, the lifts open at <see cref="OpenHour"/> and
    /// close at <see cref="CloseHour"/>. Lift operation, lift works, the visitor day, pass sales, ski rentals and the lift
    /// statistics all read these values (hours of the local day).
    /// </summary>
    [Serializable]
    public sealed class LiftHours
    {
        /// <summary>From this hour visitors may join a closed lift's queue, and sales points and rentals serve (08:00).</summary>
        public float EarlyQueueHour = 8f;

        /// <summary>The lifts open (08:30).</summary>
        public float OpenHour = 8.5f;

        /// <summary>The lifts close: queues close to newcomers and lifts run until empty (17:30).</summary>
        public float CloseHour = 17.5f;

        /// <summary>The default hours: 08:00, 08:30 and 17:30.</summary>
        public static LiftHours CreateDefault() => new LiftHours();

        public LiftHours Clone() => (LiftHours)MemberwiseClone();

        /// <summary>Whether the lifts are open at <paramref name="gameSeconds"/>: from opening up to closing.</summary>
        public bool IsOpen(long gameSeconds)
        {
            var hour = VisitorSystem.HourOf(gameSeconds);
            return hour >= OpenHour && hour < CloseHour;
        }

        /// <summary>Whether <paramref name="gameSeconds"/> is in the early-queueing time: from early queueing up to opening.</summary>
        public bool IsEarlyQueueing(long gameSeconds)
        {
            var hour = VisitorSystem.HourOf(gameSeconds);
            return hour >= EarlyQueueHour && hour < OpenHour;
        }

        /// <summary>Whether visitors may join a queue at <paramref name="gameSeconds"/>: from early queueing up to closing.</summary>
        public bool IsQueueingTime(long gameSeconds)
        {
            var hour = VisitorSystem.HourOf(gameSeconds);
            return hour >= EarlyQueueHour && hour < CloseHour;
        }

        /// <summary>Whether <paramref name="gameSeconds"/> is after closing on its day (closing up to midnight).</summary>
        public bool IsAfterClosing(long gameSeconds) => VisitorSystem.HourOf(gameSeconds) >= CloseHour;

        /// <summary>The next opening time at or after <paramref name="gameSeconds"/> (game seconds).</summary>
        public long NextOpening(long gameSeconds)
        {
            var day = VisitorSystem.DayOf(gameSeconds);
            var today = VisitorSystem.At(day, OpenHour);
            return today >= gameSeconds ? today : VisitorSystem.At(day + 1, OpenHour);
        }

        /// <summary>Today's opening time of the day <paramref name="gameSeconds"/> falls in (game seconds).</summary>
        public long OpeningOn(long gameSeconds) => VisitorSystem.At(VisitorSystem.DayOf(gameSeconds), OpenHour);

        /// <summary>Whether an opening time lies in (<paramref name="before"/>, <paramref name="now"/>].</summary>
        public bool OpensBetween(long before, long now)
        {
            if (now <= before)
            {
                return false;
            }

            var next = NextOpening(before + 1);
            return next <= now;
        }
    }
}
