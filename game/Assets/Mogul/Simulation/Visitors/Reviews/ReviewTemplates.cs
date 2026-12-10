using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Visitors.Reviews
{
    /// <summary>The sentences of one topic and polarity: with a place to name (they hold <c>{place}</c>) and without.</summary>
    [Serializable]
    public sealed class ReviewTemplateGroup
    {
        public ReviewTopic Topic;
        public bool Positive;

        /// <summary>Sentences naming the topic's place; each holds <c>{place}</c>.</summary>
        public string[] WithPlace = Array.Empty<string>();

        /// <summary>Sentences for a topic without a place (or whose place is gone); none holds <c>{place}</c>.</summary>
        public string[] General = Array.Empty<string>();
    }

    /// <summary>The neutral sentences of one star band (a review whose tally has nothing to lead with).</summary>
    [Serializable]
    public sealed class NeutralTemplateBand
    {
        public int Stars;
        public string[] Sentences = Array.Empty<string>();
    }

    /// <summary>
    /// The review sentences (game-play-guest-reviews design §3): per topic and polarity 3–4 sentences with
    /// <c>{place}</c> (the place's name when written), <c>{count}</c> ("once", "twice", "3 times": the moments of the
    /// topic) and <c>{days}</c> ("1 day", "4 days": the visit), plus neutral sentences per star band. A designer copy
    /// lives in <c>Resources/ReviewTemplates.asset</c>; these are the code defaults. English, like the rest of the UI.
    /// </summary>
    [Serializable]
    public sealed class ReviewTemplates
    {
        public const string Place = "{place}";
        public const string Count = "{count}";
        public const string Days = "{days}";

        public List<ReviewTemplateGroup> Groups = new List<ReviewTemplateGroup>();
        public List<NeutralTemplateBand> Neutral = new List<NeutralTemplateBand>();

        /// <summary>The sentences of <paramref name="topic"/> and polarity, naming a place or not; falls back to the defaults when missing.</summary>
        public IReadOnlyList<string> For(ReviewTopic topic, bool positive, bool withPlace)
        {
            foreach (var g in Groups)
            {
                if (g != null && g.Topic == topic && g.Positive == positive)
                {
                    var list = withPlace ? g.WithPlace : g.General;
                    if (list != null && list.Length > 0)
                    {
                        return list;
                    }
                }
            }

            return this == DefaultSet ? Array.Empty<string>() : DefaultSet.For(topic, positive, withPlace);
        }

        /// <summary>The neutral sentences of a star band (1–5).</summary>
        public IReadOnlyList<string> NeutralFor(int stars)
        {
            foreach (var band in Neutral)
            {
                if (band != null && band.Stars == stars && band.Sentences != null && band.Sentences.Length > 0)
                {
                    return band.Sentences;
                }
            }

            return this == DefaultSet ? Array.Empty<string>() : DefaultSet.NeutralFor(stars);
        }

        /// <summary>Fills the placeholders of <paramref name="template"/>.</summary>
        public static string Fill(string template, string place, int count, int days) =>
            (template ?? string.Empty)
            .Replace(Place, place ?? string.Empty)
            .Replace(Count, CountText(count))
            .Replace(Days, days == 1 ? "1 day" : Math.Max(0, days) + " days");

        public static string CountText(int count) => count <= 1 ? "once" : count == 2 ? "twice" : count + " times";

        private static readonly ReviewTemplates DefaultSet = CreateDefault();

        public static ReviewTemplates CreateDefault()
        {
            var t = new ReviewTemplates();

            void Add(ReviewTopic topic, bool positive, string[] withPlace, string[] general) =>
                t.Groups.Add(new ReviewTemplateGroup { Topic = topic, Positive = positive, WithPlace = withPlace, General = general });

            Add(ReviewTopic.LiftsAndQueues, false,
                new[] { "Waited ages at {place}, {count}. Not coming back.", "The queue at {place} ate half my day.", "Spent more time in the line for {place} than on the snow.", "{days} and {place} was always packed." },
                new[] { "Far too much queueing for the lifts.", "The lifts couldn't cope with the crowds.", "Too much standing around, too little skiing." });
            Add(ReviewTopic.LiftsAndQueues, true,
                new[] { "Walked straight onto {place} every time.", "{place} got us up the hill in no time.", "Hardly any queue at {place}. Bliss." },
                new[] { "Short queues everywhere, loads of skiing.", "The lifts ran like clockwork.", "Never waited long for a lift." });
            Add(ReviewTopic.Pistes, false,
                new[] { "{place} was no fun for someone at my level.", "Kept ending up on {place}, not my kind of run.", "Got stuck near {place} and couldn't find a way on." },
                new[] { "Not enough runs that suit me.", "The pistes didn't match my skiing at all.", "Found myself stranded on the mountain." });
            Add(ReviewTopic.Pistes, true,
                new[] { "Perfect runs on {place}, would book again.", "Skied {place} {count} and loved it.", "{place} is a gem of a run." },
                new[] { "Great runs for my level.", "Brilliant skiing for {days}.", "The pistes were just right for me." });
            Add(ReviewTopic.Snow, false,
                new[] { "Poor snow on {place}.", "{place} was icy and bare.", "Patchy cover on {place}." },
                new[] { "The snow let us down.", "Icy, thin cover everywhere.", "Not much snow to speak of." });
            Add(ReviewTopic.Snow, true,
                new[] { "Fresh powder on {place}!", "Perfect snow on {place}.", "{place} was beautifully groomed." },
                new[] { "The snow was excellent.", "Lovely snow for {days}.", "Great cover from top to bottom." });
            Add(ReviewTopic.FoodAndDrink, false,
                new[] { "Couldn't find a table at {place}.", "{place} was a disappointment.", "Long wait for food at {place}." },
                new[] { "Hard to get a decent meal here.", "Not enough places to eat.", "The food was nothing special." });
            Add(ReviewTopic.FoodAndDrink, true,
                new[] { "Lovely evening at {place}.", "Best après ski at {place}!", "Great food and drinks at {place}." },
                new[] { "Lovely evenings out.", "Great places to eat and drink.", "The après ski was the highlight." });
            Add(ReviewTopic.Lodging, false,
                new[] { "{place} was pricey for what it is.", "Not impressed with {place}.", "{place} didn't live up to its price." },
                new[] { "Our room was overpriced.", "The accommodation was a let-down.", "Paid too much for our beds." });
            Add(ReviewTopic.Lodging, true,
                new[] { "Lovely room at {place}.", "{place} was great value.", "Would stay at {place} again." },
                new[] { "Comfortable stay at a fair price.", "A great place to sleep after skiing.", "Our accommodation was spot on." });
            Add(ReviewTopic.Prices, false,
                new[] { "Everything at {place} cost too much.", "{place} wants far too much money.", "Steep prices at {place}." },
                new[] { "Everything here costs too much.", "Ski lessons cost a fortune here.", "Too pricey for what you get." });
            Add(ReviewTopic.Prices, true,
                new[] { "Fair prices at {place}.", "{place} was good value.", "Reasonable prices at {place}." },
                new[] { "Good value for money.", "Fair prices all round.", "Didn't break the bank." });
            Add(ReviewTopic.Services, false,
                new[] { "{place} let us down.", "Poor service at {place}.", "Nothing worked at {place}." },
                new[] { "Never a toilet near when you need one.", "The services here need work.", "Little things kept going wrong." });
            Add(ReviewTopic.Services, true,
                new[] { "Great service at {place}.", "{place} was really handy.", "Everything ran smoothly at {place}." },
                new[] { "Learned a lot at ski school.", "Handy lockers and good facilities.", "Everything was well organised." });

            t.Neutral.Add(new NeutralTemplateBand { Stars = 1, Sentences = new[] { "A miserable trip, nothing went right.", "Wouldn't recommend it.", "{days} I won't get back." } });
            t.Neutral.Add(new NeutralTemplateBand { Stars = 2, Sentences = new[] { "Expected more from this place.", "A disappointing visit.", "Not great, not terrible. Mostly not great." } });
            t.Neutral.Add(new NeutralTemplateBand { Stars = 3, Sentences = new[] { "A decent few days, nothing special.", "It was fine.", "OK for a short visit." } });
            t.Neutral.Add(new NeutralTemplateBand { Stars = 4, Sentences = new[] { "Nice resort, had a good time.", "A pleasant stay of {days}, would come back.", "Enjoyed it overall." } });
            t.Neutral.Add(new NeutralTemplateBand { Stars = 5, Sentences = new[] { "Fantastic visit, can't wait to return!", "Everything was perfect.", "Best ski trip in years." } });
            return t;
        }
    }
}
