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

        /// <summary>The injury rolls' stream (format 46, game-play-ski-patrol-rescue); an older save starts it from its seed.</summary>
        public const string InjuryStreamName = "visitor-injuries";

        private static InjurySeverity ParseInjury(string s) => Enum.TryParse<InjurySeverity>(s, out var v) ? v : InjurySeverity.None;

        public void CaptureInto(SaveSnapshot s)
        {
            s.Random.Streams[GeneratorStreamName] = GeneratorState;
            s.Random.Streams[AgentStreamName] = AgentState;
            s.Random.Streams[InjuryStreamName] = _injuryRandom.state;
            var v = new VisitorsSnapshot { NextNotificationId = _nextNotificationId, StuckToday = StuckToday, StatsDay = StatsDay, MotionSeconds = MotionSeconds,
                TurnedAwayToday = TurnedAwayToday, TurnedAwayDay = TurnedAwayDay, MinorInjuriesToday = MinorInjuriesToday, ModerateInjuriesToday = ModerateInjuriesToday };
            foreach (var g in Registry.Groups)
            {
                v.Groups.Add(new VisitorGroupSnapshot
                {
                    Id = g.Id, Kind = g.Kind.ToString(), HomeKind = g.HomeKind.ToString(), HomeId = g.HomeId, StayStartDay = g.StayStartDay,
                    StayDays = g.StayDays, ArriveAt = g.ArriveAt, GoOutAt = g.GoOutAt, LeaveAt = g.LeaveAt, NightlyPriceTaler = g.NightlyPriceTaler,
                    Budget = g.Budget.HasValue ? g.Budget.Value.ToString() : "", Tolerance = g.Tolerance, HasArrived = g.HasArrived, EveningPlannedDay = g.EveningPlannedDay, MorningPlannedDay = g.MorningPlannedDay, EndsStayEarly = g.EndsStayEarly,
                    VenueStopDay = g.VenueStopDay,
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
                    VenueStop = x.VenueStop, VenueVisitsToday = x.VenueVisitsToday, LunchDay = x.LunchDay, StopSlopeId = x.StopSlopeId,
                    RetailId = x.RetailId, RetailPhase = x.RetailPhase, RetailSince = x.RetailSince, RentedUntilDay = x.RentedUntilDay, WentWithoutDay = x.WentWithoutDay, ShopDay = x.ShopDay, ShopSale = x.ShopSale,
                    Patience = x.Patience, Mood = x.Mood, Thoughts = CaptureThoughts(x.Thoughts), SpentToday = x.SpentToday, SpentStay = x.SpentStay,
                    SkillPoints = x.SkillPoints, Lesson = x.Lesson.ToString(), LessonsRefused = x.LessonsRefused, LessonDay = x.LessonDay,
                    LessonFullDay = x.LessonFullDay, LessonSchool = x.LessonSchool, LessonSlot = x.LessonSlot, LessonPhase = x.LessonPhase.ToString(),
                    PassUntilDay = x.PassUntilDay, WentWithoutPassDay = x.WentWithoutPassDay, IsSeasonHolder = x.IsSeasonHolder, SalesKind = x.SalesPoint.Kind.ToString(), SalesId = x.SalesPoint.Id,
                    SalesPhase = x.SalesPhase, SalesSince = x.SalesSince, Comfort = x.Comfort, ComfortDropPerHour = x.ComfortDropPerHour,
                    ToiletKind = x.ToiletAt.Kind.ToString(), ToiletId = x.ToiletAt.Id, ToiletPhase = x.ToiletPhase, ToiletSince = x.ToiletSince,
                    DayEndedDay = x.DayEndedDay, LockerRoom = x.LockerRoom, LockerDay = x.LockerDay,
                    Injury = x.Injury.ToString(), PendingInjury = x.PendingInjury.ToString(), InjuryAt = x.InjuryAt, InjurySlopeId = x.InjurySlopeId,
                    ClinicId = x.ClinicId, TreatmentUntil = x.TreatmentUntil,
                    DayRatings = new List<float>(x.DayRatings), LastRatedDay = x.LastRatedDay, Tally = CaptureTally(x.Tally),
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
                BySalesPoint = Income.BySalesPointSeason.Select(p => new StructureIncomeSnapshot
                {
                    Kind = p.Key.Kind.ToString(), Id = p.Key.Id, Today = Income.BySalesPointToday.TryGetValue(p.Key, out var today) ? today : 0, Season = p.Value,
                }).ToList(),
                LockersToday = Income.LockersToday, LockersSeason = Income.LockersSeason,
                ByLockerRoom = Income.ByLockerRoomSeason.Select(p => new StructureIncomeSnapshot
                {
                    Kind = p.Key.Kind.ToString(), Id = p.Key.Id, Today = Income.ByLockerRoomToday.TryGetValue(p.Key, out var today) ? today : 0, Season = p.Value,
                }).ToList(),
                FoodAndDrinkToday = Income.FoodAndDrinkToday, FoodAndDrinkSeason = Income.FoodAndDrinkSeason,
                ByVenue = Income.ByVenueSeason.Select(p => new StructureIncomeSnapshot
                {
                    Kind = p.Key.Kind.ToString(), Id = p.Key.Id, Today = Income.ByVenueToday.TryGetValue(p.Key, out var today) ? today : 0, Season = p.Value,
                    Guests = Income.GuestsByVenueToday.TryGetValue(p.Key, out var guests) ? guests : 0,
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
            v.Amenities = CaptureAmenities();
            v.Reviews = CaptureReviews();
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

                if (s.Random.Streams.TryGetValue(InjuryStreamName, out var injuries) && injuries != 0)
                {
                    _injuryRandom.state = (uint)injuries;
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
            TurnedAwayToday = v.TurnedAwayToday;
            TurnedAwayDay = v.TurnedAwayDay;
            MotionSeconds = v.MotionSeconds;
            MinorInjuriesToday = v.MinorInjuriesToday;
            ModerateInjuriesToday = v.ModerateInjuriesToday;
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
                    EveningPlannedDay = g.EveningPlannedDay, MorningPlannedDay = g.MorningPlannedDay, VenueStopDay = g.VenueStopDay, EndsStayEarly = g.EndsStayEarly,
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
                    VenueStop = (byte)x.VenueStop, VenueVisitsToday = (byte)x.VenueVisitsToday, LunchDay = x.LunchDay, StopSlopeId = x.StopSlopeId,
                    RetailId = x.RetailId, RetailPhase = (byte)x.RetailPhase, RetailSince = x.RetailSince, RentedUntilDay = x.RentedUntilDay, WentWithoutDay = x.WentWithoutDay, ShopDay = x.ShopDay, ShopSale = x.ShopSale,
                    Patience = x.Patience >= 0 ? (byte)System.Math.Min(100, x.Patience) : VisitorNames.PatienceForId(x.Id),
                    Mood = x.Mood >= 0f ? VisitorMood.Clamp(x.Mood) : VisitorMood.Start(group.Kind), SpentToday = x.SpentToday, SpentStay = x.SpentStay,
                    Lesson = Parse(x.Lesson, LessonType.None), LessonsRefused = x.LessonsRefused, LessonDay = x.LessonDay, LessonFullDay = x.LessonFullDay,
                    LessonSchool = x.LessonSchool, LessonSlot = (byte)x.LessonSlot, LessonPhase = Parse(x.LessonPhase, LessonPhase.None),
                    // Format 27: an older save paid on arrival, so the passes cover the stay (the day for a day visitor).
                    PassUntilDay = x.PassUntilDay != long.MinValue ? x.PassUntilDay
                        : group.Kind == VisitorKind.StayGuest ? group.StayStartDay + group.StayDays - 1 : group.StayStartDay,
                    WentWithoutPassDay = x.WentWithoutPassDay, IsSeasonHolder = x.IsSeasonHolder, SalesPoint = Ref(x.SalesKind, x.SalesId), SalesPhase = (byte)x.SalesPhase, SalesSince = x.SalesSince,
                    Comfort = x.Comfort >= 0f ? System.Math.Min(100f, x.Comfort) : 100f, ComfortDropPerHour = x.ComfortDropPerHour,
                    ToiletAt = Ref(x.ToiletKind, x.ToiletId), ToiletPhase = (byte)x.ToiletPhase, ToiletSince = x.ToiletSince,
                    DayEndedDay = x.DayEndedDay, LockerRoom = x.LockerRoom, LockerDay = x.LockerDay,
                    Injury = ParseInjury(x.Injury), PendingInjury = ParseInjury(x.PendingInjury), InjuryAt = x.InjuryAt, InjurySlopeId = x.InjurySlopeId,
                    ClinicId = x.ClinicId, TreatmentUntil = x.TreatmentUntil,
                    DayRatings = new List<float>(x.DayRatings ?? new List<float>()), LastRatedDay = x.LastRatedDay,
                };
                // Skill points (format 26); an older save puts each visitor in the middle of their level's band.
                visitor.SetSkillPoints(x.SkillPoints >= 0 ? x.SkillPoints : VisitorSkills.MiddleOf(visitor.Skill));
                visitor.PreviousPosition = visitor.Position;
                visitor.Thoughts.Restore(RestoreThoughts(x.Thoughts));
                RestoreTally(visitor.Tally, x.Tally); // format 28; an older save has an empty tally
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

            foreach (var r in income.BySalesPoint ?? new List<StructureIncomeSnapshot>())
            {
                Income.RestoreSalesPoint(Ref(r.Kind, r.Id), r.Today, r.Season);
            }

            Income.LockersToday = income.LockersToday;
            Income.LockersSeason = income.LockersSeason;
            foreach (var r in income.ByLockerRoom ?? new List<StructureIncomeSnapshot>())
            {
                Income.RestoreLockerRoom(Ref(r.Kind, r.Id), r.Today, r.Season);
            }

            Income.FoodAndDrinkToday = income.FoodAndDrinkToday;
            Income.FoodAndDrinkSeason = income.FoodAndDrinkSeason;
            foreach (var r in income.ByVenue ?? new List<StructureIncomeSnapshot>())
            {
                Income.RestoreVenue(Ref(r.Kind, r.Id), r.Today, r.Season, r.Guests);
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
            RestoreAmenities(v.Amenities);
            RestoreReviews(v.Reviews);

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

        // --- ratings and reviews (format 28, game-play-guest-reviews) ------------------------------------------------

        private static List<TallySnapshot> CaptureTally(VisitTally tally)
        {
            var list = new List<TallySnapshot>();
            foreach (var topic in ReviewTopics.All)
            {
                var e = tally[topic];
                if (e.Count > 0 || e.PosSum != 0f || e.NegSum != 0f)
                {
                    list.Add(new TallySnapshot
                    {
                        Topic = topic.ToString(), PosSum = e.PosSum, NegSum = e.NegSum, Count = e.Count, PlaceKind = e.PlaceKind.ToString(),
                        PlaceId = e.PlaceId, PlaceAbs = e.PlaceAbs,
                    });
                }
            }

            return list;
        }

        private static void RestoreTally(VisitTally tally, List<TallySnapshot> snapshots)
        {
            tally.Clear();
            foreach (var t in snapshots ?? new List<TallySnapshot>())
            {
                if (Enum.TryParse<ReviewTopic>(t.Topic, out var topic))
                {
                    tally.Restore(topic, new TallyEntry
                    {
                        PosSum = t.PosSum, NegSum = t.NegSum, Count = (ushort)Math.Max(0, Math.Min(ushort.MaxValue, t.Count)),
                        PlaceKind = Parse(t.PlaceKind, ThoughtSubjectKind.None), PlaceId = t.PlaceId, PlaceAbs = t.PlaceAbs,
                    });
                }
            }
        }

        private List<ReviewSnapshot> CaptureReviews()
        {
            var list = new List<ReviewSnapshot>();
            foreach (var r in Reviews.Items)
            {
                list.Add(new ReviewSnapshot
                {
                    WriterName = r.WriterName, Skill = r.Skill.ToString(), Budget = r.Budget.ToString(), Kind = r.Kind.ToString(), Days = r.Days,
                    Stars = r.Stars, Rating = r.Rating, Text = r.Text, HasTopic = r.HasTopic, Topic = r.Topic.ToString(),
                    PlaceKind = r.PlaceKind.ToString(), PlaceId = r.PlaceId, PlaceName = r.PlaceName, Time = r.Time,
                });
            }

            return list;
        }

        /// <summary>Puts the reviews back in write order; an older save (null) has none.</summary>
        private void RestoreReviews(List<ReviewSnapshot> snapshots)
        {
            var reviews = new List<Mogul.Simulation.Visitors.Reviews.Review>();
            foreach (var r in snapshots ?? new List<ReviewSnapshot>())
            {
                reviews.Add(new Mogul.Simulation.Visitors.Reviews.Review
                {
                    WriterName = r.WriterName ?? "", Skill = Parse(r.Skill, VisitorSkill.Intermediate),
                    Budget = Parse(r.Budget, Mogul.Simulation.Economy.ResortValue.VisitorBudget.Standard), Kind = Parse(r.Kind, VisitorKind.StayGuest),
                    Days = r.Days, Stars = Math.Max(1, Math.Min(5, r.Stars)), Rating = r.Rating, Text = r.Text ?? "", HasTopic = r.HasTopic,
                    Topic = Parse(r.Topic, ReviewTopic.LiftsAndQueues), PlaceKind = Parse(r.PlaceKind, ThoughtSubjectKind.None), PlaceId = r.PlaceId,
                    PlaceName = r.PlaceName ?? "", Time = r.Time,
                });
            }

            Reviews.Restore(reviews);
        }

        private static T Parse<T>(string text, T fallback) where T : struct => Enum.TryParse<T>(text, out var value) ? value : fallback;

        private static float2 P(Vec2 v) => v == null ? float2.zero : new float2(v.X, v.Y);
    }
}

namespace Mogul.Simulation.Visitors
{
    /// <summary>Saving the amenity state (game-play-guest-amenities task 2.2).</summary>
    public sealed partial class VisitorSystem
    {
        private static Mogul.Simulation.Structures.StructureRef Ref(string kind, int id) =>
            new Mogul.Simulation.Structures.StructureRef(
                System.Enum.TryParse<Mogul.Simulation.Structures.StructureKind>(kind, out var k) ? k : Mogul.Simulation.Structures.StructureKind.Lift, id);

        private Saving.AmenityVisitsSnapshot CaptureAmenities()
        {
            var s = new Saving.AmenityVisitsSnapshot
            {
                PassDay = _passDay, ToiletDay = _toiletDay, LockerPrice = LockerPricing.Price,
                PassCounts = new Saving.PassCountsSnapshot
                {
                    Day = PassCounts.Day, SeasonYear = PassCounts.SeasonYear,
                    Today = new System.Collections.Generic.SortedDictionary<string, int>(
                        new System.Collections.Generic.Dictionary<string, int>(PassCounts.TodayById), System.StringComparer.Ordinal),
                    Season = new System.Collections.Generic.SortedDictionary<string, int>(
                        new System.Collections.Generic.Dictionary<string, int>(PassCounts.SeasonById), System.StringComparer.Ordinal),
                },
                SeasonPasses = new Saving.SeasonPassesSnapshot
                {
                    SeasonYear = SeasonPassState.SeasonYear, SaleDay = SeasonPassState.SaleDay, Sold = SeasonPassState.Sold,
                    PriceTaler = SeasonPassState.PriceTaler,
                },
            };
            foreach (var pair in _passLines)
            {
                s.PassLines.Add(new Saving.AmenityLineSnapshot
                {
                    Kind = pair.Key.Kind.ToString(), Id = pair.Key.Id, Credit = pair.Value.Credit, Visitors = pair.Value.Visitors.ToArray(),
                });
            }

            var keys = new System.Collections.Generic.SortedSet<Mogul.Simulation.Structures.StructureRef>(_passFigures.Keys);
            keys.UnionWith(_passWarnedDay.Keys);
            foreach (var key in keys)
            {
                _passFigures.TryGetValue(key, out var f);
                s.PassFigures.Add(new Saving.PassFiguresSnapshot
                {
                    Kind = key.Kind.ToString(), Id = key.Id, ServedToday = f?.ServedToday ?? 0, GaveUpToday = f?.GaveUpToday ?? 0,
                    WaitSecondsToday = f?.WaitSecondsToday ?? 0, ServedSeason = f?.ServedSeason ?? 0, TalerSeason = f?.TalerSeason ?? 0,
                    WarnedDay = _passWarnedDay.TryGetValue(key, out var warned) ? warned : -1,
                });
            }

            foreach (var pair in _toiletLines)
            {
                s.ToiletLines.Add(new Saving.AmenityLineSnapshot { Kind = pair.Key.Kind.ToString(), Id = pair.Key.Id, Visitors = pair.Value.ToArray() });
            }

            foreach (var pair in _toiletVisitsToday)
            {
                s.ToiletVisits.Add(new Saving.RetailCountSnapshot { Id = pair.Key, Count = pair.Value });
            }

            return s;
        }

        /// <summary>Puts the amenity state back; an older save (null) has no lines, no figures and the default locker price.</summary>
        private void RestoreAmenities(Saving.AmenityVisitsSnapshot s)
        {
            ResetPasses();
            ResetComfort();
            ResetLockers();
            if (s == null)
            {
                return;
            }

            _passDay = s.PassDay;
            _toiletDay = s.ToiletDay;
            LockerPricing.Price = s.LockerPrice;
            if (s.PassCounts != null)
            {
                PassCounts.Restore(s.PassCounts.Day, s.PassCounts.SeasonYear, s.PassCounts.Today, s.PassCounts.Season);
            }

            if (s.SeasonPasses != null)
            {
                SeasonPassState = new SeasonPasses
                {
                    SeasonYear = s.SeasonPasses.SeasonYear, SaleDay = s.SeasonPasses.SaleDay, Sold = s.SeasonPasses.Sold,
                    PriceTaler = s.SeasonPasses.PriceTaler,
                };
            }

            foreach (var l in s.PassLines ?? new System.Collections.Generic.List<Saving.AmenityLineSnapshot>())
            {
                var line = new PassLine { Credit = l.Credit };
                line.Visitors.AddRange(l.Visitors ?? System.Array.Empty<int>());
                _passLines[Ref(l.Kind, l.Id)] = line;
            }

            foreach (var f in s.PassFigures ?? new System.Collections.Generic.List<Saving.PassFiguresSnapshot>())
            {
                var key = Ref(f.Kind, f.Id);
                _passFigures[key] = new PassSalesFigures
                {
                    ServedToday = f.ServedToday, GaveUpToday = f.GaveUpToday, WaitSecondsToday = f.WaitSecondsToday,
                    ServedSeason = f.ServedSeason, TalerSeason = f.TalerSeason,
                };
                if (f.WarnedDay >= 0)
                {
                    _passWarnedDay[key] = f.WarnedDay;
                }
            }

            foreach (var l in s.ToiletLines ?? new System.Collections.Generic.List<Saving.AmenityLineSnapshot>())
            {
                _toiletLines[Ref(l.Kind, l.Id)] = new System.Collections.Generic.List<int>(l.Visitors ?? System.Array.Empty<int>());
            }

            foreach (var c in s.ToiletVisits ?? new System.Collections.Generic.List<Saving.RetailCountSnapshot>())
            {
                _toiletVisitsToday[c.Id] = c.Count;
            }
        }
    }
}
