using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The mood bands shown to the player (visitor-mood "Every visitor has a mood").</summary>
    public enum VisitorMoodBand
    {
        Miserable,
        Unhappy,
        Ok,
        Happy,
        Delighted,
    }

    /// <summary>Mood values: where a visitor starts, how a night moves it and which band it is in.</summary>
    public static class VisitorMood
    {
        public const float Min = 0f;
        public const float Max = 100f;
        public const float StayStart = 65f;
        public const float DayStart = 60f;

        public static float Start(VisitorKind kind) => kind == VisitorKind.StayGuest ? StayStart : DayStart;

        public static float Clamp(float mood) => math.clamp(mood, Min, Max);

        /// <summary>A stay guest's mood after a night: halfway back towards <see cref="StayStart"/>.</summary>
        public static float Overnight(float mood) => Clamp(mood + (StayStart - mood) * 0.5f);

        public static VisitorMoodBand BandOf(float mood) =>
            mood >= 80f ? VisitorMoodBand.Delighted
            : mood >= 60f ? VisitorMoodBand.Happy
            : mood >= 40f ? VisitorMoodBand.Ok
            : mood >= 20f ? VisitorMoodBand.Unhappy
            : VisitorMoodBand.Miserable;

        public static string BandName(VisitorMoodBand band) => band switch
        {
            VisitorMoodBand.Delighted => "Delighted",
            VisitorMoodBand.Happy => "Happy",
            VisitorMoodBand.Ok => "OK",
            VisitorMoodBand.Unhappy => "Unhappy",
            _ => "Miserable",
        };
    }

    /// <summary>
    /// What a thought is about. New kinds are only ever appended (saved by name); later changes (guest amenities, ski
    /// school) add their own and their text and polarity in <see cref="ThoughtKinds"/>.
    /// </summary>
    public enum ThoughtKind
    {
        LongWait,
        ShortWait,
        GoodRun,
        EasyRun,
        HardRun,
        Stuck,
        LiftStoppedRiding,
        LiftStoppedQueueing,
        Venue,
        ArrivalNice,
        ArrivalPricey,

        /// <summary>A pupil finished a ski school session (game-play-ski-school-lessons).</summary>
        LessonFinished,

        /// <summary>A lesson booking was refused for its price or because the school was full.</summary>
        LessonTooExpensive,
        LessonFull,

        /// <summary>Guest amenities (game-play-guest-amenities): comfort ran out, a locker was rented, a pass line was given up.</summary>
        NoToilet,
        LockerHandy,
        PassQueueGaveUp,

        /// <summary>A visitor had to ski a slope above their skill (game-play-visitor-stuck-routing design §6).</summary>
        TooDifficult,
    }

    /// <summary>The kind of place a thought concerns; <see cref="Thought.SubjectId"/> is that place's id (or key for a stuck place).</summary>
    public enum ThoughtSubjectKind
    {
        None,
        Lift,
        Slope,
        Apartment,
        Hotel,
        Lodging,
        Venue,
        ParkingLot,

        /// <summary>A place a visitor is stuck at: the subject id is the network node key (<see cref="VisitorSystem.KeyOf"/>).</summary>
        StuckPlace,
    }

    /// <summary>One thought: game time, kind, subject, a value (such as the minutes waited) and its polarity. Text is made on display.</summary>
    public readonly struct Thought : IEquatable<Thought>
    {
        public Thought(long time, ThoughtKind kind, ThoughtSubjectKind subjectKind, long subjectId, int value, bool positive)
        {
            Time = time;
            Kind = kind;
            SubjectKind = subjectKind;
            SubjectId = subjectId;
            Value = value;
            Positive = positive;
        }

        public long Time { get; }
        public ThoughtKind Kind { get; }
        public ThoughtSubjectKind SubjectKind { get; }
        public long SubjectId { get; }
        public int Value { get; }
        public bool Positive { get; }

        public bool Equals(Thought o) => Time == o.Time && Kind == o.Kind && SubjectKind == o.SubjectKind && SubjectId == o.SubjectId && Value == o.Value && Positive == o.Positive;

        public override bool Equals(object obj) => obj is Thought t && Equals(t);

        public override int GetHashCode() => HashCode.Combine(Time, Kind, SubjectKind, SubjectId, Value, Positive);
    }

    /// <summary>The text of each thought kind: the sentence a visitor says and the summary the feed groups under.</summary>
    public static class ThoughtKinds
    {
        public static bool IsWait(ThoughtKind kind) => kind == ThoughtKind.LongWait;

        /// <summary>"Waited 18 minutes at Dorfbahn." and its kin; <paramref name="place"/> is the subject's current name.</summary>
        public static string Sentence(ThoughtKind kind, int value, string place) => kind switch
        {
            ThoughtKind.LongWait => "Waited " + value + (value == 1 ? " minute at " : " minutes at ") + place + ".",
            ThoughtKind.ShortWait => "Walked straight onto " + place + ".",
            ThoughtKind.GoodRun => "Great run on " + place + ".",
            ThoughtKind.EasyRun => place + " is too easy for me.",
            ThoughtKind.HardRun => place + " was a bit hard.",
            ThoughtKind.Stuck => "I can't find a way on from " + place + ".",
            ThoughtKind.LiftStoppedRiding => place + " broke down while I was on it.",
            ThoughtKind.LiftStoppedQueueing => place + " stopped while I was queueing.",
            ThoughtKind.Venue => "Lovely evening at " + place + ".",
            ThoughtKind.ArrivalNice => "Nice place, " + place + ".",
            ThoughtKind.ArrivalPricey => place + " is pricey.",
            ThoughtKind.LessonFinished => "Learned a lot at ski school.",
            ThoughtKind.LessonTooExpensive => "Ski lessons cost too much here.",
            ThoughtKind.LessonFull => "The ski school was fully booked.",
            ThoughtKind.NoToilet => "No toilet anywhere near.",
            ThoughtKind.LockerHandy => "Handy to leave my bag in a locker.",
            ThoughtKind.PassQueueGaveUp => "Gave up queueing for a lift pass.",
            ThoughtKind.TooDifficult => place + " is too difficult for me.",
            _ => place,
        };

        /// <summary>The feed's group sentence: "Waited too long at Dorfbahn".</summary>
        public static string Summary(ThoughtKind kind, string place) => kind switch
        {
            ThoughtKind.LongWait => "Waited too long at " + place,
            ThoughtKind.ShortWait => "Walked straight onto " + place,
            ThoughtKind.GoodRun => "Great runs on " + place,
            ThoughtKind.EasyRun => place + " is too easy",
            ThoughtKind.HardRun => place + " is a bit hard",
            ThoughtKind.Stuck => "Stuck near " + place,
            ThoughtKind.LiftStoppedRiding => place + " broke down with riders on it",
            ThoughtKind.LiftStoppedQueueing => place + " stopped while queueing",
            ThoughtKind.Venue => "Lovely evening at " + place,
            ThoughtKind.ArrivalNice => "Nice place, " + place,
            ThoughtKind.ArrivalPricey => place + " is pricey",
            ThoughtKind.LessonFinished => "Learned a lot at ski school",
            ThoughtKind.LessonTooExpensive => "Ski lessons cost too much",
            ThoughtKind.LessonFull => "The ski school was fully booked",
            ThoughtKind.NoToilet => "No toilet anywhere near",
            ThoughtKind.LockerHandy => "Handy to leave a bag in a locker",
            ThoughtKind.PassQueueGaveUp => "Gave up queueing for a lift pass",
            ThoughtKind.TooDifficult => place + " is too difficult",
            _ => place,
        };
    }

    /// <summary>
    /// A visitor's latest thoughts (visitor-mood "Events write thoughts"): a ring of <see cref="Capacity"/>, oldest first
    /// inside. A thought of the same kind and subject within <see cref="MergeSeconds"/> of an earlier one replaces it.
    /// </summary>
    public sealed class VisitorThoughts
    {
        public const int Capacity = 5;

        /// <summary>60 game minutes.</summary>
        public const long MergeSeconds = 60 * 60;

        private readonly List<Thought> _items = new List<Thought>(Capacity);

        public int Count => _items.Count;

        /// <summary>The thoughts, oldest first.</summary>
        public IReadOnlyList<Thought> Items => _items;

        public Thought this[int index] => _items[index];

        public void Add(Thought thought)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                var old = _items[i];
                if (old.Kind == thought.Kind && old.SubjectKind == thought.SubjectKind && old.SubjectId == thought.SubjectId
                    && thought.Time - old.Time <= MergeSeconds)
                {
                    _items.RemoveAt(i);
                    break;
                }
            }

            _items.Add(thought);
            while (_items.Count > Capacity)
            {
                _items.RemoveAt(0);
            }
        }

        /// <summary>Replaces everything with <paramref name="thoughts"/> (a load); only the newest <see cref="Capacity"/> are kept.</summary>
        public void Restore(IEnumerable<Thought> thoughts)
        {
            _items.Clear();
            foreach (var t in thoughts)
            {
                _items.Add(t);
            }

            while (_items.Count > Capacity)
            {
                _items.RemoveAt(0);
            }
        }

        /// <summary>The newest thought first.</summary>
        public IEnumerable<Thought> NewestFirst()
        {
            for (var i = _items.Count - 1; i >= 0; i--)
            {
                yield return _items[i];
            }
        }
    }
}
