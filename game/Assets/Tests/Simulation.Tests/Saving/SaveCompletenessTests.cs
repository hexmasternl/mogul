using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// "Everything must be saved" as a failing test (game-save-game task 1.3, design §2). The objects that hold a
    /// game's changing state are walked by reflection; every instance field must either be mapped by
    /// <c>GameSession.Capture</c> (listed here with where it goes) or carry <see cref="NotSavedAttribute"/> with a
    /// reason. Whoever adds state to one of these objects gets a failure until they decide.
    /// </summary>
    public sealed class SaveCompletenessTests
    {
        /// <summary>The objects whose fields are checked one by one.</summary>
        private static readonly Type[] Holders =
        {
            typeof(GameSession),
            typeof(LiftRegistry),
            typeof(TowLift),
            typeof(ChairLift),
            typeof(DetachableLift),
            typeof(Mogul.Simulation.Lifts.Gondola.GondolaLift),
            typeof(Mogul.Simulation.Lifts.CableCar.CableCar),
            typeof(Mogul.Simulation.Lifts.CableCar.CableCarState),
            typeof(ApartmentRegistry),
            typeof(ServiceBuildingRegistry),
            typeof(SkiGardenRegistry),
            typeof(SkiSchoolRegistry),
            typeof(Mogul.Simulation.Services.Retail.RetailRegistry),
            typeof(Mogul.Simulation.Accommodation.Lodging.LodgingRegistry),
            typeof(Mogul.Simulation.Visitors.ParkingLotRegistry),
            typeof(Mogul.Simulation.Visitors.VisitorSystem),
            typeof(FixedStepClock),
            typeof(Mogul.Simulation.Time.GameCalendar),
            typeof(Mogul.Simulation.Economy.Ledger),
            typeof(Mogul.Simulation.Economy.RunningCosts),
            typeof(Mogul.Simulation.Economy.PassPrices),
            typeof(Mogul.Simulation.Maintenance.MaintenanceSystem),
            typeof(Mogul.Simulation.Maintenance.MaintenanceState),
            typeof(Mogul.Simulation.Maintenance.LiftCondition),
            typeof(Mogul.Simulation.Maintenance.InspectionSystem),
            typeof(Mogul.Simulation.Maintenance.LiftCertificate),
            typeof(Mogul.Simulation.Maintenance.Mechanic),
            typeof(Mogul.Simulation.Economy.ResortValue.ResortValueService),
            typeof(Mogul.Simulation.Economy.ResortValue.Reputation),
            typeof(Mogul.Simulation.Research.ResearchSystem),
            typeof(Mogul.Simulation.Economy.ResortValue.EarlyLeaveRule),
            typeof(Mogul.Simulation.Milestones.MilestoneSystem),
            typeof(Mogul.Simulation.Achievements.AchievementSystem),
            typeof(Mogul.Simulation.Achievements.AchievementCounters),
            typeof(Mogul.Simulation.Economy.Banking.Bank),
            typeof(Mogul.Simulation.Economy.Banking.Loan),
            typeof(Mogul.Simulation.Economy.Banking.CollateralRegister),
            typeof(Mogul.Simulation.Grooming.GroomingSystem),
            typeof(Mogul.Simulation.Rescue.RescueSystem),
            typeof(Mogul.Simulation.Rescue.RescueState),
            typeof(Mogul.Simulation.Rescue.Patroller),
            typeof(Mogul.Simulation.Grooming.SlopeGrooming),
            typeof(Mogul.Simulation.Grooming.GroomingLeg),
            typeof(Mogul.Simulation.Slopes.SlopeZone),
        };

        /// <summary>Saved fields and where they go (or what they are rebuilt from) in the snapshot.</summary>
        private static readonly Dictionary<string, string> Mapped = new Dictionary<string, string>
        {
            ["GameSession._removedTrees"] = "Cover.RemovedTrees",
            ["GameSession._removedRocks"] = "Cover.RemovedRocks",
            ["GameSession._flattens"] = "Terrain.Flattens",
            ["GameSession._baseBlocks"] = "Terrain.Blocks (as differences from the base map)",
            ["GameSession.Field"] = "Terrain.Blocks over the base map",
            ["GameSession.Cover"] = "the base map (MapRef) plus Cover",
            ["GameSession.TowTerrain"] = "rebuilt from the field and cover",
            ["GameSession.Trees"] = "rebuilt from the base map's cover",
            ["GameSession.Apartments"] = "Apartments",
            ["GameSession.ServiceBuildings"] = "ServiceBuildings",
            ["GameSession.SkiGardens"] = "SkiGardens",
            ["GameSession.SkiSchools"] = "SkiSchools (with each school's instructors)",
            ["GameSession.Retail"] = "Retail (format 18)",
            ["GameSession.Amenities"] = "Amenities (format 27)",
            ["GameSession.Lodging"] = "Lodging (format 21)",
            ["GameSession.BuildDates"] = "BuildDates (format 8)",
            ["GameSession.Hotels"] = "Hotels (format 8)",
            ["GameSession.SlopeNetwork"] = "SlopeZones and Slopes (format 9)",
            ["GameSession.Venues"] = "Venues (format 8)",
            ["GameSession.AccommodationOptions"] = "AccommodationOptions (format 8)",
            ["GameSession.Lifts"] = "TowLifts, ChairLifts, DetachableLifts, GondolaLifts, CableCars",
            ["GameSession.Clock"] = "Clock",
            ["GameSession.Calendar"] = "Calendar",
            ["GameSession.Resort"] = "Resort",
            ["GameSession.Ledger"] = "Economy.BalanceTaler",
            ["GameSession.RunningCosts"] = "Finance.RunningCostRemainders and Economy.SecondsIntoHour",
            ["GameSession.Finance"] = "Finance (format 24: period totals, structure totals, closing balances, monthly results and history, rides today)",
            ["GameSession._statistics"] = "Statistics (format 38: today so far, day entries, weeks and season totals of earlier season years)",
            ["GameSession.BuildValues"] = "Demolition.BuildValues (format 39, game-play-demolish-move-structures)",
            ["GameSession._closingSlopes"] = "Demolition.ClosingSlopes (format 39)",
            ["Ledger.BalanceTaler"] = "Economy.BalanceTaler",
            ["RunningCosts._parts"] = "Finance.RunningCostRemainders (format 24; older saves: Economy.AccruedRunningCostTaler as one resort-wide part)",
            ["RunningCosts.SecondsIntoHour"] = "Economy.SecondsIntoHour",
            ["GameSession.PassPrices"] = "Economy.PassPrices",
            ["PassPrices._prices"] = "Economy.PassPrices (by pass id)",
            ["PassPrices._percents"] = "Economy.PricePeriodPercents (format 33, game-play-lift-pass-types-periods)",
            ["VisitorSystem.PassCounts"] = "Visitors.Amenities.PassCounts (format 33)",
            ["VisitorSystem.SeasonPassState"] = "Visitors.Amenities.SeasonPasses (format 33)",
            ["LiftRegistry._towLifts"] = "TowLifts",
            ["LiftRegistry._chairLifts"] = "ChairLifts",
            ["LiftRegistry._detachableLifts"] = "DetachableLifts",
            ["LiftRegistry._gondolaLifts"] = "GondolaLifts (format 19)",
            ["LiftRegistry._cableCars"] = "CableCars (format 20)",
            ["GameSession.SummitReached"] = "SummitReached (format 20)",
            ["GameSession.LiftUpgrades"] = "LiftUpgrades (format 22: fitted upgrade ids and kept names per lift)",
            ["GameSession.LiftWorks"] = "LiftWorks (format 22: kind, upgrade or replace plan, phase and work time per lift)",
            ["GameSession._emptyingLifts"] = "EmptyingLifts (format 41, game-play-lift-opening-hours: the lifts emptying after closing)",
            ["GameSession._closedByPlayer"] = "ClosedLifts (format 44, game-play-close-lift: the lifts closed by the player)",
            ["CableCar._riders"] = "CableCars[].Riders (the riders themselves are the visitors riding it)",
            ["CableCar.Id"] = "CableCars[].Id",
            ["CableCar.Path"] = "rebuilt from the line (type, platforms, towers)",
            ["CableCar.State"] = "CableCars[] (running state, phase, trip, times, speeds, profile, halt)",
            ["CableCar.Occupied"] = "CableCars[].Occupied",
            ["CableCar.Swing"] = "CableCars[].Swing",
            ["CableCar.SwingRate"] = "CableCars[].SwingRate",
            ["CableCar.ArrivedAtTop"] = "set and read within one step",
            ["CableCarState.Running"] = "CableCars[].Running",
            ["CableCarState.Phase"] = "CableCars[].Phase",
            ["CableCarState.Trip"] = "CableCars[].Trip",
            ["CableCarState.TimeInPhase"] = "CableCars[].TimeInPhase",
            ["CableCarState.LineSpeed"] = "CableCars[].LineSpeed",
            ["CableCarState.TripSpeed"] = "CableCars[].TripSpeed",
            ["CableCarState.ProfileStart"] = "CableCars[].ProfileStart",
            ["CableCarState.Progress"] = "CableCars[].Progress",
            ["CableCarState.Speed"] = "CableCars[].Speed",
            ["CableCarState.Halted"] = "CableCars[].Halted",
            ["LiftRegistry._occupied"] = "rebuilt from the tow plans",
            ["LiftRegistry._nextId"] = "NextLiftId",
            ["TowLift._ridden"] = "TowLifts[].Ridden",
            ["TowLift.Id"] = "TowLifts[].Id",
            ["TowLift.Plan"] = "TowLifts[].Plan",
            ["TowLift.Path"] = "rebuilt from the plan",
            ["TowLift.Ring"] = "rebuilt from the plan",
            ["TowLift.State"] = "TowLifts[].Drive",
            ["TowLift.PreviousOffset"] = "TowLifts[].Drive.PreviousOffset",
            ["ChairLift._riders"] = "ChairLifts[].Riders",
            ["ChairLift.Id"] = "ChairLifts[].Id",
            ["ChairLift.Path"] = "rebuilt from the line (type, stations, towers)",
            ["ChairLift.Ring"] = "rebuilt from the line",
            ["ChairLift.State"] = "ChairLifts[].Drive",
            ["ChairLift.PreviousOffset"] = "ChairLifts[].Drive.PreviousOffset",
            ["DetachableLift._riders"] = "DetachableLifts[].Riders",
            ["DetachableLift._wantsCover"] = "DetachableLifts[].WantsCover",
            ["DetachableLift.Id"] = "DetachableLifts[].Id",
            ["DetachableLift.Path"] = "rebuilt from the line (type, stations, towers)",
            ["DetachableLift.Ring"] = "rebuilt from the line",
            ["DetachableLift.State"] = "DetachableLifts[].Drive",
            ["DetachableLift.PreviousOffset"] = "DetachableLifts[].Drive.PreviousOffset",
            ["DetachableLift.CableTravel"] = "DetachableLifts[].CableTravel",
            ["DetachableLift.PreviousCableTravel"] = "DetachableLifts[].PreviousCableTravel",
            ["DetachableLift.HasCovers"] = "DetachableLifts[].HasCovers",
            ["DetachableLift.Track"] = "rebuilt from the line",
            ["GondolaLift._riders"] = "GondolaLifts[].Riders",
            ["GondolaLift.Id"] = "GondolaLifts[].Id",
            ["GondolaLift.Path"] = "rebuilt from the line (type, stations, mid-station, towers)",
            ["GondolaLift.Track"] = "rebuilt from the line",
            ["GondolaLift.Ring"] = "rebuilt from the line",
            ["GondolaLift.Occupied"] = "GondolaLifts[].Occupied",
            ["GondolaLift.State"] = "GondolaLifts[].Drive",
            ["GondolaLift.PreviousOffset"] = "GondolaLifts[].Drive.PreviousOffset",
            ["GondolaLift.CableTravel"] = "GondolaLifts[].CableTravel",
            ["GondolaLift.PreviousCableTravel"] = "GondolaLifts[].PreviousCableTravel",
            ["GondolaLift.CabinColour"] = "GondolaLifts[].CabinColour",
            ["GondolaLift.SwingTheta"] = "GondolaLifts[].SwingTheta",
            ["GondolaLift.SwingOmega"] = "GondolaLifts[].SwingOmega",
            ["ApartmentRegistry._all"] = "Apartments",
            ["ApartmentRegistry._footprints"] = "rebuilt from each apartment's design, centre and yaw",
            ["ApartmentRegistry._nextId"] = "Apartments (ids) and the next id",
            ["ServiceBuildingRegistry._all"] = "ServiceBuildings",
            ["ServiceBuildingRegistry._footprints"] = "rebuilt from each building's design, centre and yaw",
            ["ServiceBuildingRegistry._nextId"] = "Demolition.NextServiceBuildingId (format 39; before: continues after the highest)",
            ["ServiceBuildingRegistry._nextVehicleId"] = "ServiceBuildings[].Vehicles (ids): continues after the highest",
            ["SkiGardenRegistry._all"] = "SkiGardens",
            ["SkiGardenRegistry._footprints"] = "rebuilt from each garden's centre and yaw",
            ["SkiGardenRegistry._nextId"] = "Demolition.NextSkiGardenId (format 39; before: continues after the highest)",
            ["SkiSchoolRegistry._all"] = "SkiSchools",
            ["SkiSchoolRegistry._footprints"] = "rebuilt from each school's centre and yaw",
            ["SkiSchoolRegistry._nextId"] = "Demolition.NextSkiSchoolId (format 39; before: continues after the highest)",
            ["RetailRegistry._all"] = "Retail",
            ["RetailRegistry._footprints"] = "rebuilt from each building's design, centre and yaw",
            ["RetailRegistry._nextId"] = "Demolition.NextRetailId (format 39; before: continues after the highest)",
            ["LodgingRegistry._all"] = "Lodging (format 21)",
            ["LodgingRegistry._footprints"] = "rebuilt from each building's design, centre and yaw",
            ["LodgingRegistry._nextId"] = "Demolition.NextLodgingId (format 39; before: continues after the highest)",
            ["FixedStepClock.Steps"] = "Clock.Steps",
            ["FixedStepClock._accumulated"] = "Clock.Accumulated",
            ["FixedStepClock.StepSeconds"] = "Clock.StepSeconds",
            ["FixedStepClock._step"] = "rebuilt from StepSeconds",
            ["GameCalendar.GameSeconds"] = "Calendar.GameSeconds",
            ["GameCalendar.RemainderTenths"] = "Calendar.RemainderTenths (format 29)",
            ["GameSession._inspections"] = "Inspections (format 23: certificates, bookings, findings, history, breakdown times, incident state, reminder year) and Random.Streams[lift-inspections]",
            ["InspectionSystem._certificates"] = "Inspections.Certificates",
            ["InspectionSystem._byId"] = "rebuilt from Inspections.Certificates",
            ["InspectionSystem.Stream"] = "Random.Streams[lift-inspections]",
            ["InspectionSystem.ReminderYear"] = "Inspections.ReminderYear",
            ["LiftCertificate.LiftId"] = "Inspections.Certificates[].LiftId",
            ["LiftCertificate.State"] = "Inspections.Certificates[].State",
            ["LiftCertificate.ExpiresAt"] = "Inspections.Certificates[].ExpiresAt",
            ["LiftCertificate.BuiltAt"] = "Inspections.Certificates[].BuiltAt",
            ["LiftCertificate.HasBooking"] = "Inspections.Certificates[].HasBooking",
            ["LiftCertificate.BookedKind"] = "Inspections.Certificates[].BookedKind",
            ["LiftCertificate.BookedAt"] = "Inspections.Certificates[].BookedAt",
            ["LiftCertificate.Findings"] = "Inspections.Certificates[].Findings",
            ["LiftCertificate.Work"] = "Inspections.Certificates[].Work",
            ["LiftCertificate.WorkDone"] = "Inspections.Certificates[].WorkDone",
            ["LiftCertificate.History"] = "Inspections.Certificates[].History",
            ["LiftCertificate.BreakdownTimes"] = "Inspections.Certificates[].BreakdownTimes",
            ["LiftCertificate.BreakdownStartedAt"] = "Inspections.Certificates[].BreakdownStartedAt",
            ["LiftCertificate.IncidentChecked"] = "Inspections.Certificates[].IncidentChecked",
            ["LiftCertificate.IncidentRaised"] = "Inspections.Certificates[].IncidentRaised",
            ["GameSession._maintenance"] = "LiftConditions, Mechanics, Maintenance and Random.Streams[lift-breakdowns]",
            ["MaintenanceSystem.State"] = "the same",
            ["MaintenanceState._conditions"] = "LiftConditions (lifts without one are rebuilt at 100%)",
            ["MaintenanceState._byId"] = "rebuilt from LiftConditions",
            ["MaintenanceState._mechanics"] = "Mechanics",
            ["MaintenanceState.BreakdownStream"] = "Random.Streams[lift-breakdowns]",
            ["MaintenanceState.SecondsIntoMinute"] = "Maintenance.SecondsIntoMinute",
            ["MaintenanceState.NoMechanicsWarned"] = "Maintenance.NoMechanicsWarned",
            ["MaintenanceState.NextMechanicId"] = "Maintenance.NextMechanicId",
            ["MaintenanceState.LastWageDay"] = "Maintenance.LastWageDay",
            ["MaintenanceState.Minutes"] = "Maintenance.Minutes",
            ["LiftCondition.LiftId"] = "LiftConditions[].LiftId",
            ["LiftCondition.Percent"] = "LiftConditions[].Percent",
            ["LiftCondition.Status"] = "LiftConditions[].Status",
            ["LiftCondition.ClaimedBy"] = "LiftConditions[].ClaimedBy",
            ["LiftCondition.LastServicedAt"] = "LiftConditions[].LastServicedAt (format 8)",
            ["Mechanic.Id"] = "Mechanics[].Id",
            ["Mechanic.GarageId"] = "Mechanics[].GarageId",
            ["Mechanic.SnowmobileVehicleId"] = "Mechanics[].SnowmobileVehicleId",
            ["Mechanic.Activity"] = "Mechanics[].Activity",
            ["Mechanic.ClaimedLiftId"] = "Mechanics[].ClaimedLiftId",
            ["Mechanic.Job"] = "Mechanics[].Job",
            ["Mechanic.Position"] = "Mechanics[].Position",
            ["Mechanic.Heading"] = "Mechanics[].Heading",
            ["Mechanic.RouteStart"] = "Mechanics[].RouteStart",
            ["Mechanic.Target"] = "Mechanics[].Target",
            ["Mechanic.RemainingSeconds"] = "Mechanics[].RemainingSeconds",
            ["GameSession._resortValue"] = "ResortValue (reputation, ring, low-appeal counters; the value is recomputed)",
            ["ResortValueService._reputation"] = "ResortValue.Reputation and ResortValue.ReputationHistory",
            ["ResortValueService._earlyLeave"] = "ResortValue.LowAppealNights",
            ["ResortValueService._ratingSum"] = "ResortValue.RatingSum (format 28, game-play-guest-reviews)",
            ["ResortValueService._ratedVisitors"] = "ResortValue.RatedVisitors (format 28)",
            ["VisitorSystem.Reviews"] = "Visitors.Reviews (format 28, game-play-guest-reviews)",
            ["Reputation.Value"] = "ResortValue.Reputation",
            ["Reputation._ring"] = "ResortValue.ReputationHistory (oldest first)",
            ["Reputation._count"] = "the length of ResortValue.ReputationHistory",
            ["Reputation._next"] = "rebuilt from ResortValue.ReputationHistory",
            ["EarlyLeaveRule._lowNights"] = "ResortValue.LowAppealNights",
            ["GameSession.ParkingLots"] = "ParkingLots (format 10)",
            ["VisitorSystem.TurnedAwayToday"] = "Visitors.TurnedAwayToday (format 36, game-play-main-road-cars)",
            ["VisitorSystem.TurnedAwayDay"] = "Visitors.TurnedAwayDay (format 36)",
            ["ParkingLotRegistry._connected"] = "rebuilt from the roads on load (UpdateLotConnections)",
            ["GameSession.Visitors"] = "Visitors and Random.Streams[visitor-generator, visitor-agents] (format 10)",
            ["ParkingLotRegistry._all"] = "ParkingLots",
            ["ParkingLotRegistry._footprints"] = "rebuilt from each lot's centre and yaw",
            ["ParkingLotRegistry._nextId"] = "Demolition.NextParkingLotId (format 39; before: continues after the highest)",
            ["VisitorSystem._generatorRandom"] = "Random.Streams[visitor-generator]",
            ["VisitorSystem._agentRandom"] = "Random.Streams[visitor-agents]",
            ["VisitorSystem._injuryRandom"] = "Random.Streams[visitor-injuries] (format 46, game-play-ski-patrol-rescue)",
            ["VisitorSystem.MinorInjuriesToday"] = "Visitors.MinorInjuriesToday (format 46)",
            ["VisitorSystem.ModerateInjuriesToday"] = "Visitors.ModerateInjuriesToday (format 46)",
            ["GameSession._rescue"] = "Rescue (format 46, game-play-ski-patrol-rescue)",
            ["RescueSystem.State"] = "Rescue",
            ["RescueState.Patrollers"] = "Rescue.Patrollers",
            ["RescueState.Rescues"] = "Rescue.Rescues",
            ["RescueState.Pending"] = "Rescue.Pending",
            ["RescueState.Clinics"] = "Rescue.Clinics",
            ["RescueState.NextPatrollerId"] = "Rescue.NextPatrollerId",
            ["RescueState.NextRescueId"] = "Rescue.NextRescueId",
            ["RescueState.LastWageDay"] = "Rescue.LastWageDay",
            ["RescueState.StatsDay"] = "Rescue.StatsDay",
            ["RescueState.RescuesToday"] = "Rescue.RescuesToday",
            ["RescueState.ResponseSecondsToday"] = "Rescue.ResponseSecondsToday",
            ["Patroller.Id"] = "Rescue.Patrollers[].Id",
            ["Patroller.StationId"] = "Rescue.Patrollers[].StationId",
            ["Patroller.Spot"] = "Rescue.Patrollers[].Spot",
            ["Patroller.Home"] = "rebuilt from the station and spot",
            ["Patroller.HomeHeading"] = "rebuilt from the station and spot",
            ["Patroller.Activity"] = "Rescue.Patrollers[].Activity",
            ["Patroller.RescueId"] = "Rescue.Patrollers[].RescueId",
            ["Patroller.PatientVisitorId"] = "Rescue.Patrollers[].PatientVisitorId",
            ["Patroller.DestinationId"] = "Rescue.Patrollers[].DestinationId",
            ["Patroller.Position"] = "Rescue.Patrollers[].Position",
            ["Patroller.Heading"] = "Rescue.Patrollers[].Heading",
            ["Patroller.RouteStart"] = "Rescue.Patrollers[].RouteStart",
            ["Patroller.Target"] = "Rescue.Patrollers[].Target",
            ["Patroller.RemainingSeconds"] = "Rescue.Patrollers[].RemainingSeconds",
            ["VisitorSystem._nextNotificationId"] = "Visitors.NextNotificationId",
            ["VisitorSystem.Registry"] = "Visitors.Groups and Visitors.Visitors",
            ["VisitorSystem.Prices"] = "Visitors.Prices",
            ["VisitorSystem.Refusals"] = "Visitors.Refusals",
            ["VisitorSystem.Income"] = "Visitors.Income",
            ["VisitorSystem._rentalLines"] = "Visitors.Retail.Lines (format 18)",
            ["VisitorSystem._passLines"] = "Visitors.Amenities.PassLines (format 27)",
            ["VisitorSystem._passFigures"] = "Visitors.Amenities.PassFigures",
            ["VisitorSystem._passWarnedDay"] = "Visitors.Amenities.PassFigures (WarnedDay)",
            ["VisitorSystem._passDay"] = "Visitors.Amenities.PassDay",
            ["VisitorSystem._toiletLines"] = "Visitors.Amenities.ToiletLines",
            ["VisitorSystem._toiletVisitsToday"] = "Visitors.Amenities.ToiletVisits",
            ["VisitorSystem._toiletDay"] = "Visitors.Amenities.ToiletDay",
            ["VisitorSystem.LockerPricing"] = "Visitors.Amenities.LockerPrice",
            ["VisitorSystem.RentalPricing"] = "Visitors.Retail.RentalPrice",
            ["VisitorSystem._servedToday"] = "Visitors.Retail.ServedToday",
            ["VisitorSystem._salesToday"] = "Visitors.Retail.ServedToday[].Sales",
            ["VisitorSystem._servedDay"] = "Visitors.Retail.ServedDay",
            ["VisitorSystem.RentalWarning"] = "Visitors.Retail.WarningRecords, WarnedDay, WarnedPrice",
            ["VisitorSystem._sessions"] = "Visitors.Lessons.Sessions (format 26, game-play-ski-school-lessons)",
            ["VisitorSystem._lessonFigures"] = "Visitors.Lessons.Figures",
            ["VisitorSystem._lessonDay"] = "Visitors.Lessons.Day",
            ["VisitorSystem.LessonPrices"] = "Visitors.Lessons.Prices",
            ["VisitorSystem.LessonWarnings"] = "Visitors.Lessons.WarningRecords, PriceWarnedDay, FullWarnedDay",
            ["VisitorSystem.Stuck"] ="Visitors.Stuck (counts; notifications are not restored)",
            ["VisitorSystem.Queues"] = "Visitors.Queues",
            ["VisitorSystem.MotionSeconds"] = "Visitors.MotionSeconds (format 13, game-play-real-time-motion)",
            ["VisitorSystem.QueueStats"] = "Visitors.QueueStats (format 14, game-play-lift-queues)",
            ["GameSession.Research"] = "Research (format 15, game-play-research-panel)",
            ["GameSession.PlayArea"] = "Progression.RevealedAreas (format 16, game-play-area-unlocks)",
            ["GameSession.DailySkiers"] = "Progression.BestDailySkiers and TodaySkiers (format 16)",
            ["GameSession._unlocks"] = "Progression.NotifiedAreas and NextNotificationId (format 16)",
            ["ResearchSystem.Catalogue"] = "the game's research catalogue (data, the same in every game)",
            ["ResearchSystem.StartSet"] = "the research tree's start set (data, the same in every game)",
            ["ResearchSystem.Effects"] = "rebuilt from Research.Invented (game-research-tree design §6)",
            ["ResearchSystem.Budget"] = "Research.Budget",
            ["ResearchSystem._on"] = "Research.On (format 30, game-play-research-parallel-projects)",
            ["ResearchSystem._points"] = "Research.Points",
            ["ResearchSystem.UnassignedPoints"] = "Research.Unassigned",
            ["ResearchSystem._invented"] = "Research.Invented",
            ["ResearchSystem.PausedForMoney"] = "Research.PausedForMoney",
            ["ResearchSystem._spentMonthKey"] = "Research.SpentMonthKey",
            ["ResearchSystem.SpentMonthTalerRaw"] = "Research.SpentMonthTaler",
            ["ResearchSystem._spentSeasonKey"] = "Research.SpentSeasonKey",
            ["ResearchSystem.SpentSeasonTalerRaw"] = "Research.SpentSeasonTaler",
            ["ResearchSystem.NextNotificationId"] = "Research.NextNotificationId",
            ["ResearchSystem.NotificationTime"] = "set from the calendar before each use",
            ["VisitorSystem.StuckToday"] = "Visitors.StuckToday",
            ["VisitorSystem.StatsDay"] = "Visitors.StatsDay",
            ["VisitorSystem.Opening"] = "Visitors.Opening (format 11)",
            ["VisitorSystem.OpenToPublic"] = "Visitors.OpenToPublic (format 12, game-play-open-to-public)",
            ["VisitorSystem.LastGeneratedDay"] = "Visitors.LastGeneratedDay (format 12)",
            ["GameSession.Weather"] = "Weather.Seed (format 17, game-play-weather)",
            ["GameSession.SnowDepths"] = "Weather.TopCm and Weather.ValleyCm (format 17)",
            ["GameSession._milestones"] = "Milestones (format 31, game-play-milestones)",
            ["GameSession._achievements"] = "Achievements (format 48, game-play-achievements; the unlocks live in the player profile)",
            ["GameSession.AchievementCounters"] = "Achievements.SeasonBreakdowns, LoansRepaid and Rescues (format 48)",
            ["AchievementSystem.Enabled"] = "Achievements.Enabled (format 48)",
            ["GameSession.Setup"] = "Setup: mode, difficulty levels and numbers, scenario state (format 49, game-play-new-game-setup)",
            ["Ledger.Unlimited"] = "Setup.Mode: set from the Sandbox mode at creation and on load (game-play-new-game-setup 5.1)",
            ["Bank.Disabled"] = "Setup.Mode: set from the Sandbox mode at creation and on load (game-play-new-game-setup 5.3)",
            ["GameSession.Scenario"] = "Setup.Scenario: the scenario check is rebuilt from the saved scenario state and the catalogue",
            ["GameSession.ScenarioEntry"] = "Setup.Scenario.Id: read from the scenario catalogue",
            ["AchievementCounters.SeasonBreakdowns"] = "Achievements.SeasonBreakdowns (format 48)",
            ["AchievementCounters.LoansRepaid"] = "Achievements.LoansRepaid (format 48)",
            ["AchievementCounters.Rescues"] = "Achievements.Rescues (format 48)",
            ["GameSession._grooming"] = "Grooming (format 32, game-play-piste-grooming)",
            ["GroomingSystem._slopes"] = "Grooming.Slopes",
            ["GroomingSystem._kinds"] = "Grooming.Groomers",
            ["GroomingSystem.CurrentRun"] = "Grooming.Run",
            ["GroomingSystem._drivers"] = "Grooming.Run.Drivers (game-play-mechanic-pool)",
            ["GroomingSystem.GroomersLastNight"] = "Grooming.GroomersLastNight (game-play-mechanic-pool)",
            ["GroomingSystem.DriversLastNight"] = "Grooming.DriversLastNight (game-play-mechanic-pool)",
            ["GroomingSystem._pendingReport"] = "Grooming.Run.Candidates (format 45, game-ui-grooming-run-report)",
            ["GroomingSystem._lastRunReport"] = "Grooming.LastRunReport (format 45, game-ui-grooming-run-report)",
            ["GroomingSystem._notifiedFailures"] = "Grooming.NotifiedFailures (format 45, game-ui-grooming-run-report)",
            ["SlopeGrooming.SlopeId"] = "Grooming.Slopes[].SlopeId",
            ["SlopeGrooming.BuiltOnDay"] = "Grooming.Slopes[].BuiltOnDay",
            ["SlopeGrooming.GroomingOn"] = "Grooming.Slopes[].GroomingOn",
            ["SlopeGrooming.LastGroomedDay"] = "Grooming.Slopes[].LastGroomedDay",
            ["SlopeGrooming.EverGroomed"] = "Grooming.Slopes[].EverGroomed",
            ["SlopeGrooming.GroomedAtSeconds"] = "Grooming.Slopes[].GroomedAtSeconds",
            ["SlopeGrooming.LastNightResult"] = "Grooming.Slopes[].LastNightResult (format 42, game-play-grooming-order)",
            ["GroomingLeg.SlopeId"] = "Grooming.Run.Routes[].Legs[].SlopeId",
            ["GroomingLeg.DepartSeconds"] = "Grooming.Run.Routes[].Legs[].Depart",
            ["GroomingLeg.From"] = "Grooming.Run.Routes[].Legs[].From",
            ["GroomingLeg.ArriveSeconds"] = "Grooming.Run.Routes[].Legs[].Arrive",
            ["GroomingLeg.GroomEndSeconds"] = "Grooming.Run.Routes[].Legs[].End",
            ["GroomingLeg.Start"] = "Grooming.Run.Routes[].Legs[].Start",
            ["GroomingLeg.End"] = "Grooming.Run.Routes[].Legs[].Finish",
            ["GroomingLeg.Lane"] = "Grooming.Run.Routes[].Legs[].Lane (format 42, game-play-grooming-order)",
            ["GroomingLeg.LaneCount"] = "Grooming.Run.Routes[].Legs[].LaneCount (format 42, game-play-grooming-order)",
            ["SlopeZone.Id"] = "SlopeZones[].Id (format 9)",
            ["SlopeZone.Centre"] = "SlopeZones[].Centre (format 9)",
            ["SlopeZone.Diameter"] = "SlopeZones[].Diameter (format 9)",
            ["SlopeZone._exitLifts"] = "rebuilt from the lifts by ConnectSlopeZones after loading",
            ["SlopeZone._entranceLifts"] = "rebuilt from the lifts by ConnectSlopeZones after loading",
            ["SlopeZone.HostSlopeId"] = "SlopeZones[].HostSlopeId (format 43, game-play-slope-merging)",
            ["SlopeZone.HostDistance"] = "SlopeZones[].HostDistance (format 43, game-play-slope-merging)",
            ["MilestoneSystem._states"] = "Milestones.States",
            ["GameSession.Bank"] = "Bank (format 34, game-play-bank-loans)",
            ["Bank._loans"] = "Bank.Loans",
            ["Bank.Collateral"] = "Bank.LandTaler and Bank.Collateral",
            ["Bank.NextLoanId"] = "Bank.NextLoanId",
            ["Bank.NegativeDays"] = "Bank.NegativeDays",
            ["Bank.WarningDaysLeft"] = "Bank.WarningDaysLeft",
            ["Bank.CompleteMonths"] = "Bank.CompleteMonths",
            ["Bank.RaisedWarnings"] = "Bank.RaisedWarnings",
            ["Bank.NextNotificationId"] = "Bank.NextNotificationId",
            ["Loan.Id"] = "Bank.Loans[].Id",
            ["Loan.Kind"] = "Bank.Loans[].Kind",
            ["Loan.AmountTaler"] = "Bank.Loans[].AmountTaler",
            ["Loan.RateBp"] = "Bank.Loans[].RateBp",
            ["Loan.PaymentsTotal"] = "Bank.Loans[].PaymentsTotal",
            ["Loan.PaymentsLeft"] = "Bank.Loans[].PaymentsLeft",
            ["Loan.MonthlyPaymentTaler"] = "Bank.Loans[].MonthlyPaymentTaler",
            ["Loan.RemainingTaler"] = "Bank.Loans[].RemainingTaler",
            ["Loan.Taken"] = "Bank.Loans[].Taken",
            ["CollateralRegister._structures"] = "Bank.Collateral",
            ["CollateralRegister.LandTaler"] = "Bank.LandTaler",
            ["MilestoneSystem.NextNotificationId"] = "Milestones.NextNotificationId",
            ["VisitorSystem.DailyVisitors"] = "Milestones.LastDayVisitors and Milestones.TodayVisitors (format 31)",
        };

        [Test]
        public void EveryFieldOfTheGameState_IsSavedOrMarkedNotSaved()
        {
            var unaccounted = new List<string>();
            foreach (var type in Holders)
            {
                foreach (var field in InstanceFields(type))
                {
                    var key = type.Name + "." + MemberName(field);
                    if (Mapped.ContainsKey(key) || IsMarkedNotSaved(type, field))
                    {
                        continue;
                    }

                    unaccounted.Add(key + " (" + field.FieldType.Name + ")");
                }
            }

            Assert.IsEmpty(unaccounted,
                "State that a save would silently drop. Map it in GameSession.Capture and list it in this test, or mark it [NotSaved(\"reason\")]:\n  "
                + string.Join("\n  ", unaccounted));
        }

        [Test]
        public void TheMappedList_HasNoStaleEntries()
        {
            var present = new HashSet<string>(Holders.SelectMany(t => InstanceFields(t).Select(f => t.Name + "." + MemberName(f))));
            var stale = Mapped.Keys.Where(k => !present.Contains(k)).ToList();
            Assert.IsEmpty(stale, "listed as saved but no longer a field: " + string.Join(", ", stale));
        }

        [Test]
        public void EveryNotSavedMark_GivesAReason()
        {
            foreach (var type in Holders)
            {
                foreach (var member in type.GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var mark = member.GetCustomAttribute<NotSavedAttribute>();
                    if (mark != null)
                    {
                        Assert.IsFalse(string.IsNullOrWhiteSpace(mark.Reason), type.Name + "." + member.Name);
                    }
                }
            }
        }

        [Test]
        public void TheWalk_FindsTheKnownState()
        {
            // Guards the test itself: if reflection found nothing, the completeness check would pass vacuously.
            var keys = new HashSet<string>(InstanceFields(typeof(GameSession)).Select(MemberName));
            CollectionAssert.IsSubsetOf(new[] { "_removedTrees", "Lifts", "Clock", "Resort", "Ledger" }, keys);
        }

        private static IEnumerable<FieldInfo> InstanceFields(Type type) =>
            type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(f => !typeof(Delegate).IsAssignableFrom(f.FieldType)); // event listeners are the scene's, not the game's

        /// <summary>The field's name, or the property's for an auto-property backing field.</summary>
        private static string MemberName(FieldInfo field)
        {
            var name = field.Name;
            if (name.StartsWith("<", StringComparison.Ordinal))
            {
                var end = name.IndexOf('>');
                if (end > 1)
                {
                    return name.Substring(1, end - 1);
                }
            }

            return name;
        }

        private static bool IsMarkedNotSaved(Type type, FieldInfo field)
        {
            if (field.GetCustomAttribute<NotSavedAttribute>() != null)
            {
                return true;
            }

            var property = type.GetProperty(MemberName(field), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            return property?.GetCustomAttribute<NotSavedAttribute>() != null;
        }
    }
}
