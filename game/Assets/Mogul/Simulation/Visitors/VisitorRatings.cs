using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Visitors
{
    /// <summary>What a stretch of a visit was about (visitor-ratings "Visit tally"); saved by name, only ever appended.</summary>
    public enum ReviewTopic
    {
        LiftsAndQueues,
        Pistes,
        Snow,
        FoodAndDrink,
        Lodging,
        Prices,
        Services,
    }

    /// <summary>The topics, their names and which thought kind counts for which topic (game-play-guest-reviews design §2).</summary>
    public static class ReviewTopics
    {
        public const int Count = 7;

        /// <summary>Every topic in tie-break order.</summary>
        public static readonly ReviewTopic[] All =
        {
            ReviewTopic.LiftsAndQueues, ReviewTopic.Pistes, ReviewTopic.Snow, ReviewTopic.FoodAndDrink, ReviewTopic.Lodging, ReviewTopic.Prices,
            ReviewTopic.Services,
        };

        /// <summary>Thought kinds that deliberately count for no topic (none today; a new kind must be mapped or listed here).</summary>
        public static readonly IReadOnlyCollection<ThoughtKind> Ignored = Array.Empty<ThoughtKind>();

        public static string Name(ReviewTopic topic) => topic switch
        {
            ReviewTopic.LiftsAndQueues => "Lifts & queues",
            ReviewTopic.Pistes => "Pistes",
            ReviewTopic.Snow => "Snow",
            ReviewTopic.FoodAndDrink => "Food & drink",
            ReviewTopic.Lodging => "Lodging",
            ReviewTopic.Prices => "Prices",
            _ => "Services",
        };

        /// <summary>The topic a thought kind adds to; false for an ignored kind.</summary>
        public static bool TryTopicOf(ThoughtKind kind, out ReviewTopic topic)
        {
            switch (kind)
            {
                case ThoughtKind.LongWait:
                case ThoughtKind.ShortWait:
                case ThoughtKind.LiftStoppedRiding:
                case ThoughtKind.LiftStoppedQueueing:
                    topic = ReviewTopic.LiftsAndQueues;
                    return true;
                case ThoughtKind.GoodRun:
                case ThoughtKind.EasyRun:
                case ThoughtKind.HardRun:
                case ThoughtKind.Stuck:
                case ThoughtKind.TooDifficult:
                    topic = ReviewTopic.Pistes;
                    return true;
                case ThoughtKind.Venue:
                    topic = ReviewTopic.FoodAndDrink;
                    return true;
                case ThoughtKind.ArrivalNice:
                case ThoughtKind.ArrivalPricey:
                    topic = ReviewTopic.Lodging;
                    return true;
                case ThoughtKind.LessonTooExpensive:
                    topic = ReviewTopic.Prices;
                    return true;
                case ThoughtKind.LessonFinished:
                case ThoughtKind.LessonFull:
                case ThoughtKind.NoToilet:
                case ThoughtKind.LockerHandy:
                case ThoughtKind.PassQueueGaveUp:
                    topic = ReviewTopic.Services;
                    return true;
                default:
                    topic = ReviewTopic.Services;
                    return false;
            }
        }
    }

    /// <summary>One topic of a visit tally: summed gains and losses, the moments and the place that moved the mood most.</summary>
    public struct TallyEntry
    {
        /// <summary>Summed positive mood change (≥ 0).</summary>
        public float PosSum;

        /// <summary>Summed negative mood change (≤ 0).</summary>
        public float NegSum;

        public ushort Count;

        /// <summary>The place with the largest absolute change; <see cref="ThoughtSubjectKind.None"/> when there is none (or it was removed).</summary>
        public ThoughtSubjectKind PlaceKind;

        public long PlaceId;

        /// <summary>The largest absolute change of a single moment at <see cref="PlaceKind"/>/<see cref="PlaceId"/>.</summary>
        public float PlaceAbs;

        public bool HasPlace => PlaceKind != ThoughtSubjectKind.None;
    }

    /// <summary>
    /// A visitor's visit tally (visitor-ratings "Visit tally", design §2): per topic the summed positive and negative mood
    /// change of their thoughts, the number of moments and the place of the single largest change. Fixed size.
    /// </summary>
    public sealed class VisitTally
    {
        private readonly TallyEntry[] _entries = new TallyEntry[ReviewTopics.Count];

        public TallyEntry this[ReviewTopic topic] => _entries[(int)topic];

        /// <summary>No moment in any topic.</summary>
        public bool IsEmpty
        {
            get
            {
                foreach (var e in _entries)
                {
                    if (e.Count > 0)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Adds a mood change of a thought of <paramref name="kind"/> at a place; an ignored kind adds nothing.</summary>
        public void Add(ThoughtKind kind, float delta, ThoughtSubjectKind placeKind, long placeId)
        {
            if (ReviewTopics.TryTopicOf(kind, out var topic))
            {
                Add(topic, delta, placeKind, placeId);
            }
        }

        public void Add(ReviewTopic topic, float delta, ThoughtSubjectKind placeKind, long placeId)
        {
            ref var e = ref _entries[(int)topic];
            if (delta >= 0f)
            {
                e.PosSum += delta;
            }
            else
            {
                e.NegSum += delta;
            }

            if (e.Count < ushort.MaxValue)
            {
                e.Count++;
            }

            var abs = Math.Abs(delta);
            if (placeKind != ThoughtSubjectKind.None && abs > e.PlaceAbs)
            {
                e.PlaceKind = placeKind;
                e.PlaceId = placeId;
                e.PlaceAbs = abs;
            }
        }

        /// <summary>A place was removed: tallies that name it keep their sums and name no place (visitor-ratings "Removed place").</summary>
        public void RemovePlace(ThoughtSubjectKind placeKind, long placeId)
        {
            for (var i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].PlaceKind == placeKind && _entries[i].PlaceId == placeId)
                {
                    _entries[i].PlaceKind = ThoughtSubjectKind.None;
                    _entries[i].PlaceId = 0;
                    _entries[i].PlaceAbs = 0f;
                }
            }
        }

        /// <summary>Puts a saved entry back.</summary>
        public void Restore(ReviewTopic topic, TallyEntry entry) => _entries[(int)topic] = entry;

        public void Clear() => Array.Clear(_entries, 0, _entries.Length);
    }

    /// <summary>Day ratings, visit ratings and stars (visitor-ratings "Day rating", "Visit rating"; guest-reviews "Stars").</summary>
    public static class VisitorRatings
    {
        /// <summary>A day rating from the mood at the end of the day: the mood rounded to 0.1.</summary>
        public static float DayRating(float mood) => (float)(Math.Round(VisitorMood.Clamp(mood) * 10.0, MidpointRounding.AwayFromZero) / 10.0);

        /// <summary>The mean of the day ratings of a visit; 0 when there are none.</summary>
        public static double VisitRating(IReadOnlyList<float> dayRatings)
        {
            if (dayRatings == null || dayRatings.Count == 0)
            {
                return 0.0;
            }

            var sum = 0.0;
            foreach (var r in dayRatings)
            {
                sum += r;
            }

            return sum / dayRatings.Count;
        }

        /// <summary>The resort-value star bands: below 20 → 1, 20–39 → 2, 40–59 → 3, 60–79 → 4, 80 and up → 5.</summary>
        public static int StarsOf(double rating) =>
            rating >= 80.0 ? 5 : rating >= 60.0 ? 4 : rating >= 40.0 ? 3 : rating >= 20.0 ? 2 : 1;
    }
}
