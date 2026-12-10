using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// Research state (format 15, game-play-research-panel design §9; older saves: <see cref="Empty"/>, budget None and
    /// nothing invented). Ids are the catalogue's stable project ids.
    /// </summary>
    public sealed class ResearchSnapshot
    {
        /// <summary>The budget preset as its name ("None", "Low", "Medium", "High").</summary>
        public string Budget = "None";

        /// <summary>The switched-on project ids in catalogue order (format 30, game-play-research-parallel-projects design §5).</summary>
        public List<string> On = new List<string>();

        /// <summary>
        /// Legacy (formats 15 to 29): the active project's id. Written empty; on load an older save's active project comes
        /// back switched on when it is available.
        /// </summary>
        public string Active = "";

        /// <summary>Legacy (formats 15 to 29): the queued project ids. Written empty; on load the available ones come back switched on.</summary>
        public List<string> Queue = new List<string>();

        /// <summary>Each project's collected points (projects with points only, ordered by id).</summary>
        public List<ResearchPointsSnapshot> Points = new List<ResearchPointsSnapshot>();

        public double Unassigned;

        /// <summary>Invented project ids in the order they were invented.</summary>
        public List<string> Invented = new List<string>();

        public bool PausedForMoney;

        /// <summary>The month (year × 12 + month − 1) of <see cref="SpentMonthTaler"/>; −1 when nothing was paid.</summary>
        public int SpentMonthKey = -1;

        public long SpentMonthTaler;

        /// <summary>The season year (from 1 November) of <see cref="SpentSeasonTaler"/>; −1 when nothing was paid.</summary>
        public int SpentSeasonKey = -1;

        public long SpentSeasonTaler;

        public long NextNotificationId = Mogul.Simulation.Research.ResearchSystem.FirstNotificationId;

        /// <summary>A new game's research.</summary>
        public static ResearchSnapshot Empty => new ResearchSnapshot();
    }

    public sealed class ResearchPointsSnapshot
    {
        public string Id = "";
        public double Points;
    }
}
