using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>One named part of the map (navigation design §11): a closed outline in map metres (x, map z).</summary>
    public sealed class AreaDefinition
    {
        public AreaDefinition(string id, string name, IReadOnlyList<float2> outline)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("An area needs an id.", nameof(id));
            }

            if (outline == null || outline.Count < 3)
            {
                throw new ArgumentException($"Area {id} needs an outline of at least 3 points.", nameof(outline));
            }

            Id = id;
            Name = string.IsNullOrEmpty(name) ? id : name;
            Outline = outline.ToArray();
        }

        public string Id { get; }

        public string Name { get; }

        public float2[] Outline { get; }

        /// <summary>Even-odd point-in-polygon; the outline may be concave.</summary>
        public bool Contains(float2 p)
        {
            var inside = false;
            for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
            {
                var a = Outline[i];
                var b = Outline[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        /// <summary>The nearest point on the outline's edges.</summary>
        public float2 ClosestPointOnOutline(float2 p)
        {
            var best = Outline[0];
            var bestDistance = float.MaxValue;
            for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
            {
                var q = ClosestOnSegment(p, Outline[j], Outline[i]);
                var d = math.distancesq(p, q);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = q;
                }
            }

            return best;
        }

        /// <summary>The area in m² (shoelace formula; for a self-intersecting outline only an approximation).</summary>
        public float Area
        {
            get
            {
                var sum = 0f;
                for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
                {
                    sum += Outline[j].x * Outline[i].y - Outline[i].x * Outline[j].y;
                }

                return math.abs(sum) * 0.5f;
            }
        }

        private static float2 ClosestOnSegment(float2 p, float2 a, float2 b)
        {
            var ab = b - a;
            var t = math.saturate(math.dot(p - a, ab) / math.max(math.lengthsq(ab), 1e-9f));
            return a + ab * t;
        }
    }

    /// <summary>All areas, the start area and the default reveal order (navigation design §11).</summary>
    public sealed class PlayAreaDefinition
    {
        public PlayAreaDefinition(IEnumerable<AreaDefinition> areas, string startAreaId, IEnumerable<string> revealOrder)
        {
            Areas = areas?.ToArray() ?? throw new ArgumentNullException(nameof(areas));
            var ids = new HashSet<string>();
            foreach (var area in Areas)
            {
                if (!ids.Add(area.Id))
                {
                    throw new ArgumentException($"Area id {area.Id} is used twice.", nameof(areas));
                }
            }

            if (!ids.Contains(startAreaId))
            {
                throw new ArgumentException($"The start area {startAreaId} is not one of the areas.", nameof(startAreaId));
            }

            StartAreaId = startAreaId;
            RevealOrder = (revealOrder ?? Enumerable.Empty<string>()).Where(id => id != startAreaId).Distinct().ToArray();
            var unknown = RevealOrder.FirstOrDefault(id => !ids.Contains(id));
            if (unknown != null)
            {
                throw new ArgumentException($"The reveal order names an unknown area {unknown}.", nameof(revealOrder));
            }
        }

        public IReadOnlyList<AreaDefinition> Areas { get; }

        public string StartAreaId { get; }

        /// <summary>The areas after the start area, in the order they are revealed by default.</summary>
        public IReadOnlyList<string> RevealOrder { get; }

        public AreaDefinition Get(string id) => Areas.FirstOrDefault(a => a.Id == id);
    }

    /// <summary>
    /// The revealed part of the map in one game (spec play-area-bounds): the union of the revealed areas. A new game
    /// reveals only the start area. Build tools and the camera ask it whether a point is inside; the Game scene puts
    /// the running game's play area in <see cref="Current"/>.
    /// </summary>
    public sealed class PlayArea
    {
        private readonly List<string> _revealed = new List<string>();
        private readonly List<AreaDefinition> _revealedAreas = new List<AreaDefinition>();

        public PlayArea(PlayAreaDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            AddRevealed(definition.StartAreaId);
        }

        /// <summary>The play area of the running game, or null outside a game.</summary>
        public static PlayArea Current { get; set; }

        public PlayAreaDefinition Definition { get; }

        /// <summary>The revealed area ids, the start area first, then in the order they were revealed.</summary>
        public IReadOnlyCollection<string> Revealed => _revealed;

        /// <summary>Told the id of every area that is revealed.</summary>
        public event Action<string> AreaRevealed;

        /// <summary>Told when the revealed set changes in any way, including <see cref="ResetToStart"/>.</summary>
        public event Action Changed;

        public bool IsRevealed(string id) => _revealed.Contains(id);

        /// <summary>The next area in the reveal order that is not revealed yet, or null when all are.</summary>
        public string NextToReveal => Definition.RevealOrder.FirstOrDefault(id => !_revealed.Contains(id));

        /// <summary>Reveals an area; false (and no change) when it is already revealed.</summary>
        public bool Reveal(string id)
        {
            if (Definition.Get(id) == null)
            {
                throw new ArgumentException($"Unknown area {id}.", nameof(id));
            }

            if (_revealed.Contains(id))
            {
                return false;
            }

            AddRevealed(id);
            AreaRevealed?.Invoke(id);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Reveals the next area in the reveal order; returns its id, or null when everything is revealed.</summary>
        public string RevealNext()
        {
            var next = NextToReveal;
            if (next != null)
            {
                Reveal(next);
            }

            return next;
        }

        /// <summary>Back to only the start area.</summary>
        public void ResetToStart()
        {
            _revealed.Clear();
            _revealedAreas.Clear();
            AddRevealed(Definition.StartAreaId);
            Changed?.Invoke();
        }

        public bool Contains(float2 point)
        {
            foreach (var area in _revealedAreas)
            {
                if (area.Contains(point))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The point itself when it is inside, else the nearest point on a revealed outline.</summary>
        public float2 ClosestPointInside(float2 point)
        {
            if (Contains(point))
            {
                return point;
            }

            var best = point;
            var bestDistance = float.MaxValue;
            foreach (var area in _revealedAreas)
            {
                var q = area.ClosestPointOnOutline(point);
                var d = math.distancesq(point, q);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = q;
                }
            }

            return best;
        }

        private void AddRevealed(string id)
        {
            _revealed.Add(id);
            _revealedAreas.Add(Definition.Get(id));
        }
    }
}
