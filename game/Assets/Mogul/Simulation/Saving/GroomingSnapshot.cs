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
    }

    public sealed class SlopeGroomingSnapshot
    {
        public int SlopeId;
        public long? BuiltOnDay;
        public bool GroomingOn = true;
        public long LastGroomedDay;
        public bool EverGroomed;
        public long? GroomedAtSeconds;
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
    }
}
