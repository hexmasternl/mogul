using System.Collections.Generic;

namespace Mogul.Simulation.Visitors
{
    /// <summary>One line of the What visitors say panel: a kind of thought about a place and who had it (visitor-feed).</summary>
    public readonly struct ThoughtFeedEntry
    {
        public ThoughtFeedEntry(ThoughtKind kind, ThoughtSubjectKind subjectKind, long subjectId, bool positive, int visitors, float averageValue, long lastTime)
        {
            Kind = kind;
            SubjectKind = subjectKind;
            SubjectId = subjectId;
            Positive = positive;
            Visitors = visitors;
            AverageValue = averageValue;
            LastTime = lastTime;
        }

        public ThoughtKind Kind { get; }
        public ThoughtSubjectKind SubjectKind { get; }
        public long SubjectId { get; }
        public bool Positive { get; }

        /// <summary>Distinct visitors in the resort who wrote such a thought in the last 24 game hours.</summary>
        public int Visitors { get; }

        /// <summary>The average of the thoughts' values (minutes waited for waits).</summary>
        public float AverageValue { get; }

        public long LastTime { get; }
    }

    /// <summary>
    /// The thoughts of the last 24 game hours grouped by kind and place (visitor-feed "Thoughts grouped by kind and
    /// place"): per group 24 hourly buckets that hold, per visitor, their latest value, so old thoughts drop out as the
    /// hours roll on and no visitor is scanned. A departed visitor is forgotten. Rebuilt from the visitors' saved thoughts.
    /// </summary>
    public sealed class ThoughtFeed
    {
        public const int Hours = 24;
        public const int MaxPerList = 8;

        private readonly struct Key : System.IEquatable<Key>
        {
            public Key(ThoughtKind kind, ThoughtSubjectKind subjectKind, long subjectId)
            {
                Kind = kind;
                SubjectKind = subjectKind;
                SubjectId = subjectId;
            }

            public ThoughtKind Kind { get; }
            public ThoughtSubjectKind SubjectKind { get; }
            public long SubjectId { get; }

            public bool Equals(Key o) => Kind == o.Kind && SubjectKind == o.SubjectKind && SubjectId == o.SubjectId;

            public override bool Equals(object obj) => obj is Key k && Equals(k);

            public override int GetHashCode() => System.HashCode.Combine(Kind, SubjectKind, SubjectId);
        }

        private sealed class Group
        {
            public bool Positive;
            public long LastTime;

            /// <summary>Hour index → visitor id → value.</summary>
            public readonly SortedDictionary<long, Dictionary<int, int>> Buckets = new SortedDictionary<long, Dictionary<int, int>>();
        }

        private readonly Dictionary<Key, Group> _groups = new Dictionary<Key, Group>();

        public int GroupCount => _groups.Count;

        public void Clear() => _groups.Clear();

        public void Record(int visitorId, in Thought thought)
        {
            var key = new Key(thought.Kind, thought.SubjectKind, thought.SubjectId);
            if (!_groups.TryGetValue(key, out var group))
            {
                _groups[key] = group = new Group();
            }

            group.Positive = thought.Positive;
            group.LastTime = System.Math.Max(group.LastTime, thought.Time);
            var hour = thought.Time / 3600;
            if (!group.Buckets.TryGetValue(hour, out var bucket))
            {
                group.Buckets[hour] = bucket = new Dictionary<int, int>();
            }

            bucket[visitorId] = thought.Value;
        }

        /// <summary>Drops every thought of a visitor who left the resort (their id may be given to a new visitor).</summary>
        public void Forget(int visitorId)
        {
            List<Key> empty = null;
            foreach (var pair in _groups)
            {
                List<long> emptyBuckets = null;
                foreach (var b in pair.Value.Buckets)
                {
                    if (b.Value.Remove(visitorId) && b.Value.Count == 0)
                    {
                        (emptyBuckets ??= new List<long>()).Add(b.Key);
                    }
                }

                if (emptyBuckets != null)
                {
                    foreach (var h in emptyBuckets)
                    {
                        pair.Value.Buckets.Remove(h);
                    }
                }

                if (pair.Value.Buckets.Count == 0)
                {
                    (empty ??= new List<Key>()).Add(pair.Key);
                }
            }

            if (empty != null)
            {
                foreach (var k in empty)
                {
                    _groups.Remove(k);
                }
            }
        }

        /// <summary>
        /// The groups of the last 24 game hours at game time <paramref name="now"/>, positive or negative: the most
        /// visitors first, ties by kind then subject id, at most <paramref name="max"/>.
        /// </summary>
        public List<ThoughtFeedEntry> Top(long now, bool positive, int max = MaxPerList)
        {
            var from = now / 3600 - (Hours - 1);
            var entries = new List<ThoughtFeedEntry>();
            List<Key> expired = null;
            var seen = new HashSet<int>();
            foreach (var pair in _groups)
            {
                var group = pair.Value;
                var stale = 0;
                foreach (var h in group.Buckets.Keys)
                {
                    if (h >= from)
                    {
                        break;
                    }

                    stale++;
                }

                if (stale > 0)
                {
                    var drop = new List<long>();
                    foreach (var h in group.Buckets.Keys)
                    {
                        if (h < from)
                        {
                            drop.Add(h);
                        }
                    }

                    foreach (var h in drop)
                    {
                        group.Buckets.Remove(h);
                    }
                }

                if (group.Buckets.Count == 0)
                {
                    (expired ??= new List<Key>()).Add(pair.Key);
                    continue;
                }

                if (group.Positive != positive)
                {
                    continue;
                }

                seen.Clear();
                long sum = 0;
                foreach (var bucket in group.Buckets.Values) // oldest first: a later bucket's value of a visitor wins
                {
                    foreach (var v in bucket)
                    {
                        seen.Add(v.Key);
                    }
                }

                var latest = new Dictionary<int, int>();
                foreach (var bucket in group.Buckets.Values)
                {
                    foreach (var v in bucket)
                    {
                        latest[v.Key] = v.Value;
                    }
                }

                foreach (var v in latest.Values)
                {
                    sum += v;
                }

                entries.Add(new ThoughtFeedEntry(pair.Key.Kind, pair.Key.SubjectKind, pair.Key.SubjectId, positive, seen.Count,
                    seen.Count == 0 ? 0f : sum / (float)seen.Count, group.LastTime));
            }

            if (expired != null)
            {
                foreach (var k in expired)
                {
                    _groups.Remove(k);
                }
            }

            entries.Sort((a, b) =>
            {
                var c = b.Visitors.CompareTo(a.Visitors);
                if (c != 0)
                {
                    return c;
                }

                c = a.Kind.CompareTo(b.Kind);
                return c != 0 ? c : a.SubjectId.CompareTo(b.SubjectId);
            });
            if (entries.Count > max)
            {
                entries.RemoveRange(max, entries.Count - max);
            }

            return entries;
        }
    }
}
