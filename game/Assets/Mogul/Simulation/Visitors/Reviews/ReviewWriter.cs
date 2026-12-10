using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Simulation.Visitors.Reviews
{
    /// <summary>
    /// Writes the review of a group leaving the resort for good (guest-reviews "One review per departing group", design
    /// §3): a member chosen from the group's seeds, stars from their visit rating, a sentence leading with the topic that
    /// hurt most (1–3 stars) or pleased most (4–5 stars) and naming its place. Pure: no randomness, no simulation state.
    /// </summary>
    public static class ReviewWriter
    {
        private const ulong ReviewSalt = 0x7265766965770001UL;
        private const ulong TemplateSalt = 0x74656D706C617465UL;

        /// <summary>
        /// The review of <paramref name="members"/> (the group's visitors), or null when no member has a day rating.
        /// <paramref name="placeName"/> gives a place's name now.
        /// </summary>
        public static Review Write(VisitorGroup group, IReadOnlyList<Visitor> members, ReviewTemplates templates,
            Func<ThoughtSubjectKind, long, string> placeName, long now)
        {
            var writer = ChooseWriter(members);
            if (writer == null)
            {
                return null;
            }

            templates ??= ReviewTemplates.CreateDefault();
            var rating = writer.VisitRating;
            var stars = VisitorRatings.StarsOf(rating);
            var review = new Review
            {
                WriterName = writer.Name,
                Skill = writer.Skill,
                Budget = group?.Budget ?? VisitorBudget.Standard,
                Kind = group?.Kind ?? writer.Kind,
                Days = writer.DayRatings.Count,
                Stars = stars,
                Rating = rating,
                Time = now,
            };

            if (TryLeadTopic(writer.Tally, stars >= 4, out var topic))
            {
                var entry = writer.Tally[topic];
                var name = entry.HasPlace ? placeName?.Invoke(entry.PlaceKind, entry.PlaceId) : null;
                var withPlace = !string.IsNullOrEmpty(name);
                var list = templates.For(topic, stars >= 4, withPlace);
                review.HasTopic = true;
                review.Topic = topic;
                if (withPlace)
                {
                    review.PlaceKind = entry.PlaceKind;
                    review.PlaceId = entry.PlaceId;
                    review.PlaceName = name;
                }

                review.Text = ReviewTemplates.Fill(Pick(list, writer.AppearanceSeed, (ulong)topic + 1), name, entry.Count, review.Days);
            }
            else
            {
                review.Text = ReviewTemplates.Fill(Pick(templates.NeutralFor(stars), writer.AppearanceSeed, 100UL + (ulong)stars), null, 0, review.Days);
            }

            return review;
        }

        /// <summary>The writer: of the members with a day rating, ordered by id, the one the group's seeds pick; null when none.</summary>
        public static Visitor ChooseWriter(IReadOnlyList<Visitor> members)
        {
            var rated = new List<Visitor>();
            ulong seed = ReviewSalt;
            if (members != null)
            {
                foreach (var v in members)
                {
                    if (v != null)
                    {
                        seed = Mix(seed ^ v.AppearanceSeed);
                        if (v.DayRatings.Count > 0)
                        {
                            rated.Add(v);
                        }
                    }
                }
            }

            if (rated.Count == 0)
            {
                return null;
            }

            rated.Sort((a, b) => a.Id.CompareTo(b.Id));
            return rated[(int)(Mix(seed) % (ulong)rated.Count)];
        }

        /// <summary>The topic to lead with: the largest gain (positive) or loss; ties go to the earlier topic.</summary>
        public static bool TryLeadTopic(VisitTally tally, bool positive, out ReviewTopic topic)
        {
            topic = ReviewTopic.LiftsAndQueues;
            var best = 0f;
            var found = false;
            foreach (var t in ReviewTopics.All)
            {
                var e = tally[t];
                var size = positive ? e.PosSum : -e.NegSum;
                if (size > best)
                {
                    best = size;
                    topic = t;
                    found = true;
                }
            }

            return found;
        }

        private static string Pick(IReadOnlyList<string> list, ulong seed, ulong salt) =>
            list == null || list.Count == 0 ? string.Empty : list[(int)(Mix(seed ^ TemplateSalt ^ (salt * 0x9E3779B97F4A7C15UL)) % (ulong)list.Count)];

        /// <summary>SplitMix64's finaliser.</summary>
        private static ulong Mix(ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
