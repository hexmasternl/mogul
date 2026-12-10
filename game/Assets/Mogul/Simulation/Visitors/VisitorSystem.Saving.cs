using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>Saving the visitor simulation (format 10, task 2.3; riders' carriers and the motion clock from format 13).</summary>
    public sealed partial class VisitorSystem
    {
        public const string GeneratorStreamName = "visitor-generator";
        public const string AgentStreamName = "visitor-agents";

        public void CaptureInto(SaveSnapshot s)
        {
            s.Random.Streams[GeneratorStreamName] = GeneratorState;
            s.Random.Streams[AgentStreamName] = AgentState;
            var v = new VisitorsSnapshot { NextNotificationId = _nextNotificationId, StuckToday = StuckToday, StatsDay = StatsDay, MotionSeconds = MotionSeconds };
            foreach (var g in Registry.Groups)
            {
                v.Groups.Add(new VisitorGroupSnapshot
                {
                    Id = g.Id, Kind = g.Kind.ToString(), HomeKind = g.HomeKind.ToString(), HomeId = g.HomeId, StayStartDay = g.StayStartDay,
                    StayDays = g.StayDays, ArriveAt = g.ArriveAt, GoOutAt = g.GoOutAt, LeaveAt = g.LeaveAt, NightlyPriceTaler = g.NightlyPriceTaler,
                    Budget = g.Budget.HasValue ? g.Budget.Value.ToString() : "", Tolerance = g.Tolerance, HasArrived = g.HasArrived, EveningPlannedDay = g.EveningPlannedDay, MorningPlannedDay = g.MorningPlannedDay,
                });
            }

            foreach (var x in Registry.All)
            {
                v.Visitors.Add(new VisitorSnapshot
                {
                    Id = x.Id, GroupId = x.GroupId, Sex = x.Sex.ToString(), Sport = x.Sport.ToString(), Skill = x.Skill.ToString(),
                    AppearanceSeed = x.AppearanceSeed, Rental = x.Rental, Passes = (int[])x.Passes.Clone(), PassesPaidTaler = x.PassesPaidTaler,
                    State = x.State.ToString(), Position = new Vec2 { X = x.Position.x, Y = x.Position.y }, Node = x.Node, Edge = x.Edge,
                    Along = x.Along, LiftId = x.LiftId, Carrier = x.Carrier, Offset = x.Offset, WalkTarget = new Vec2 { X = x.WalkTarget.x, Y = x.WalkTarget.y }, WalkPurpose = x.WalkPurpose,
                    Route = x.Route.ToArray(), WaitUntil = x.WaitUntil, QueuedAt = x.QueuedAt, NoWaySince = x.NoWaySince, VenuesLeft = x.VenuesLeft, VenueId = x.VenueId,
                    RetailId = x.RetailId, RetailPhase = x.RetailPhase, RetailSince = x.RetailSince, RentedUntilDay = x.RentedUntilDay, WentWithoutDay = x.WentWithoutDay, ShopDay = x.ShopDay, ShopSale = x.ShopSale,
                    Patience = x.Patience, Mood = x.Mood, Thoughts = CaptureThoughts(x.Thoughts), SpentToday = x.SpentToday, SpentStay = x.SpentStay,
                    SkillPoints = x.SkillPoints, Lesson = x.Lesson.ToString(), LessonsRefused = x.LessonsRefused, LessonDay = x.LessonDay,
                    LessonFullDay = x.LessonFullDay, LessonSchool = x.LessonSchool, LessonSlot = x.LessonSlot, LessonPhase = x.LessonPhase.ToString(),
                });
            }

            foreach (var pair in Queues)
            {
                v.Queues.Add(new LiftQueueSnapshot { LiftId = pair.Key, Visitors = pair.Value.ToArray() });
            }

            v.QueueStats = new LiftQueueStatsSnapshot
            {
                TodayWaitSeconds = QueueStats.TodayWaitSeconds, TodayBoardings = QueueStats.TodayBoardings,
                YesterdayWaitSeconds = QueueStats.YesterdayWaitSeconds, YesterdayBoardings = QueueStats.YesterdayBoardings,
                HasYesterday = QueueStats.HasYesterday,
            };
            foreach (var pair in QueueStats.Lifts)
            {
                v.QueueStats.Lifts.Add(new LiftWaitSnapshot { LiftId = pair.Key, PeakToday = pair.Value.PeakToday, SpellStart = pair.Value.SpellStart, Warned = pair.Value.Warned });
            }

            foreach (var pair in Prices.Set)
            {
                v.Prices.Add(new NightlyPriceSnapshot { Kind = pair.Key.Kind.ToString(), Id = pair.Key.Id, PriceTaler = pair.Value });
            }

            foreach (var pair in Refusals.Rings)
            {
                v.Refusals.Add(new RefusalSnapshot
                {
                    Kind = pair.Key.Kind.ToString(), Id = pair.Key.Id, Days = pair.Value.Days.ToArray(), WarnedDay = pair.Value.WarnedDay,
                    WarnedPrice = pair.Value.WarnedPrice,
                });
            }

            v.Income = new VisitorIncomeSnapshot
            {
                Day = Income.Day, AccommodationToday = Income.AccommodationToday, AccommodationSeason = Income.AccommodationSeason,
                LiftPassToday = Income.LiftPassToday, LiftPassSeason = Income.LiftPassSeason,
                ByAccommodationToday = Income.ByAccommodationToday.Select(p => new StructureTalerSnapshot { Kind = p.Key.Kind.ToString(), Id = p.Key.Id, Taler = p.Value }).ToList(),
                ByAccommodationSeason = Income.ByAccommodationSeason.Select(p => new StructureTalerSnapshot { Kind = p.Key.Kind.ToString(), Id = p.Key.Id, Taler = p.Value }).ToList(),
                RentalToday = Income.RentalToday, RentalSeason = Income.RentalSeason, ShopToday = Income.ShopToday, ShopSeason = Income.ShopSeason,
                ByRetail = Income.ByRetailSeason.Select(p => new RetailIncomeSnapshot
                {
                    Id = p.Key.Id, Today = Income.ByRetailToday.TryGetValue(p.Key, out var today) ? today : 0, Season = p.Value,
                }).ToList(),
                SkiSchoolToday = Income.SkiSchoolToday, SkiSchoolSeason = Income.SkiSchoolSeason,
                BySchool = Income.BySchoolSeason.Select(p => new RetailIncomeSnapshot
                {
                    Id = p.Key.Id, Today = Income.BySchoolToday.TryGetValue(p.Key, out var today) ? today : 0, Season = p.Value,
                }).ToList(),
            };
            foreach (var pair in Stuck.Places)
            {
                v.Stuck.Add(new StuckPlaceSnapshot { Key = pair.Key, Count = pair.Value.Count });
            }

            v.OpenToPublic = OpenToPublic;
            v.LastGeneratedDay = LastGeneratedDay;
            v.Opening = new SeasonOpeningSnapshot
            {
                SeasonYear = Opening.SeasonYear, Open = Opening.Open, OpeningDay = Opening.OpeningDay,
                GuaranteeDaysLeft = Opening.GuaranteeDaysLeft, Announced = Opening.Announced,
            };
            v.Retail = CaptureRetail();
            v.Lessons = CaptureLessons();
            s.Visitors = v;
        }

        /// <summary>Restores from <paramref name="s"/>; an older save (no visitors) gives an empty resort with default prices.</summary>
        /// <summary>
        /// Gives every stay group without a budget (one from a save before format 21) the budget <see cref="BudgetFor"/>
        /// draws from its home's mix and its group id: deterministic, so loading the same save twice gives the same
        /// budgets (visitor-arrivals "Stay groups have a budget", scenario "Older save").
        /// </summary>
        public void FillMissingBudgets(System.Func<VisitorGroup, Mogul.Simulation.Accommodation.Lodging.BudgetMix> mixOf)
        {
            foreach (var g in Registry.Groups)
            {
                if (!g.Budget.HasValue)
                {
                    g.Budget = g.Kind == VisitorKind.StayGuest
                        ? BudgetFor(mixOf(g), g.Id)
                        : Mogul.Simulation.Economy.ResortValue.VisitorBudget.Standard;
                }
            }

            FillMissingLessons(); // a save before lessons: each visitor's lesson type from their seed and budget
        }

        public void RestoreFrom(SaveSnapshot s)
        {
            Reset();
            if (s.Random?.Streams != null)
            {
                if (s.Random.Streams.TryGetValue(GeneratorStreamName, out var g))
                {
                    GeneratorState = (uint)g;
                }

                if (s.Random.Streams.TryGetValue(AgentStreamName, out var a))
                {
                    AgentState = (uint)a;
                }
            }

            var v = s.Visitors;
            var o = v?.Opening;
            RestoreOpening(o == null ? null : new SeasonOpening
            {
                SeasonYear = o.SeasonYear, Open = o.Open, OpeningDay = o.OpeningDay, GuaranteeDaysLeft = o.GuaranteeDaysLeft, Announced = o.Announced,
            }, v?.OpenToPublic ?? false, v?.LastGeneratedDay ?? -1);
            if (v == null)
            {
                return;
            }

            _nextNotificationId = v.NextNotificationId;
            StuckToday = v.StuckToday;
            StatsDay = v.StatsDay;
            MotionSeconds = v.MotionSeconds;
            var groups = new Dictionary<int, VisitorGroup>();
            foreach (var g in v.Groups ?? new List<VisitorGroupSnapshot>())
            {
                var group = new VisitorGroup
                {
                    Kind = Parse(g.Kind, VisitorKind.StayGuest), HomeKind = Parse(g.HomeKind, VisitorHomeKind.Hotel), HomeId = g.HomeId,
                    StayStartDay = g.StayStartDay, StayDays = g.StayDays, ArriveAt = g.ArriveAt, GoOutAt = g.GoOutAt, LeaveAt = g.LeaveAt,
                    NightlyPriceTaler = g.NightlyPriceTaler, Tolerance = g.Tolerance, HasArrived = g.HasArrived,
                    Budget = System.Enum.TryParse<Mogul.Simulation.Economy.ResortValue.VisitorBudget>(g.Budget, out var budget)
                        ? budget
                        : (Mogul.Simulation.Economy.ResortValue.VisitorBudget?)null,
                    EveningPlannedDay = g.EveningPlannedDay, MorningPlannedDay = g.MorningPlannedDay,
                };
                Registry.RestoreGroup(group, g.Id);
                groups[g.Id] = group;
            }

            foreach (var x in (v.Visitors ?? new List<VisitorSnapshot>()).OrderBy(x => x.Id))
            {
                if (!groups.TryGetValue(x.GroupId, out var group))
                {
                    continue;
                }

                var visitor = new Visitor
                {
                    GroupId = x.GroupId, Kind = group.Kind, HomeKind = group.HomeKind, HomeId = group.HomeId, StayStartDay = group.StayStartDay,
                    StayDays = group.StayDays, Sex = Parse(x.Sex, VisitorSex.Female), Sport = Parse(x.Sport, VisitorSport.Ski),
                    Skill = Parse(x.Skill, VisitorSkill.Intermediate), AppearanceSeed = x.AppearanceSeed, Rental = x.Rental,
                    Passes = x.Passes ?? Array.Empty<int>(), PassesPaidTaler = x.PassesPaidTaler, State = Parse(x.State, VisitorState.InAccommodation),
                    Position = P(x.Position), Node = x.Node, Edge = x.Edge, Along = x.Along, LiftId = x.LiftId, Carrier = x.Carrier, Offset = x.Offset, WalkTarget = P(x.WalkTarget),
                    WalkPurpose = (byte)x.WalkPurpose, Route = new List<int>(x.Route ?? Array.Empty<int>()), WaitUntil = x.WaitUntil, QueuedAt = x.QueuedAt,
                    NoWaySince = x.NoWaySince, VenuesLeft = x.VenuesLeft, VenueId = x.VenueId,
                    RetailId = x.RetailId, RetailPhase = (byte)x.RetailPhase, RetailSince = x.RetailSince, RentedUntilDay = x.RentedUntilDay, WentWithoutDay = x.WentWithoutDay, ShopDay = x.ShopDay, ShopSale = x.ShopSale,
                    Patience = x.Patience >= 0 ? (byte)System.Math.Min(100, x.Patience) : VisitorNames.PatienceForId(x.Id),
                    Mood = x.Mood >= 0f ? VisitorMood.Clamp(x.Mood) : VisitorMood.Start(group.Kind), SpentToday = x.SpentToday, SpentStay = x.SpentStay,
                    Lesson = Parse(x.Lesson, LessonType.None), LessonsRefused = x.LessonsRefused, LessonDay = x.LessonDay, LessonFullDay = x.LessonFullDay,
                    LessonSchool = x.LessonSchool, LessonSlot = (byte)x.LessonSlot, LessonPhase = Parse(x.LessonPhase, LessonPhase.None),
                };
                // Skill points (format 26); an older save puts each visitor in the middle of their level's band.
                visitor.SetSkillPoints(x.SkillPoints >= 0 ? x.SkillPoints : VisitorSkills.MiddleOf(visitor.Skill));
                visitor.PreviousPosition = visitor.Position;
                visitor.Thoughts.Restore(RestoreThoughts(x.Thoughts));
                Registry.Restore(visitor, x.Id);
                foreach (var t in visitor.Thoughts.Items)
                {
                    Feed.Record(x.Id, t);
                }
                group.Members.Add(x.Id);
            }

            foreach (var q in v.Queues ?? new List<LiftQueueSnapshot>())
            {
                Queues[q.LiftId] = new List<int>((q.Visitors ?? Array.Empty<int>()).Where(id => Registry.Find(id) != null));
            }

            // Wait statistics (format 14); an older save has none and loads with empty statistics.
            var stats = v.QueueStats;
            if (stats != null)
            {
                QueueStats.TodayWaitSeconds = stats.TodayWaitSeconds;
                QueueStats.TodayBoardings = stats.TodayBoardings;
                QueueStats.YesterdayWaitSeconds = stats.YesterdayWaitSeconds;
                QueueStats.YesterdayBoardings = stats.YesterdayBoardings;
                QueueStats.HasYesterday = stats.HasYesterday;
                foreach (var l in stats.Lifts ?? new List<LiftWaitSnapshot>())
                {
                    QueueStats.Restore(l.LiftId, new LiftQueueStats.Lift { PeakToday = l.PeakToday, SpellStart = l.SpellStart, Warned = l.Warned });
                }
            }

            foreach (var p in v.Prices ?? new List<NightlyPriceSnapshot>())
            {
                if (Enum.TryParse<StructureKind>(p.Kind, out var kind))
                {
                    Prices.SetPrice(new StructureRef(kind, p.Id), p.PriceTaler);
                }
            }

            foreach (var r in v.Refusals ?? new List<RefusalSnapshot>())
            {
                if (Enum.TryParse<StructureKind>(r.Kind, out var kind))
                {
                    Refusals.Restore(new StructureRef(kind, r.Id),
                        new RefusalMonitor.Ring { Days = new List<long>(r.Days ?? Array.Empty<long>()), WarnedDay = r.WarnedDay, WarnedPrice = r.WarnedPrice });
                }
            }

            var income = v.Income ?? new VisitorIncomeSnapshot();
            Income.Day = income.Day;
            Income.AccommodationToday = income.AccommodationToday;
            Income.AccommodationSeason = income.AccommodationSeason;
            Income.LiftPassToday = income.LiftPassToday;
            Income.LiftPassSeason = income.LiftPassSeason;
            Income.RentalToday = income.RentalToday;
            Income.RentalSeason = income.RentalSeason;
            Income.ShopToday = income.ShopToday;
            Income.ShopSeason = income.ShopSeason;
            foreach (var r in income.ByRetail ?? new List<RetailIncomeSnapshot>())
            {
                Income.RestoreRetail(new StructureRef(StructureKind.Retail, r.Id), r.Today, r.Season);
            }

            Income.SkiSchoolToday = income.SkiSchoolToday;
            Income.SkiSchoolSeason = income.SkiSchoolSeason;
            foreach (var r in income.BySchool ?? new List<RetailIncomeSnapshot>())
            {
                Income.RestoreSchool(new StructureRef(StructureKind.SkiSchool, r.Id), r.Today, r.Season);
            }

            foreach (var t in income.ByAccommodationToday ?? new List<StructureTalerSnapshot>())
            {
                if (Enum.TryParse<StructureKind>(t.Kind, out var kind))
                {
                    Income.RestoreToday(new StructureRef(kind, t.Id), t.Taler);
                }
            }

            foreach (var t in income.ByAccommodationSeason ?? new List<StructureTalerSnapshot>())
            {
                if (Enum.TryParse<StructureKind>(t.Kind, out var kind))
                {
                    Income.RestoreSeason(new StructureRef(kind, t.Id), t.Taler);
                }
            }

            RestoreRetail(v.Retail);
            RestoreLessons(v.Lessons);

            foreach (var st in v.Stuck ?? new List<StuckPlaceSnapshot>())
            {
                Stuck.Restore(st.Key, st.Count);
            }
        }

        private static List<ThoughtSnapshot> CaptureThoughts(VisitorThoughts thoughts)
        {
            var list = new List<ThoughtSnapshot>();
            foreach (var t in thoughts.Items)
            {
                list.Add(new ThoughtSnapshot { Time = t.Time, Kind = t.Kind.ToString(), SubjectKind = t.SubjectKind.ToString(), SubjectId = t.SubjectId, Value = t.Value, Positive = t.Positive });
            }

            return list;
        }

        private static IEnumerable<Thought> RestoreThoughts(List<ThoughtSnapshot> snapshots)
        {
            foreach (var t in snapshots ?? new List<ThoughtSnapshot>())
            {
                if (Enum.TryParse<ThoughtKind>(t.Kind, out var kind) && Enum.TryParse<ThoughtSubjectKind>(t.SubjectKind, out var subject))
                {
                    yield return new Thought(t.Time, kind, subject, t.SubjectId, t.Value, t.Positive);
                }
            }
        }

        private static T Parse<T>(string text, T fallback) where T : struct => Enum.TryParse<T>(text, out var value) ? value : fallback;

        private static float2 P(Vec2 v) => v == null ? float2.zero : new float2(v.X, v.Y);
    }
}
