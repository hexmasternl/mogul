using System.Collections.Generic;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>One rider in a cabin: who, where they get off and which way they ride.</summary>
    public readonly struct GondolaRider
    {
        public GondolaRider(int visitor, int destination, bool up)
        {
            Visitor = visitor;
            Destination = destination;
            Up = up;
        }

        /// <summary>The visitor id (or any caller id; −1 for an anonymous rider).</summary>
        public int Visitor { get; }

        /// <summary>The station the rider gets off at (0 base, then mid-station, last the top).</summary>
        public int Destination { get; }

        public bool Up { get; }
    }

    /// <summary>A rider who got off: who and at which station.</summary>
    public readonly struct GondolaAlighting
    {
        public GondolaAlighting(int visitor, int station, bool up)
        {
            Visitor = visitor;
            Station = station;
            Up = up;
        }

        public int Visitor { get; }

        public int Station { get; }

        public bool Up { get; }
    }

    /// <summary>
    /// Riders per cabin (gondola design §3, gondola-operation "Riders up and down"): each knows where they get off.
    /// Riders board in either direction in the boarding zone of any station the cabin passes and get off at the
    /// unloading point of their destination; a cabin never holds more riders than seats.
    /// </summary>
    public sealed partial class GondolaLift
    {
        private List<GondolaRider>[] _riders;
        [Mogul.Simulation.Saving.NotSaved("Handed out and cleared by whoever takes them in the step they happen.")]
        private readonly List<GondolaAlighting> _alighted = new List<GondolaAlighting>();

        private void InitRiders() => _riders = new List<GondolaRider>[CabinCount];

        public int RidersOn(int cabin) => _riders[cabin]?.Count ?? 0;

        public int FreePlaces(int cabin) => Type.Seats - RidersOn(cabin);

        public IReadOnlyList<GondolaRider> Riders(int cabin) => (IReadOnlyList<GondolaRider>)_riders[cabin] ?? System.Array.Empty<GondolaRider>();

        /// <summary>Total riders in every cabin.</summary>
        public int TotalRiders
        {
            get
            {
                var n = 0;
                for (var i = 0; i < _riders.Length; i++)
                {
                    n += RidersOn(i);
                }

                return n;
            }
        }

        /// <summary>Riders who got off in the steps since the last <see cref="TakeAlighted"/>, in order.</summary>
        public IReadOnlyList<GondolaAlighting> Alighted => _alighted;

        /// <summary>Adds the riders who got off to <paramref name="into"/> and forgets them.</summary>
        public void TakeAlighted(List<GondolaAlighting> into)
        {
            into.AddRange(_alighted);
            _alighted.Clear();
        }

        /// <summary>Whether a cabin at <paramref name="x"/> is moving up: the up side and the base turnaround after the wheel.</summary>
        public bool MovesUp(double x)
        {
            x = Track.WrapX(x);
            return x < Loop.UpEnd || x >= Loop.DownEnd;
        }

        /// <summary>How far a point is along its direction's way: from the base wheel riding up, from the top wheel riding down.</summary>
        private double Way(double x, bool up) => up ? Track.WrapX(x - Loop.DownEnd) : Track.WrapX(x - Loop.UpEnd);

        /// <summary>The station whose boarding zone holds a cabin at <paramref name="x"/>, or −1.</summary>
        public int BoardingStationAt(double x)
        {
            if (!InDoorZone(x))
            {
                return -1;
            }

            var up = MovesUp(x);
            for (var s = 0; s < StationCount; s++)
            {
                var board = BoardX(s, up);
                if (board < 0)
                {
                    continue;
                }

                var here = Way(x, up);
                var at = Way(board, up);
                if (here <= at && at - here <= GondolaTrackLayout.SlowZone)
                {
                    return s;
                }
            }

            return -1;
        }

        /// <summary>
        /// Puts a rider in cabin <paramref name="cabin"/> for <paramref name="destination"/>. Refused (false) when the
        /// cabin is full, not in a boarding zone, or the destination is not a later station on its way.
        /// </summary>
        public bool Board(int cabin, int visitor, int destination)
        {
            if (FreePlaces(cabin) <= 0 || destination < 0 || destination >= StationCount)
            {
                return false;
            }

            var x = CabinX(cabin);
            var origin = BoardingStationAt(x);
            if (origin < 0)
            {
                return false;
            }

            var up = MovesUp(x);
            if (up ? destination <= origin : destination >= origin)
            {
                return false;
            }

            (_riders[cabin] ??= new List<GondolaRider>(Type.Seats)).Add(new GondolaRider(visitor, destination, up));
            return true;
        }

        /// <summary>Puts riders back as a save recorded them (no zone checks); extra riders beyond the seats are dropped.</summary>
        internal void RestoreRiders(int cabin, IEnumerable<GondolaRider> riders)
        {
            var list = _riders[cabin] ??= new List<GondolaRider>(Type.Seats);
            list.Clear();
            foreach (var r in riders)
            {
                if (list.Count < Type.Seats)
                {
                    list.Add(r);
                }
            }
        }

        /// <summary>Drops the riders whose unloading point the cabins reach in a step moving <paramref name="moved"/> virtual metres.</summary>
        internal void UnloadReached(double moved)
        {
            for (var c = 0; c < _riders.Length; c++)
            {
                var list = _riders[c];
                if (list == null || list.Count == 0)
                {
                    continue;
                }

                var u = CabinU(c);
                for (var i = 0; i < list.Count; i++)
                {
                    var r = list[i];
                    var unload = UnloadU(r.Destination, r.Up);
                    if (Track.WrapU(unload - u) <= moved)
                    {
                        _alighted.Add(new GondolaAlighting(r.Visitor, r.Destination, r.Up));
                        list.RemoveAt(i);
                        i--;
                    }
                }
            }
        }

        /// <summary>Empties every cabin without recording alightings (e.g. the lift is demolished).</summary>
        internal void ClearAllRiders()
        {
            foreach (var list in _riders)
            {
                list?.Clear();
            }
        }
    }
}
