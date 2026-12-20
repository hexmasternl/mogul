using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// Piste grooming (format 32, game-play-piste-grooming design §8): per slope the build day, grooming switch and last
    /// groomed night; the kind of every converted groomer; and the night run while one is in progress. Null in older
    /// saves: every slope then has grooming on, an unknown build date and last groomed on the loaded date.
    /// </summary>
    public sealed class GroomingSnapshot
    {
        public List<SlopeGroomingSnapshot> Slopes = new List<SlopeGroomingSnapshot>();

        /// <summary>Groomers that are not standard (garage id, index, kind id "winch").</summary>
        public List<GroomerKindSnapshot> Groomers = new List<GroomerKindSnapshot>();

        /// <summary>The night run in progress; null by day.</summary>
        public NightRunSnapshot Run;

        /// <summary>The fleet size at the last 19:00 (game-play-mechanic-pool); 0 in older saves.</summary>
        public int GroomersLastNight;

        /// <summary>Groomers that had a driver at the last 19:00; 0 in older saves.</summary>
        public int DriversLastNight;

        /// <summary>
        /// The last grooming run report in the run's candidate order (format 45, game-ui-grooming-run-report design D7);
        /// null when no run has ended yet, and in older saves.
        /// </summary>
        public List<GroomingRunReportEntrySnapshot> LastRunReport;

        /// <summary>The slope and skip reason pairs that raised a first-failure notification (format 45); empty in older saves.</summary>
        public List<NotifiedFailureSnapshot> NotifiedFailures = new List<NotifiedFailureSnapshot>();
    }

    /// <summary>One slope of the last grooming run report: its id and its night result by name ("Groomed", "NeedsWinch" …).</summary>
    public sealed class GroomingRunReportEntrySnapshot
    {
        public int SlopeId;
        public string Result;
    }

    /// <summary>A slope notified once for a skip reason (by name, e.g. "NoDriver").</summary>
    public sealed class NotifiedFailureSnapshot
    {
        public int SlopeId;
        public string Reason;
    }

    public sealed class SlopeGroomingSnapshot
    {
        public int SlopeId;
        public long? BuiltOnDay;
        public bool GroomingOn = true;
        public long LastGroomedDay;
        public bool EverGroomed;
        public long? GroomedAtSeconds;

        /// <summary>
        /// Skipped while a groomer able to groom it had no driver (game-play-mechanic-pool); false in older saves. Still
        /// written (true when <see cref="LastNightResult"/> is NoDriver); read only when the result is missing.
        /// </summary>
        public bool MissedForLackOfDriver;

        /// <summary>
        /// Last night's grooming result by name (format 42, game-play-grooming-order design D7), e.g. "NoTimeLeft"; null in
        /// older saves: no result, or NoDriver when <see cref="MissedForLackOfDriver"/> is set.
        /// </summary>
        public string LastNightResult;
    }

    public sealed class GroomerKindSnapshot
    {
        public int GarageId;
        public int Index;
        public string Kind;
    }

    public sealed class NightRunSnapshot
    {
        public long NightDay;
        public long StartSeconds;
        public long EndSeconds;
        public List<int> Skipped = new List<int>();
        public List<GroomerRouteSnapshot> Routes = new List<GroomerRouteSnapshot>();

        /// <summary>Tonight's groomer drivers (game-play-mechanic-pool); empty in older saves: no drivers until the next 19:00.</summary>
        public List<GroomerDriverSnapshot> Drivers = new List<GroomerDriverSnapshot>();

        /// <summary>
        /// Tonight's candidate slope ids in the run's order, for the report at 08:00 (format 45, game-ui-grooming-run-report
        /// design D7); null in older saves: the run then closes without a report and the next night makes one.
        /// </summary>
        public List<int> Candidates;
    }

    public sealed class GroomerRouteSnapshot
    {
        public int GarageId;
        public int Index;
        public string Kind;
        public float[] Home;
        public double ReadyAt;
        public double HomeBy;
        public double ReturnStart;
        public double HomeAt;
        public List<GroomingLegSnapshot> Legs = new List<GroomingLegSnapshot>();
    }

    public sealed class GroomingLegSnapshot
    {
        public int SlopeId;
        public double Depart;
        public float[] From;
        public double Arrive;
        public double End;
        public float[] Start;
        public float[] Finish;

        /// <summary>The lane of a shared slope (format 42, game-play-grooming-order design D7); 0 in older saves.</summary>
        public int Lane;

        /// <summary>How many groomers share the slope; 1 (on its own) in older saves.</summary>
        public int LaneCount = 1;
    }

    /// <summary>A groomer's driver for the night run in progress (game-play-mechanic-pool design §5).</summary>
    public sealed class GroomerDriverSnapshot
    {
        public int MechanicId;
        public int HomeGarageId;
        public int GarageId;
        public int Index;
        public float[] From;
        public float[] GroomerHome;
        public float[] MechanicHome;
        public double RideIn;
        public double RideBack;
    }
}
