using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Simulation.Visitors.Reviews
{
    /// <summary>
    /// One guest review (guest-reviews "Review contents"): who wrote it, their visit, the stars, the sentence and the
    /// topic and place it leads with. The place's name is kept as written, so it survives a rename or demolition.
    /// </summary>
    public sealed class Review
    {
        public string WriterName = string.Empty;
        public VisitorSkill Skill;
        public VisitorBudget Budget;
        public VisitorKind Kind;

        /// <summary>Days of the visit (the writer's day ratings).</summary>
        public int Days;

        /// <summary>1–5.</summary>
        public int Stars;

        /// <summary>The writer's visit rating (0–100).</summary>
        public double Rating;

        public string Text = string.Empty;

        /// <summary>The topic the sentence leads with; <see cref="HasTopic"/> is false for a neutral sentence.</summary>
        public bool HasTopic;

        public ReviewTopic Topic;

        /// <summary>The place the sentence names (<see cref="ThoughtSubjectKind.None"/>: none), its id and its name when written.</summary>
        public ThoughtSubjectKind PlaceKind;

        public long PlaceId;

        public string PlaceName = string.Empty;

        /// <summary>Game seconds when the review was written.</summary>
        public long Time;

        public bool HasPlace => PlaceKind != ThoughtSubjectKind.None;

        public string KindText => Kind == VisitorKind.StayGuest ? "Stay guest" : "Day visitor";

        public string DaysText => Days == 1 ? "1 day" : Days + " days";
    }

    /// <summary>The latest <see cref="Capacity"/> guest reviews, oldest first inside (guest-reviews "Bounded, saved feed").</summary>
    public sealed class ReviewFeed
    {
        public const int Capacity = 200;

        private readonly List<Review> _items = new List<Review>(Capacity);

        public int Count => _items.Count;

        /// <summary>The reviews in write order, oldest first.</summary>
        public IReadOnlyList<Review> Items => _items;

        public Review this[int index] => _items[index];

        /// <summary>Raised after a review was added or the feed was restored or cleared.</summary>
        public event Action Changed;

        public void Add(Review review)
        {
            if (review == null)
            {
                return;
            }

            _items.Add(review);
            while (_items.Count > Capacity)
            {
                _items.RemoveAt(0);
            }

            Changed?.Invoke();
        }

        /// <summary>Replaces everything with <paramref name="reviews"/> in write order (a load); only the newest <see cref="Capacity"/> stay.</summary>
        public void Restore(IEnumerable<Review> reviews)
        {
            _items.Clear();
            foreach (var r in reviews ?? Array.Empty<Review>())
            {
                if (r != null)
                {
                    _items.Add(r);
                }
            }

            while (_items.Count > Capacity)
            {
                _items.RemoveAt(0);
            }

            Changed?.Invoke();
        }

        public void Clear()
        {
            _items.Clear();
            Changed?.Invoke();
        }

        /// <summary>The newest review first.</summary>
        public IEnumerable<Review> NewestFirst()
        {
            for (var i = _items.Count - 1; i >= 0; i--)
            {
                yield return _items[i];
            }
        }
    }
}
