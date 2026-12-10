using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The lesson a visitor wants (game-play-ski-school-lessons design §2).</summary>
    public enum LessonType
    {
        None,
        KidsGroup,
        AdultGroup,
        Private,
    }

    /// <summary>Where a visitor is in their lesson day.</summary>
    public enum LessonPhase : byte
    {
        None,

        /// <summary>Walking to the ski school to book.</summary>
        ToSchool,

        /// <summary>Booked, waiting at the school for the session.</summary>
        Waiting,

        /// <summary>Walking from the school to the garden at the session's start.</summary>
        ToGarden,

        /// <summary>In the session in the ski garden (state <see cref="VisitorState.InLesson"/>).</summary>
        Garden,

        /// <summary>In the session on the group's lift and slope loop (normal riding and skiing states).</summary>
        Loop,
    }

    /// <summary>Why a lesson booking failed.</summary>
    public enum LessonRefusal
    {
        Price,
        Full,
    }

    public static class LessonTypes
    {
        /// <summary>The display name: "Kids' group", "Adult group", "Private".</summary>
        public static string NameOf(LessonType type) => type switch
        {
            LessonType.KidsGroup => "Kids' group",
            LessonType.AdultGroup => "Adult group",
            LessonType.Private => "Private",
            _ => "None",
        };

        /// <summary>Whether lessons of <paramref name="type"/> are taught in groups.</summary>
        public static bool IsGroup(LessonType type) => type == LessonType.KidsGroup || type == LessonType.AdultGroup;

        /// <summary>
        /// The lesson type of a visitor (design §2): every Beginner and 40 % of Novices want one; among them Private with
        /// 5 % (economy), 15 % (standard) or 40 % (premium, luxury), else a group lesson. There are no child visitors yet,
        /// so the group lesson is always Adult group. Drawn from a hash of the appearance seed, so the generator stream is
        /// untouched and an older save gets the same draw on every load.
        /// </summary>
        public static LessonType Draw(VisitorSkill skill, VisitorBudget budget, ulong seed, VisitorTuning tuning, bool child = false)
        {
            var wants = skill == VisitorSkill.Beginner || (skill == VisitorSkill.Novice && Roll(seed, WantSalt) < tuning.NoviceLessonShare);
            if (!wants)
            {
                return LessonType.None;
            }

            var privateShare = budget switch
            {
                VisitorBudget.Economy => tuning.PrivateLessonShareEconomy,
                VisitorBudget.Standard => tuning.PrivateLessonShareStandard,
                _ => tuning.PrivateLessonSharePremium,
            };
            if (Roll(seed, PrivateSalt) < privateShare)
            {
                return LessonType.Private;
            }

            return child ? LessonType.KidsGroup : LessonType.AdultGroup;
        }

        private static float Roll(ulong seed, uint salt)
        {
            var h = math.hash(new uint3((uint)seed, (uint)(seed >> 32), salt));
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        private const uint WantSalt = 0x6c65736eu; // "lesn"
        private const uint PrivateSalt = 0x70726976u; // "priv"
    }

    /// <summary>The three lesson prices, one per type, for every ski school (design §2).</summary>
    public sealed class LessonPrices
    {
        public static int DefaultKidsGroup => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.KidsGroupLesson.DefaultTaler;
        public static int DefaultAdultGroup => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.AdultGroupLesson.DefaultTaler;
        public static int DefaultPrivate => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.PrivateLesson.DefaultTaler;
        public static int MaxPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.KidsGroupLesson.MaxTaler;

        /// <summary>The step of the − / + buttons.</summary>
        public const int Step = 5;

        private int _kids = DefaultKidsGroup;
        private int _adult = DefaultAdultGroup;
        private int _private = DefaultPrivate;

        /// <summary>Raised with the type whose price changed.</summary>
        public event Action<LessonType> Changed;

        public int this[LessonType type]
        {
            get => type switch
            {
                LessonType.KidsGroup => _kids,
                LessonType.AdultGroup => _adult,
                LessonType.Private => _private,
                _ => 0,
            };
            set
            {
                var clamped = Math.Max(0, Math.Min(MaxPrice, value));
                if (clamped == this[type])
                {
                    return;
                }

                switch (type)
                {
                    case LessonType.KidsGroup:
                        _kids = clamped;
                        break;
                    case LessonType.AdultGroup:
                        _adult = clamped;
                        break;
                    case LessonType.Private:
                        _private = clamped;
                        break;
                    default:
                        return;
                }

                Changed?.Invoke(type);
            }
        }

        internal void Reset()
        {
            _kids = DefaultKidsGroup;
            _adult = DefaultAdultGroup;
            _private = DefaultPrivate;
        }
    }

    /// <summary>A ski school as the visitors see it: where to book and the garden its lessons meet in.</summary>
    public readonly struct LessonSchool
    {
        public LessonSchool(int id, float2 entrance, int instructors, string name, float2 garden, float gardenYawDegrees)
        {
            Id = id;
            Entrance = entrance;
            Instructors = instructors;
            Name = name;
            Garden = garden;
            GardenYawDegrees = gardenYawDegrees;
        }

        public int Id { get; }

        public float2 Entrance { get; }

        public int Instructors { get; }

        public string Name { get; }

        /// <summary>The centre of the ski garden nearest to the school (the school itself when there is none).</summary>
        public float2 Garden { get; }

        public float GardenYawDegrees { get; }
    }

    /// <summary>
    /// The ski schools for the visitors and where their wages go (design §3, §6). A separate interface from
    /// <see cref="IVisitorWorld"/> so worlds without ski schools need nothing new; the visitor system asks for it with
    /// <c>world as ILessonWorld</c>.
    /// </summary>
    public interface ILessonWorld
    {
        IReadOnlyList<LessonSchool> SkiSchools { get; }

        /// <summary>Books <paramref name="taler"/> of instructor wages for school <paramref name="schoolId"/>.</summary>
        void PayInstructorWages(int schoolId, long taler);
    }

    /// <summary>One instructor's group in a session (design §4).</summary>
    public sealed class LessonGroup
    {
        public int Instructor;
        public LessonType Type;
        public readonly List<int> Pupils = new List<int>();

        /// <summary>The loop lift (−1: the lesson stays in the garden) and the hardest colour of its way down.</summary>
        public int LoopLift = -1;

        public PisteColour Hardest;

        /// <summary>The slowest pupil's level: the group's ski pace.</summary>
        public VisitorSkill Pace;

        /// <summary>The route started (set at the session start).</summary>
        public bool Started;

        /// <summary>The last node a pupil chose at and the edge chosen, so the others follow the same way.</summary>
        public int LeadNode = -1;

        public int LeadEdge = -1;
    }

    /// <summary>One school's session on one day (morning or afternoon) and its groups.</summary>
    public sealed class LessonSession
    {
        public int SchoolId;
        public long Day;

        /// <summary>0 morning (10:00–12:30), 1 afternoon (13:30–15:30).</summary>
        public byte Slot;

        public bool Started;
        public bool Ended;
        public readonly List<LessonGroup> Groups = new List<LessonGroup>();

        /// <summary>The group <paramref name="visitorId"/> is in, or null.</summary>
        public LessonGroup GroupOf(int visitorId)
        {
            foreach (var g in Groups)
            {
                if (g.Pupils.Contains(visitorId))
                {
                    return g;
                }
            }

            return null;
        }

        /// <summary>The lowest instructor index not teaching a group in this session; −1 when all of <paramref name="instructors"/> teach.</summary>
        public int FreeInstructor(int instructors)
        {
            for (var i = 0; i < instructors; i++)
            {
                var busy = false;
                foreach (var g in Groups)
                {
                    busy |= g.Instructor == i;
                }

                if (!busy)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>One school's figures for one day (design §7).</summary>
    public sealed class LessonDayFigures
    {
        public int Pupils;
        public int RefusedPrice;
        public int RefusedFull;
        public long IncomeTaler;
    }

    /// <summary>A teaching instructor as the world draws them: school, instructor index and where they are (design §6).</summary>
    public readonly struct TeachingInstructor
    {
        public TeachingInstructor(int schoolId, int instructor, float2 position)
        {
            SchoolId = schoolId;
            Instructor = instructor;
            Position = position;
        }

        public int SchoolId { get; }

        public int Instructor { get; }

        public float2 Position { get; }
    }

    /// <summary>
    /// The lesson warnings (design §7): 25 or more "price" refusals in 5 days that are at least 35 % of the bookings
    /// tried, or 25 or more "full" refusals in 5 days. Each is raised again only after a price or instructor change, or
    /// after 5 more days.
    /// </summary>
    public sealed class LessonWarnings
    {
        public const int Days = 5;
        public const int MinRefusals = 25;
        public const float MinShare = 0.35f;

        /// <summary>One booking tried: day, school and its outcome (null: booked).</summary>
        public readonly List<(long Day, int SchoolId, LessonRefusal? Refusal)> Records = new List<(long, int, LessonRefusal?)>();

        /// <summary>The day of the last warning per reason; −1: none since the last change.</summary>
        public long PriceWarnedDay = -1;

        public long FullWarnedDay = -1;

        public void Record(long day, int schoolId, LessonRefusal? refusal)
        {
            Records.RemoveAll(r => r.Day <= day - Days);
            Records.Add((day, schoolId, refusal));
        }

        /// <summary>A price or instructor count changed: both warnings may be raised again.</summary>
        public void Rearm()
        {
            PriceWarnedDay = -1;
            FullWarnedDay = -1;
        }

        /// <summary>The refusals of <paramref name="reason"/> in the window, the bookings tried and the school with the most.</summary>
        public (int Refused, int Tried, int WorstSchool) Count(long day, LessonRefusal reason)
        {
            var refused = 0;
            var tried = 0;
            var bySchool = new SortedDictionary<int, int>();
            foreach (var r in Records)
            {
                if (r.Day <= day - Days)
                {
                    continue;
                }

                tried++;
                if (r.Refusal == reason)
                {
                    refused++;
                    bySchool.TryGetValue(r.SchoolId, out var n);
                    bySchool[r.SchoolId] = n + 1;
                }
            }

            var worst = -1;
            var most = 0;
            foreach (var pair in bySchool)
            {
                if (pair.Value > most)
                {
                    most = pair.Value;
                    worst = pair.Key;
                }
            }

            return (refused, tried, worst);
        }

        internal void Clear()
        {
            Records.Clear();
            Rearm();
        }
    }
}
