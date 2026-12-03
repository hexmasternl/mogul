using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Cable
{
    /// <summary>
    /// The line record shared by every chairlift family (detachable design §3): a type id, the base and top station
    /// ground points on the map (the bullwheel axes) and the towers between them, each with its distance along the
    /// line, height and head (<see cref="ChairTower"/>). The tower height range comes from the type's catalogue.
    /// Same line frame as tow lifts: +Z up the line, the up cable at x = +gauge/2.
    /// </summary>
    public class CableLiftLine
    {
        public CableLiftLine(string typeId, float2 baseGround, float2 topGround, IReadOnlyList<ChairTower> towers, int minTowerHeight, int maxTowerHeight)
        {
            TypeId = typeId;
            BaseGround = baseGround;
            TopGround = topGround;
            Towers = towers ?? Array.Empty<ChairTower>();
            MinTowerHeight = minTowerHeight;
            MaxTowerHeight = maxTowerHeight;
        }

        public string TypeId { get; }

        public float2 BaseGround { get; }

        public float2 TopGround { get; }

        /// <summary>Towers in order up the line.</summary>
        public IReadOnlyList<ChairTower> Towers { get; }

        /// <summary>Lowest tower the type allows, ground to cable (m).</summary>
        public int MinTowerHeight { get; }

        /// <summary>Highest tower the type allows, ground to cable (m).</summary>
        public int MaxTowerHeight { get; }

        public LineFrame Frame => new LineFrame(BaseGround, TopGround);

        public float HorizontalLength => math.distance(BaseGround, TopGround);

        /// <summary>Whether the type id is one this line's family knows.</summary>
        protected virtual bool IsKnownType(out string error)
        {
            error = null;
            return true;
        }

        /// <summary>Whether the line can be built into a cable path: a known type, towers within the height range, inside the line, in order.</summary>
        public bool IsWellFormed(out string error)
        {
            if (!IsKnownType(out error))
            {
                return false;
            }

            if (HorizontalLength < 1f)
            {
                error = "The stations are on the same spot.";
                return false;
            }

            var previous = 0f;
            for (var i = 0; i < Towers.Count; i++)
            {
                var tower = Towers[i];
                if (tower.Height < MinTowerHeight || tower.Height > MaxTowerHeight)
                {
                    error = $"Tower {i + 1} is {tower.Height} m; towers are {MinTowerHeight}–{MaxTowerHeight} m.";
                    return false;
                }

                if (tower.DistanceAlong <= previous || tower.DistanceAlong >= HorizontalLength)
                {
                    error = $"Tower {i + 1} at {tower.DistanceAlong} m is not between its neighbours.";
                    return false;
                }

                previous = tower.DistanceAlong;
            }

            return CheckLine(out error);
        }

        /// <summary>Further checks of a line family (e.g. towers clear of the terminals); called last by <see cref="IsWellFormed"/>.</summary>
        protected virtual bool CheckLine(out string error)
        {
            error = null;
            return true;
        }

        /// <summary>
        /// The cable supports (distance along, cable altitude): the base wheel at <paramref name="stationCableHeight"/>
        /// above its ground, every tower at its height, the top wheel; and the ground altitude at each tower.
        /// </summary>
        public (float Along, float Altitude)[] Supports(HeightField terrain, float stationCableHeight, out float[] towerGround)
        {
            var supports = new (float Along, float Altitude)[Towers.Count + 2];
            towerGround = new float[Towers.Count];
            supports[0] = (0f, terrain.AltitudeAt(BaseGround.x, BaseGround.y) + stationCableHeight);
            var frame = Frame;
            for (var i = 0; i < Towers.Count; i++)
            {
                var tower = Towers[i];
                var at = frame.ToMap(new float2(0f, tower.DistanceAlong));
                towerGround[i] = terrain.AltitudeAt(at.x, at.y);
                supports[i + 1] = (tower.DistanceAlong, towerGround[i] + tower.Height);
            }

            supports[supports.Length - 1] = (HorizontalLength, terrain.AltitudeAt(TopGround.x, TopGround.y) + stationCableHeight);
            return supports;
        }

        /// <summary>
        /// Change of cable slope over support <paramref name="k"/>: the outgoing span's slope at its start minus the
        /// incoming span's slope at its end, sag included. Positive is an upward bend (the cable would lift off a support head).
        /// </summary>
        public static float Bend(IReadOnlyList<(float Along, float Altitude)> supports, int k, float sagFraction)
        {
            var (da, ca) = supports[k - 1];
            var (db, cb) = supports[k];
            var (dc, cc) = supports[k + 1];
            var incoming = (cb - ca) / (db - da) + 4f * sagFraction;
            var outgoing = (cc - cb) / (dc - db) - 4f * sagFraction;
            return outgoing - incoming;
        }

        /// <summary>
        /// Towers (indices) whose head does not suit the bend over them: a support head where the cable bends upward,
        /// or a compression head where it bends down. <paramref name="firstTower"/> is the index of tower 0 in the supports.
        /// </summary>
        public int[] HeadMismatches(IReadOnlyList<(float Along, float Altitude)> supports, float sagFraction, int firstTower = 1)
        {
            var bad = new List<int>();
            for (var i = 0; i < Towers.Count; i++)
            {
                var bend = Bend(supports, i + firstTower, sagFraction);
                var head = Towers[i].Head;
                if ((head == ChairTowerHead.Support && bend > 1e-4f) || (head == ChairTowerHead.Compression && bend < -1e-4f))
                {
                    bad.Add(i);
                }
            }

            return bad.ToArray();
        }
    }
}
