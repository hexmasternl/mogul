using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// Format versions and migrations (game-save-game task 2.3, design §10). Every format version ships a fixture
    /// <c>Fixtures/vN.mgl</c> written by that version; each must still load. Files under <c>Fixtures/Refused/</c> are
    /// saves the game must turn away (damaged, newer, another map).
    /// </summary>
    public sealed class SaveMigrationTests
    {
        public static string FixturesFolder => Path.Combine(UnityEngine.Application.dataPath, "Tests", "Simulation.Tests", "Saving", "Fixtures");

        public static string RefusedFolder => Path.Combine(FixturesFolder, "Refused");

        public const string FixtureMapId = "test-slope";

        [Test]
        public void TheCurrentVersion_IsEighteen_AndHasSeventeenMigrations()
        {
            Assert.AreEqual(49, SaveFormat.Current);
            Assert.AreEqual(SaveFormat.Current - 1, Migrations.Count, "one migration step per version after the first");
        }

        [Test]
        public void TheVersion1Fixture_Loads()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(FixturesFolder, "v1.mgl")));
            Assert.AreEqual(1, header.FormatVersion);
            Assert.AreEqual("Alpenrose", header.Name);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual("Alpenrose", session.Resort.Name);
            Assert.AreEqual(1, session.Lifts.TowLifts.Count);
            Assert.AreEqual(1, session.Lifts.ChairLifts.Count);
            Assert.AreEqual(1, session.Lifts.DetachableLifts.Count);
            Assert.AreEqual(1, session.Apartments.Count);
            Assert.AreEqual(0, session.ServiceBuildings.Count, "version 1 had no service buildings");
            Assert.AreEqual(987_654, session.BalanceTaler);
            Assert.AreEqual(new System.DateTime(2026, 11, 1, 8, 0, 0), session.Calendar.LocalDateTime, "a save from before the calendar resumes on 1 November, 08:00");
        }

        [Test]
        public void EveryVersionFixture_Loads_AndRestores()
        {
            var files = Directory.GetFiles(FixturesFolder, "*.mgl", SearchOption.TopDirectoryOnly);
            Assert.That(files.Select(Path.GetFileName), Has.Member("v1.mgl"));
            Assert.AreEqual(SaveFormat.Current, files.Length, "one fixture per format version (v1.mgl … vN.mgl)");
            foreach (var file in files)
            {
                var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
                Assert.AreEqual(FixtureMapId, snapshot.Map.Id, file);
                Assert.DoesNotThrow(() => GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover()), file);
                Assert.LessOrEqual(header.FormatVersion, SaveFormat.Current, file);
            }
        }

        [Test]
        public void AVersion99File_IsRefused_NamingTheGameVersionThatWroteIt()
        {
            var e = Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(File.ReadAllBytes(Path.Combine(RefusedFolder, "newer-v99.mgl"))));
            Assert.AreEqual(SaveReadIssue.NewerVersion, e.Issue);
            StringAssert.Contains("9.9.0", e.Message);
        }

        [Test]
        public void TheDamagedFixture_IsDamaged()
        {
            var e = Assert.Throws<SaveFormatException>(() => SaveFormat.Decode(File.ReadAllBytes(Path.Combine(RefusedFolder, "damaged.mgl"))));
            Assert.AreEqual(SaveReadIssue.Damaged, e.Issue);
        }

        [Test]
        public void TheWrongMapFixture_NamesAnotherMap()
        {
            var (_, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(RefusedFolder, "wrong-map.mgl")));
            Assert.AreNotEqual(FixtureMapId, snapshot.Map.Id);
        }

        [Test]
        public void Migrations_RunInOrder_FromTheFileVersion()
        {
            var body = JObject.Parse("{\"a\":1}");
            Assert.AreSame(body, Migrations.Run(body, SaveFormat.Current), "a current file needs no step");
        }

        /// <summary>
        /// Writes the fixtures. Run by hand (it is explicit) only when a new format version is added: earlier fixtures
        /// must never be rewritten, as they are what older games wrote.
        /// </summary>
        [Test, Explicit("Writes fixture files; run by hand when adding a format version")]
        public void WriteFixtures()
        {
            Directory.CreateDirectory(RefusedFolder);
            var session = SaveTestWorld.RichWithSkiSchool(out _, out _);
            var mechanic = new Mogul.Simulation.Maintenance.HireMechanicCommand(session.ServiceBuildings.All[0].Id).Execute(session); // format 6: maintenance
            Assert.IsNotNull(mechanic);
            session.Maintenance.SetCondition(session.Lifts.TowLifts[0].Id, 70.0);
            session.Maintenance.FindWorkForIdleMechanics();
            for (var night = 0; night < 3; night++)
            {
                session.ResortValue.Night(); // format 7: reputation, its ring and the low-appeal counters
            }

            // format 8: a hotel with an option, a venue and a slowed detachable lift (the builds record their dates)
            var hotel = session.AddHotel(Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.IdOf(
                Mogul.Simulation.Accommodation.Hotels.HotelSize.Small, Mogul.Simulation.Accommodation.Hotels.HotelVariant.Regular), 18);
            new Mogul.Simulation.Accommodation.Options.EnableOptionCommand(
                new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Hotel, hotel.Id),
                Mogul.Simulation.Accommodation.Options.AccommodationOption.Sauna).Execute(session);
            session.AddVenue("venue.bar.village-pub");
            new Mogul.Simulation.Lifts.Detachable.SetLiftSpeedCommand(session.Lifts.DetachableLifts[0].Id, 3.5f).Execute(session);
            // format 9: two slopes sharing a start zone at the T-bar's top, one ending at its queue
            Mogul.Tests.Slopes.SlopeSaveTests.AddTwoSlopes(session);
            // format 10: a placed hotel with a price, a parking lot, a stay group and a day group
            Mogul.Tests.Visitors.VisitorSaveTests.AddVisitors(session);
            // format 11: one step opens the resort in November (a ski loop and a hotel), with the day's arrivals
            // format 12: the player opens the resort to the public (game-play-open-to-public)
            session.SetOpenToPublic(true);
            session.Step();
            // format 13: riders on a T-bar carrier and the visitors' motion clock (game-play-real-time-motion)
            var world = session.VisitorWorld;
            var tBar = session.Lifts.TowLifts[0];
            foreach (var v in System.Linq.Enumerable.ToList(session.Visitors.Registry.All))
            {
                if (v.State == Mogul.Simulation.Visitors.VisitorState.Expected)
                {
                    continue;
                }

                v.Skill = Mogul.Simulation.Visitors.VisitorSkill.Intermediate;
                session.Visitors.DropAt(world, v.Id, world.Network.LiftBase(tBar.Id), session.Calendar.GameSeconds);
            }

            for (var i = 0; i < 4000 && !System.Linq.Enumerable.Any(session.Visitors.Registry.All, v => v.Carrier >= 0); i++)
            {
                session.Step();
            }

            Assert.IsTrue(System.Linq.Enumerable.Any(session.Visitors.Registry.All, v => v.Carrier >= 0), "a rider on a carrier");
            // format 14: the lifts' wait statistics and the riders' measured waits (game-play-lift-queues)
            Assert.Greater(session.Visitors.QueueStats.Lifts.Count, 0, "wait statistics per lift");
            Assert.Greater(session.Visitors.QueueStats.TodayBoardings, 0, "measured waits");
            // format 15: research (game-play-research-panel): a budget, spending and unassigned points; the Triple chairlift is invented
            session.SetResearchBudget(Mogul.Simulation.Research.ResearchBudget.Low);
            session.Research.OnDayEnded(session.Today, session.Ledger);
            Assert.IsTrue(session.Research.IsInvented(Mogul.Simulation.Research.ResearchCatalogue.TripleChairLiftId));
            Assert.Greater(session.Research.UnassignedPoints, 0, "research points");
            // format 16: progression (game-play-area-unlocks): a day's riders so far, a best day and a sent notification
            session.DailySkiers.RaiseBestTo(120);
            session.DailySkiers.Record(1);
            // format 19: a Gondola 8 with a mid-station, slowed and in the third colour (game-play-gondola-lift)
            var gondola = GondolaSaveTests.AddWithMidStation(session, Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola8Id);
            new Mogul.Simulation.Lifts.Detachable.SetLiftSpeedCommand(gondola.Id, 4.5f).Execute(session);
            gondola.SetCabinColour(2);
            // format 20: a Cable car 80 with one tower, part-way into its first trip (game-play-cable-car)
            CableCarSaveTests.AddCableCar(session, Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar80Id);
            // format 21: a Small guesthouse with a sauna and a price, and stay groups with budgets (game-play-chalets-guesthouses-hostels)
            LodgingSaveTests.AddGuesthouse(session);
            // format 22: Heavy-duty sheaves on the T-bar, and Stronger drive works under way on the chair lift (game-play-lift-upgrades)
            Assert.IsTrue(session.DebugFitUpgrade(tBar.Id, Mogul.Simulation.Lifts.LiftUpgradeCatalogue.HeavyDutySheavesId));
            Assert.IsTrue(session.StartUpgradeWorks(session.Lifts.ChairLifts[0].Id, Mogul.Simulation.Lifts.LiftUpgradeCatalogue.StrongerDriveId));
            // format 23: the T-bar's certificate is withdrawn with a re-inspection booked (game-play-lift-inspections)
            Assert.IsTrue(session.Inspections.WithdrawAndBook(tBar.Id));
            // format 24: a lift-pass booking and a ride on the T-bar, so the finance records are not empty (game-play-finance-panel)
            session.Ledger.Receive(1_000, Mogul.Simulation.Economy.Finance.FinanceCategory.LiftPasses);
            session.Finance.RecordRide(tBar.Id);
            // format 25: a visitor at mood 42 with three thoughts and some spending (game-play-visitor-inspect)
            var moody = System.Linq.Enumerable.First(session.Visitors.Registry.All);
            moody.Mood = 42f;
            moody.SpentStay = 300;
            moody.SpentToday = 120;
            moody.Thoughts.Restore(new Mogul.Simulation.Visitors.Thought[0]);
            moody.Thoughts.Add(new Mogul.Simulation.Visitors.Thought(1_000, Mogul.Simulation.Visitors.ThoughtKind.LongWait, Mogul.Simulation.Visitors.ThoughtSubjectKind.Lift, tBar.Id, 18, false));
            moody.Thoughts.Add(new Mogul.Simulation.Visitors.Thought(2_000, Mogul.Simulation.Visitors.ThoughtKind.GoodRun, Mogul.Simulation.Visitors.ThoughtSubjectKind.Slope, 1, 0, true));
            moody.Thoughts.Add(new Mogul.Simulation.Visitors.Thought(3_000, Mogul.Simulation.Visitors.ThoughtKind.Stuck, Mogul.Simulation.Visitors.ThoughtSubjectKind.StuckPlace, 77, 0, false));
            // format 26: a visitor with 33 skill points who refused lesson prices, and an Adult group price of Tl 60 (game-play-ski-school-lessons)
            moody.SetSkillPoints(33);
            moody.Lesson = Mogul.Simulation.Visitors.LessonType.AdultGroup;
            moody.LessonsRefused = true;
            session.Visitors.LessonPrices[Mogul.Simulation.Visitors.LessonType.AdultGroup] = 60;
            // format 27: a visitor at comfort 60 with a pass for today, and a locker price of Tl 7 (game-play-guest-amenities)
            moody.Comfort = 60f;
            session.Visitors.LockerPricing.Price = 7;
            // format 28: a visitor with day ratings 70 and 55 and a Pistes tally, a pending day rating and one guest review (game-play-guest-reviews)
            moody.DayRatings.AddRange(new[] { 70f, 55f });
            moody.LastRatedDay = 3;
            moody.Tally.Add(Mogul.Simulation.Visitors.ThoughtKind.GoodRun, 4f, Mogul.Simulation.Visitors.ThoughtSubjectKind.Slope, 1);
            session.ResortValue.RecordDayRating(62.5);
            session.Visitors.Reviews.Add(new Mogul.Simulation.Visitors.Reviews.Review
            {
                WriterName = "Lena K.", Skill = Mogul.Simulation.Visitors.VisitorSkill.Intermediate, Kind = Mogul.Simulation.Visitors.VisitorKind.StayGuest,
                Days = 4, Stars = 2, Rating = 34, Text = "Waited ages at T-bar, twice. Not coming back.", HasTopic = true,
                Topic = Mogul.Simulation.Visitors.ReviewTopic.LiftsAndQueues, PlaceKind = Mogul.Simulation.Visitors.ThoughtSubjectKind.Lift,
                PlaceId = tBar.Id, PlaceName = "T-bar", Time = 5_000,
            });
            // format 29: the calendar carries half a game second (game-play-game-speeds)
            session.Calendar.Set(session.Calendar.GameSeconds, 5);
            // format 30: two switched-on research projects that share the unassigned points (game-play-research-parallel-projects)
            Assert.IsTrue(session.Research.SetOn("research.hospitality.mountain-huts", true));
            Assert.IsTrue(session.Research.SetOn("research.operations.lift-maintenance", true));
            session.Research.Distribute(0);
            // format 31: a claimed and an unclaimed milestone and a day of visitors so far (game-play-milestones)
            session.Milestones.DebugComplete(Mogul.Simulation.Milestones.MilestoneCatalogue.FirstLiftId);
            session.Milestones.DebugComplete(Mogul.Simulation.Milestones.MilestoneCatalogue.FirstSlopeId);
            Assert.IsTrue(session.Milestones.Claim(Mogul.Simulation.Milestones.MilestoneCatalogue.FirstSlopeId));
            session.Visitors.DailyVisitors.Record(1);
            // format 32: the second slope switched off and last groomed a day earlier, and a winch groomer (game-play-piste-grooming)
            session.SetSlopeGrooming(session.SlopeNetwork.Slopes[1].Id, false);
            session.Grooming.Of(session.SlopeNetwork.Slopes[1].Id).LastGroomedDay -= 1;
            // format 33: peak at 115 % and a season pass at Tl 480 (game-play-lift-pass-types-periods)
            session.PassPrices.SetPercent(Mogul.Simulation.Economy.PricePeriod.Peak, 115);
            session.PassPrices.Set(Mogul.Simulation.Economy.PassPrices.SeasonId, 480);
            // format 34: a voluntary loan and three days below zero with the first warning raised (game-play-bank-loans)
            Assert.IsTrue(session.Bank.TakeLoan(100_000, 2).IsOk);
            session.Bank.NegativeDays = 3;
            session.Bank.RaisedWarnings = Mogul.Simulation.Economy.Banking.BankWarnings.FirstNegativeDay;
            var snapshot = session.Capture();
            // format 33: this season's sale of 30 passes, its count and one holder among the visitors
            snapshot.Visitors.Amenities ??= new AmenityVisitsSnapshot();
            snapshot.Visitors.Amenities.SeasonPasses = new SeasonPassesSnapshot { SeasonYear = 2026, SaleDay = 0, Sold = 30, PriceTaler = 480 };
            snapshot.Visitors.Amenities.PassCounts ??= new PassCountsSnapshot();
            snapshot.Visitors.Amenities.PassCounts.SeasonYear = 2026;
            snapshot.Visitors.Amenities.PassCounts.Season[Mogul.Simulation.Economy.PassPrices.SeasonId] = 30;
            if (snapshot.Visitors.Visitors.Count > 0)
            {
                snapshot.Visitors.Visitors[0].IsSeasonHolder = true;
            }

            snapshot.Progression.RevealedAreas = new System.Collections.Generic.List<string> { "foot", "lower-slopes" };
            snapshot.Progression.NotifiedAreas = new System.Collections.Generic.List<string> { "lower-slopes" };
            snapshot.Grooming.Groomers.Add(new GroomerKindSnapshot { GarageId = 1, Index = 1, Kind = "winch" });
            // format 35: a player road, a 45 × 30 m lot, two stops by the valley road and a two-bus line (game-play-parking-roads-shuttle)
            snapshot.Infrastructure ??= new InfrastructureSnapshot();
            snapshot.Infrastructure.Roads.Add(new RoadSnapshot { Id = 2, Points = { new Vec2 { X = 2048f, Y = 100f }, new Vec2 { X = 2100f, Y = 100f } } });
            snapshot.Infrastructure.NextRoadId = 3;
            if (snapshot.ParkingLots.Count > 0)
            {
                snapshot.ParkingLots[0].Size = new Vec2 { X = 45f, Y = 30f };
            }

            snapshot.Infrastructure.Stops.Add(new BusStopSnapshot { Id = 1, Centre = new Vec2 { X = 2054.5f, Y = 40f }, YawDegrees = -90f, RoadPoint = new Vec2 { X = 2048f, Y = 40f } });
            snapshot.Infrastructure.Stops.Add(new BusStopSnapshot { Id = 2, Centre = new Vec2 { X = 2054.5f, Y = 220f }, YawDegrees = -90f, RoadPoint = new Vec2 { X = 2048f, Y = 220f } });
            snapshot.Infrastructure.NextStopId = 3;
            var shuttleLine = new ShuttleLineSnapshot { Id = 1, Stops = { 1, 2 }, PassengersToday = 12 };
            shuttleLine.Buses.Add(new BusSnapshot { Along = 0f });
            shuttleLine.Buses.Add(new BusSnapshot { Along = 180f, StopIndex = 1 });
            snapshot.Infrastructure.Lines.Add(shuttleLine);
            snapshot.Infrastructure.NextLineId = 2;
            // format 36: a blue van driving through from the south end, six visitors turned away today and both parking
            // warnings raised today (game-play-main-road-cars)
            var today = Mogul.Simulation.Visitors.VisitorSystem.DayOf(session.Calendar.GameSeconds);
            snapshot.Infrastructure.Cars.Add(new CarSnapshot { Group = 9_999, Lot = -1, State = 3, Along = 120f, Model = 2, Colour = 4, EntryEnd = 1, ExitEnd = 1 });
            snapshot.Infrastructure.NoLotWarningDay = today;
            snapshot.Infrastructure.FullWarningDay = today;
            snapshot.Visitors.TurnedAwayToday = 6;
            snapshot.Visitors.TurnedAwayDay = today;
            // format 37: the lot is a Parking lot, a Tl 5 fee, three fee drive-ons today at the lot, the "Parking too
            // expensive" warning raised today and a car turning away at the lot (game-play-parking-lot-upgrade)
            if (snapshot.ParkingLots.Count > 0)
            {
                var lotId = snapshot.ParkingLots[0].Id;
                snapshot.ParkingLots[0].Type = Mogul.Simulation.Visitors.ParkingLotTypes.Small.Id;
                snapshot.Infrastructure.LotFeeDriveOns.Add(new LotFeeDriveOnsSnapshot { Lot = lotId, Count = 3 });
                snapshot.Infrastructure.Cars.Add(new CarSnapshot { Group = 9_998, Lot = lotId, State = 4, Along = 4f, Model = 1, Colour = 2, EntryEnd = 0, ExitEnd = 0 });
            }

            snapshot.Infrastructure.ParkingFeeTaler = 5;
            snapshot.Infrastructure.FeeDriveOnsDay = today;
            snapshot.Infrastructure.FeeDriveOns = 3;
            snapshot.Infrastructure.TooExpensiveWarningDay = today;
            // format 38: statistics history with two closed days, a lift and a slope figure and a complaint (game-play-statistics-panel)
            var stats = new Mogul.Simulation.Statistics.ResortStatistics(session.Calendar.LocalDateTime.Date.AddDays(-2));
            stats.RecordArrival(true, 2);
            stats.RecordRide(1);
            stats.RecordBoarding(1, 1_200.0);
            stats.RecordRun(1);
            stats.OnNight(session.Calendar.LocalDateTime.Date.AddDays(-2), 55.0, 48.5);
            stats.Complain(Mogul.Simulation.Statistics.ComplaintKind.LiftStopped, Mogul.Simulation.Statistics.StatPlace.Lift(1), 3);
            stats.OnNight(session.Calendar.LocalDateTime.Date.AddDays(-1), 55.5, 48.5);
            stats.RecordArrival(false, 0);
            snapshot.Statistics = StatisticsSaving.Capture(stats);
            // format 39: the build values, a freed hotel id and a slope emptying for demolition (game-play-demolish-move-structures)
            Assert.IsNotNull(snapshot.Demolition);
            snapshot.Demolition.NextHotelId += 1;
            if (session.SlopeNetwork.Slopes.Count > 0)
            {
                snapshot.Demolition.ClosingSlopes.Add(session.SlopeNetwork.Slopes[0].Id);
            }

            // format 40: a turned venue with a floor height, its income and guests today, a visitor at a party with the
            // slope they left, and a day group's venue decision (game-play-food-drink-catalogue-expansion)
            Assert.IsNotEmpty(snapshot.Venues);
            snapshot.Venues[0].YawDegrees = 90f;
            snapshot.Venues[0].FloorHeight = 1_234.5f;
            snapshot.Visitors.Income.FoodAndDrinkToday = 36;
            snapshot.Visitors.Income.FoodAndDrinkSeason = 180;
            snapshot.Visitors.Income.ByVenue.Add(new StructureIncomeSnapshot { Kind = "Venue", Id = snapshot.Venues[0].Id, Today = 36, Season = 180, Guests = 2 });
            Assert.IsNotEmpty(snapshot.Visitors.Visitors);
            snapshot.Visitors.Visitors[0].VenueStop = 3;
            snapshot.Visitors.Visitors[0].VenueVisitsToday = 1;
            snapshot.Visitors.Visitors[0].StopSlopeId = 1;
            snapshot.Visitors.Visitors[0].LunchDay = 12;
            Assert.IsNotEmpty(snapshot.Visitors.Groups);
            snapshot.Visitors.Groups[0].VenueStopDay = 12;
            // format 41: a lift emptying after closing (game-play-lift-opening-hours)
            snapshot.EmptyingLifts = new System.Collections.Generic.List<int> { session.Lifts.TowLifts[0].Id };
            // format 42: a slope skipped last night for lack of time and one groomed (game-play-grooming-order)
            snapshot.Grooming.Slopes[0].LastNightResult = "NoTimeLeft";
            if (snapshot.Grooming.Slopes.Count > 1)
            {
                snapshot.Grooming.Slopes[1].LastNightResult = "Groomed";
            }

            // format 43: the second slope's end zone is a junction zone 40 m along the first slope's run (game-play-slope-merging)
            if (snapshot.Slopes.Count > 1)
            {
                var end = snapshot.SlopeZones.Find(z => z.Id == snapshot.Slopes[1].EndZoneId);
                if (end != null && end.Id != snapshot.Slopes[0].EndZoneId && end.Id != snapshot.Slopes[0].StartZoneId)
                {
                    end.HostSlopeId = snapshot.Slopes[0].Id;
                    end.HostDistance = 40f;
                }
            }

            // format 44: a lift closed by the player (game-play-close-lift)
            snapshot.ClosedLifts = new System.Collections.Generic.List<int> { session.Lifts.ChairLifts[0].Id };

            // format 45: the last grooming run report and a notified first failure (game-ui-grooming-run-report)
            snapshot.Grooming.LastRunReport = new System.Collections.Generic.List<GroomingRunReportEntrySnapshot>
            {
                new GroomingRunReportEntrySnapshot { SlopeId = snapshot.Grooming.Slopes[0].SlopeId, Result = "NoTimeLeft" },
            };
            snapshot.Grooming.NotifiedFailures.Add(new NotifiedFailureSnapshot { SlopeId = snapshot.Grooming.Slopes[0].SlopeId, Reason = "NoTimeLeft" });

            // format 46: a pending rescue penalty, today's rescue statistics and injury counts (game-play-ski-patrol-rescue)
            snapshot.Rescue = new RescueSnapshot { RescuesToday = 1, ResponseSecondsToday = 600, StatsDay = 0, NextRescueId = 2 };
            snapshot.Rescue.Pending.Add(new PendingRescueSnapshot { Minutes = 25 });
            snapshot.Visitors.MinorInjuriesToday = 1;

            // format 47: a hotel with its layout and rotation (game-play-hotel-build-tool)
            var savedHotel = snapshot.Hotels[0];
            savedHotel.Shape = "Angled";
            savedHotel.LeftSections = 1;
            savedHotel.RightSections = 2;
            savedHotel.Rooms = 54;
            savedHotel.YawDegrees = 45f;

            // format 48: the game's achievement state (game-play-achievements): an ineligible game with counts
            snapshot.Achievements = new AchievementsSnapshot { Enabled = false, SeasonBreakdowns = 2, LoansRepaid = 1, Rescues = 7 };

            // format 49: the game setup (game-play-new-game-setup): a Custom Career game
            snapshot.Setup = SetupSnapshot.Capture(new Mogul.Simulation.Setup.GameSetup(Mogul.Simulation.Setup.GameMode.Career,
                new Mogul.Simulation.Setup.DifficultyValues(Mogul.Simulation.Setup.DifficultyPreset.Custom,
                    new[]
                    {
                        Mogul.Simulation.Setup.DifficultyLevel.Easy, Mogul.Simulation.Setup.DifficultyLevel.Normal, Mogul.Simulation.Setup.DifficultyLevel.Normal,
                        Mogul.Simulation.Setup.DifficultyLevel.Hard, Mogul.Simulation.Setup.DifficultyLevel.Hard,
                    },
                    1.5, 1.0, 1.0, new Mogul.Simulation.Weather.WeatherHarshness(0.85f, 1f, 1.2f), 1.5)));

            SaveTestWorld.AddPresentation(snapshot);
            var header = SaveTestWorld.Header(session);

            var current = Path.Combine(FixturesFolder, $"v{SaveFormat.Current}.mgl");
            if (!File.Exists(current))
            {
                File.WriteAllBytes(current, SaveFormat.Encode(header, snapshot, SaveFormat.Deflate));
            }

            var damaged = SaveFormat.Encode(header, snapshot, SaveFormat.Deflate);
            damaged[damaged.Length - 40] ^= 0x5a;
            File.WriteAllBytes(Path.Combine(RefusedFolder, "damaged.mgl"), damaged);

            var otherMap = SaveFormat.FromJson(SaveFormat.ToJson(snapshot));
            otherMap.Map = new MapRef { Id = "another-mountain", HeightsCrc = 0x0badf00d };
            File.WriteAllBytes(Path.Combine(RefusedFolder, "wrong-map.mgl"), SaveFormat.Encode(header, otherMap, SaveFormat.Deflate));

            File.WriteAllBytes(Path.Combine(RefusedFolder, "newer-v99.mgl"), NewerFile(header));
        }

        /// <summary>A file as a future Mogul 9.9.0 might write it: format version 99, a body this version cannot know.</summary>
        private static byte[] NewerFile(SaveHeader header)
        {
            var future = new SaveHeader
            {
                Name = header.Name, Slug = header.Slug, GameVersion = "9.9.0", SavedAtUtc = header.SavedAtUtc,
                GameTime = header.GameTime, MapId = header.MapId, Codec = SaveFormat.Deflate,
            };
            var file = SaveFormat.Encode(future, new SaveSnapshot(), SaveFormat.Deflate);
            var bytes = new MemoryStream();
            bytes.Write(file, 0, 4);
            bytes.Write(System.BitConverter.GetBytes((ushort)99), 0, 2);
            bytes.Write(file, 6, file.Length - 6);
            return bytes.ToArray();
        }
    }
}
