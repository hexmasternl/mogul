using System.Collections.Generic;
using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>
    /// A gondola as the visitor network sees it (design §6): one leg per ordered pair of stations, up and down, each a lift
    /// of its own in the network with its own queue, ride edge and id. Leg ids lie far above lift ids so they never clash.
    /// Station 0 is the base, the last the top, 1 the mid-station when there is one.
    /// </summary>
    public static class GondolaLegs
    {
        /// <summary>The first leg id.</summary>
        public const int IdBase = 1_000_000;

        /// <summary>A leg's id: from station <paramref name="from"/> to <paramref name="to"/> of lift <paramref name="liftId"/>.</summary>
        public static int Id(int liftId, int from, int to) => IdBase + liftId * 16 + from * 4 + to;

        public static bool IsLeg(int id) => id >= IdBase;

        /// <summary>The lift and stations of leg <paramref name="id"/>; false for ids that are not legs.</summary>
        public static bool TryDecode(int id, out int liftId, out int from, out int to)
        {
            liftId = from = to = -1;
            if (!IsLeg(id))
            {
                return false;
            }

            var rest = id - IdBase;
            liftId = rest / 16;
            from = rest % 16 / 4;
            to = rest % 4;
            return true;
        }

        /// <summary>Every leg of a lift with <paramref name="stationCount"/> stations: (from, to), up legs and down legs.</summary>
        public static IEnumerable<(int From, int To)> Of(int stationCount)
        {
            for (var from = 0; from < stationCount; from++)
            {
                for (var to = 0; to < stationCount; to++)
                {
                    if (from != to)
                    {
                        yield return (from, to);
                    }
                }
            }
        }

        /// <summary>The leg ids of a gondola, in <see cref="Of"/> order.</summary>
        public static IEnumerable<int> IdsOf(GondolaLift lift)
        {
            foreach (var (from, to) in Of(lift.StationCount))
            {
                yield return Id(lift.Id, from, to);
            }
        }

        /// <summary>
        /// Where visitors join and leave the gondola at a station (map x, z): behind the base and beyond the top as for
        /// every lift (<see cref="LiftEnds"/>), on the line at the mid-station.
        /// </summary>
        public static float2 StationPoint(GondolaLiftLine line, int station)
        {
            var frame = new LineFrame(line.BaseGround, line.TopGround);
            if (station == 0)
            {
                return line.BaseGround - frame.Forward * LiftEnds.EntranceBehindBase;
            }

            return station == line.StationCount - 1
                ? line.TopGround + frame.Forward * LiftEnds.ExitBeyondTop
                : line.MidStationGround;
        }
    }
}
