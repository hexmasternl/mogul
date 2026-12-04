namespace Mogul.Simulation.Structures
{
    /// <summary>
    /// How long ago something happened in game time (structure-details spec "Lift facts"): whole days from 1 day,
    /// otherwise whole hours from 1 hour, otherwise "Just now"; "Never" when it never happened.
    /// </summary>
    public static class TimeAgo
    {
        public const long SecondsPerHour = 3_600;
        public const long SecondsPerDay = 86_400;

        public static string Format(long? thenGameSeconds, long nowGameSeconds)
        {
            if (thenGameSeconds == null)
            {
                return "Never";
            }

            var elapsed = System.Math.Max(0, nowGameSeconds - thenGameSeconds.Value);
            if (elapsed >= SecondsPerDay)
            {
                var days = elapsed / SecondsPerDay;
                return days == 1 ? "1 day ago" : days + " days ago";
            }

            if (elapsed >= SecondsPerHour)
            {
                var hours = elapsed / SecondsPerHour;
                return hours == 1 ? "1 hour ago" : hours + " hours ago";
            }

            return "Just now";
        }
    }
}
