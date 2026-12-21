using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Saving and restoring (game-save-game design §1, §4). <see cref="Capture"/> copies the state into a
    /// <see cref="SaveSnapshot"/>; <see cref="RestoreFrom"/> rebuilds it through the normal build paths, so presenters
    /// draw a loaded game from the usual events. The base map's heights are kept only for the 64 × 64 blocks an edit
    /// touched (copied before the first change), so the terrain is saved as differences without a second map in memory.
    /// </summary>
    public sealed partial class GameSession
    {
        private readonly Dictionary<int, float[]> _baseBlocks = new Dictionary<int, float[]>();

        /// <summary>A copy of the state as plain data. Snow, the camera view and the map reference are Presentation's to fill.</summary>
        public SaveSnapshot Capture()
        {
            var s = new SaveSnapshot
            {
                Resort = new ResortSnapshot { Name = Resort.Name, Slug = Resort.Slug },
                Clock = new ClockSnapshot { Steps = Clock.Steps, StepSeconds = Clock.StepSeconds, Accumulated = Clock.Accumulated },
                Calendar = new CalendarSnapshot { GameSeconds = Calendar.GameSeconds, RemainderTenths = Calendar.RemainderTenths },
                Economy = new EconomySnapshot
                {
                    BalanceTaler = BalanceTaler,
                    PassPrices = new SortedDictionary<string, int>(PassPrices.ToDictionary(), StringComparer.Ordinal),
                    PricePeriodPercents = new SortedDictionary<string, int>(PassPrices.PercentsToDictionary(), StringComparer.Ordinal),
                    AccruedRunningCostTaler = RunningCosts.AccruedTaler,
                    SecondsIntoHour = RunningCosts.SecondsIntoHour,
                },
                NextLiftId = Lifts.NextId,
            };

            foreach (var lift in Lifts.TowLifts)
            {
                s.TowLifts.Add(new TowLiftSnapshot
                {
                    Id = lift.Id,
                    Plan = SavePlan(lift.Plan),
                    Drive = SaveDrive(lift.State, lift.PreviousOffset),
                    Ridden = PackBits(lift.CarrierCount, lift.IsRidden),
                });
            }

            foreach (var lift in Lifts.ChairLifts)
            {
                s.ChairLifts.Add(new ChairLiftSnapshot
                {
                    Id = lift.Id,
                    TypeId = lift.Path.Line.TypeId,
                    BaseGround = V(lift.Path.Line.BaseGround),
                    TopGround = V(lift.Path.Line.TopGround),
                    Towers = lift.Path.Line.Towers.Select(SaveTower).ToList(),
                    Drive = SaveDrive(lift.State, lift.PreviousOffset),
                    Riders = lift.RiderBytes.ToArray(),
                });
            }

            foreach (var lift in Lifts.DetachableLifts)
            {
                s.DetachableLifts.Add(new DetachableLiftSnapshot
                {
                    Id = lift.Id,
                    TypeId = lift.Line.TypeId,
                    BaseGround = V(lift.Line.BaseGround),
                    TopGround = V(lift.Line.TopGround),
                    Towers = lift.Line.Towers.Select(SaveTower).ToList(),
                    Drive = SaveDrive(lift.State, lift.PreviousOffset),
                    CableTravel = lift.CableTravel,
                    PreviousCableTravel = lift.PreviousCableTravel,
                    HasCovers = lift.HasCovers,
                    Riders = lift.RiderBytes.ToArray(),
                    WantsCover = PackBits(lift.ChairCount, lift.WantsCover),
                });
            }

            foreach (var lift in Lifts.GondolaLifts)
            {
                s.GondolaLifts.Add(SaveGondola(lift));
            }

            foreach (var car in Lifts.CableCars)
            {
                s.CableCars.Add(SaveCableCar(car));
            }

            s.SummitReached = SummitReached;
            CaptureLiftUpgrades(s);

            foreach (var a in Apartments.All)
            {
                s.Apartments.Add(new ApartmentSnapshot
                {
                    Id = a.Id,
                    DesignId = a.DesignId,
                    Centre = V(a.Centre),
                    YawDegrees = a.YawDegrees,
                    FloorAltitude = a.FloorAltitude,
                    Poles = a.Poles.Select(p => new PoleSnapshot
                    {
                        LocalPosition = V(p.LocalPosition),
                        WorldPosition = V(p.WorldPosition),
                        GroundAltitude = p.GroundAltitude,
                        Length = p.Length,
                        Hidden = p.Hidden,
                    }).ToList(),
                });
            }

            foreach (var l in Lodging.All)
            {
                s.Lodging.Add(new LodgingSnapshot
                {
                    Id = l.Id,
                    DesignId = l.DesignId,
                    Centre = V(l.Centre),
                    YawDegrees = l.YawDegrees,
                    FloorAltitude = l.FloorAltitude,
                    Poles = l.Poles.Select(p => new PoleSnapshot
                    {
                        LocalPosition = V(p.LocalPosition),
                        WorldPosition = V(p.WorldPosition),
                        GroundAltitude = p.GroundAltitude,
                        Length = p.Length,
                        Hidden = p.Hidden,
                    }).ToList(),
                });
            }

            foreach (var b in ServiceBuildings.All)
            {
                s.ServiceBuildings.Add(new ServiceBuildingSnapshot
                {
                    Id = b.Id,
                    DesignId = b.DesignId,
                    Centre = V(b.Centre),
                    YawDegrees = b.YawDegrees,
                    FloorAltitude = b.FloorAltitude,
                    Vehicles = b.Vehicles.Select(v => new ServiceVehicleSnapshot
                    {
                        Id = v.Id, Kind = ServiceVehicles.IdOf(v.Kind), ParkingSpot = v.ParkingSpot,
                    }).ToList(),
                });
            }

            foreach (var r in Retail.All)
            {
                s.Retail.Add(new RetailSnapshot
                {
                    Id = r.Id, DesignId = r.DesignId, Centre = V(r.Centre), YawDegrees = r.YawDegrees, FloorAltitude = r.FloorAltitude,
                });
            }

            foreach (var a in Amenities.All)
            {
                s.Amenities.Add(new AmenitySnapshot
                {
                    Id = a.Id, DesignId = a.DesignId, Centre = V(a.Centre), YawDegrees = a.YawDegrees, FloorAltitude = a.FloorAltitude,
                });
            }

            foreach (var g in SkiGardens.All)
            {
                s.SkiGardens.Add(new SkiGardenSnapshot { Id = g.Id, Centre = V(g.Centre), YawDegrees = g.YawDegrees });
            }

            foreach (var school in SkiSchools.All)
            {
                s.SkiSchools.Add(new SkiSchoolSnapshot
                {
                    Id = school.Id,
                    Centre = V(school.Centre),
                    YawDegrees = school.YawDegrees,
                    FloorAltitude = school.FloorAltitude,
                    Instructors = school.Instructors,
                });
            }

            foreach (var zone in SlopeNetwork.Zones)
            {
                s.SlopeZones.Add(new SlopeZoneSnapshot
                {
                    Id = zone.Id, Centre = V(zone.Centre), Diameter = zone.Diameter, HostSlopeId = zone.HostSlopeId, HostDistance = zone.HostDistance, // host: format 43
                });
            }

            foreach (var slope in SlopeNetwork.Slopes)
            {
                s.Slopes.Add(new SlopeSnapshot
                {
                    Id = slope.Id, StartZoneId = slope.StartZoneId, EndZoneId = slope.EndZoneId,
                    ControlPoints = slope.ControlPoints.Select(V).ToList(), Width = slope.Width, Colour = slope.Colour.ToString(),
                });
            }

            s.Terrain = CaptureTerrain();
            s.Cover = new CoverSnapshot
            {
                RemovedTrees = _removedTrees.OrderBy(i => i).ToArray(),
                RemovedRocks = _removedRocks.OrderBy(i => i).ToArray(),
            };
            CaptureStructures(s);
            CaptureVisitors(s);
            s.Infrastructure = CaptureInfrastructure(); // format 35 (game-play-parking-roads-shuttle)
            s.Research = Research.Capture();
            s.Progression = CaptureProgression();
            s.Milestones = CaptureMilestones(); // format 31 (game-play-milestones)
            s.Achievements = CaptureAchievements(); // format 48 (game-play-achievements)
            s.Setup = SetupSnapshot.Capture(Setup); // format 49 (game-play-new-game-setup)
            s.Grooming = Grooming.Capture(); // format 32 (game-play-piste-grooming)
            s.Weather = new WeatherSnapshot { Seed = Weather.Seed, TopCm = SnowDepths.TopCm, ValleyCm = SnowDepths.ValleyCm };
            Maintenance.CaptureInto(s);
            s.Rescue = Rescue.Capture(); // format 46 (game-play-ski-patrol-rescue)
            Inspections.CaptureInto(s);
            s.Finance = FinanceSaving.Capture(Finance, RunningCosts);
            s.Statistics = StatisticsSaving.Capture(Statistics); // format 38 (game-play-statistics-panel)
            s.Demolition = DemolitionSaving.Capture(this); // format 39 (game-play-demolish-move-structures)
            s.EmptyingLifts = EmptyingLifts.ToList(); // format 41 (game-play-lift-opening-hours)
            s.ClosedLifts = ClosedLifts.ToList(); // format 44 (game-play-close-lift)
            s.Bank = BankSaving.Capture(Bank); // format 34 (game-play-bank-loans)
            s.ResortValue = new ResortValueSnapshot
            {
                Reputation = ResortValue.Reputation.Value,
                ReputationHistory = ResortValue.Reputation.History(),
                LowAppealNights = ResortValue.EarlyLeave.Counters(),
                RatingSum = ResortValue.PendingRatingSum,
                RatedVisitors = ResortValue.PendingRatedVisitors,
            };
            return s;
        }

        /// <summary>A session on a fresh copy of <paramref name="baseField"/>, restored from <paramref name="snapshot"/> (for tests and tools).</summary>
        public static GameSession Restore(SaveSnapshot snapshot, HeightField baseField, MapCover cover,
            Mogul.Simulation.Economy.BalanceParameters balance = null)
        {
            var session = FromMap(baseField.Clone(), cover, balance); // the current balance file, never a saved one (balance-parameters)
            session.RestoreFrom(snapshot);
            return session;
        }

        /// <summary>
        /// Restores <paramref name="snapshot"/> into this new session (its field must still be the base map). Order:
        /// terrain blocks (<see cref="TerrainEdited"/> per block), lifts in id order through the build path
        /// (<see cref="TowLiftBuilt"/>), apartments (<see cref="ApartmentBuilt"/>), service buildings with their vehicles
        /// (<see cref="ServiceBuildingBuilt"/>, without running the placement check again), ski gardens and ski schools with
        /// their instructors (<see cref="SkiGardenBuilt"/>, <see cref="SkiSchoolBuilt"/>), then the rest of the removed cover
        /// (<see cref="TreesCleared"/>, <see cref="RocksCleared"/>), the running state, the clock and the identity.
        /// </summary>
        public void RestoreFrom(SaveSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (Lifts.Count + Apartments.Count + Lodging.Count + ServiceBuildings.Count
                + SkiGardens.Count + SkiSchools.Count + Retail.Count + Amenities.Count + Hotels.Count + Venues.Count + SlopeNetwork.Slopes.Count > 0
                || Clock.Steps > 0)
            {
                throw new InvalidOperationException("A save can only be restored into a new session.");
            }

            // The game's setup before anything else (format 49, game-play-new-game-setup design §6): every system that reads
            // a difficulty value (prices, weather, demand, breakdowns) then runs with the saved one.
            UseSetup(SetupSnapshot.Restore(snapshot.Setup));

            // The play area first, so the camera view applied after the load is not clamped back (game-play-area-unlocks
            // design §9); no unlock notice or level change while the rest is restored.
            Unlocks.Suspended = true;
            Milestones.Suspended = true; // lifts and slopes come back through the build path: no evaluation until the end
            Achievements.Suspended = true; // the same for the achievements (game-play-achievements design §4)
            RestoreProgression(snapshot.Progression);
            RestoreTerrain(snapshot.Terrain);
            RestoreLiftUpgrades(snapshot); // before the lifts, so each is built with its upgrades (design §7)

            var lifts = snapshot.TowLifts.Select(l => (l.Id, Kind: 0, Index: snapshot.TowLifts.IndexOf(l)))
                .Concat(snapshot.ChairLifts.Select(l => (l.Id, Kind: 1, Index: snapshot.ChairLifts.IndexOf(l))))
                .Concat(snapshot.DetachableLifts.Select(l => (l.Id, Kind: 2, Index: snapshot.DetachableLifts.IndexOf(l))))
                .Concat((snapshot.GondolaLifts ?? new List<GondolaLiftSnapshot>()).Select(l => (l.Id, Kind: 3, Index: snapshot.GondolaLifts.IndexOf(l))))
                .Concat((snapshot.CableCars ?? new List<CableCarSnapshot>()).Select(l => (l.Id, Kind: 4, Index: snapshot.CableCars.IndexOf(l))))
                .OrderBy(l => l.Id);
            foreach (var (id, kind, index) in lifts)
            {
                Lifts.NextId = id;
                switch (kind)
                {
                    case 0:
                        RestoreTowLift(snapshot.TowLifts[index]);
                        break;
                    case 1:
                        RestoreChairLift(snapshot.ChairLifts[index]);
                        break;
                    case 2:
                        RestoreDetachableLift(snapshot.DetachableLifts[index]);
                        break;
                    case 4:
                        RestoreCableCar(snapshot.CableCars[index]);
                        break;
                    default:
                        RestoreGondolaLift(snapshot.GondolaLifts[index]);
                        break;
                }
            }

            Lifts.NextId = snapshot.NextLiftId;
            RestoreSummit(snapshot.SummitReached);
            RestoreSlopes(snapshot);

            foreach (var a in snapshot.Apartments.OrderBy(a => a.Id))
            {
                var poles = a.Poles.Select(p => new PoleSpec(F(p.LocalPosition), F(p.WorldPosition), p.GroundAltitude, p.Length, p.Hidden)).ToArray();
                Apartments.NextId = a.Id;
                AddApartment(a.DesignId, F(a.Centre), a.YawDegrees, new ApartmentPlacementResult(PlacementIssue.None, a.FloorAltitude, a.FloorAltitude, poles, Array.Empty<int>()));
            }

            foreach (var b in (snapshot.ServiceBuildings ?? new List<ServiceBuildingSnapshot>()).OrderBy(b => b.Id))
            {
                var vehicles = b.Vehicles.Select(v => new BuiltVehicle(v.Id, ServiceVehicles.Parse(v.Kind), v.ParkingSpot)).ToArray();
                var building = ServiceBuildings.Restore(b.Id, b.DesignId, F(b.Centre), b.YawDegrees, b.FloorAltitude, vehicles);
                ServiceBuildingBuilt?.Invoke(building);
            }

            foreach (var g in (snapshot.SkiGardens ?? new List<SkiGardenSnapshot>()).OrderBy(g => g.Id))
            {
                var garden = SkiGardens.Restore(g.Id, F(g.Centre), g.YawDegrees);
                SkiGardenBuilt?.Invoke(garden);
            }

            foreach (var s in (snapshot.SkiSchools ?? new List<SkiSchoolSnapshot>()).OrderBy(s => s.Id))
            {
                var school = SkiSchools.Restore(s.Id, F(s.Centre), s.YawDegrees, s.FloorAltitude, s.Instructors);
                SkiSchoolBuilt?.Invoke(school);
            }

            foreach (var r in (snapshot.Retail ?? new List<RetailSnapshot>()).OrderBy(r => r.Id))
            {
                var building = Retail.Restore(r.Id, r.DesignId, F(r.Centre), r.YawDegrees, r.FloorAltitude);
                RetailBuilt?.Invoke(building);
            }

            foreach (var a in (snapshot.Amenities ?? new List<AmenitySnapshot>()).OrderBy(a => a.Id))
            {
                var amenity = Amenities.Restore(a.Id, a.DesignId, F(a.Centre), a.YawDegrees, a.FloorAltitude);
                AmenityBuilt?.Invoke(amenity);
            }

            foreach (var l in (snapshot.Lodging ?? new List<LodgingSnapshot>()).OrderBy(l => l.Id))
            {
                if (!Mogul.Simulation.Accommodation.Lodging.LodgingCatalogue.TryGet(l.DesignId, out _))
                {
                    continue;
                }

                var poles = (l.Poles ?? new List<PoleSnapshot>())
                    .Select(p => new PoleSpec(F(p.LocalPosition), F(p.WorldPosition), p.GroundAltitude, p.Length, p.Hidden)).ToArray();
                var lodging = Lodging.Restore(l.Id, l.DesignId, F(l.Centre), l.YawDegrees, l.FloorAltitude, poles);
                RaiseLodgingBuilt(lodging);
            }

            var trees =snapshot.Cover.RemovedTrees.Where(t => _removedTrees.Add(t)).ToArray();
            if (trees.Length > 0)
            {
                TreesCleared?.Invoke(trees);
            }

            var rocks = snapshot.Cover.RemovedRocks.Where(r => _removedRocks.Add(r)).ToArray();
            if (rocks.Length > 0)
            {
                RocksCleared?.Invoke(rocks);
            }

            foreach (var f in snapshot.Terrain.Flattens)
            {
                _flattens.Add(new FlattenOperation(F(f.Centre), f.Side));
            }

            Clock.Restore(snapshot.Clock.Steps, snapshot.Clock.Accumulated);
            var calendar = snapshot.Calendar ?? new CalendarSnapshot();
            Calendar.Set(calendar.GameSeconds, calendar.RemainderTenths);
            var weather = snapshot.Weather ?? new WeatherSnapshot();
            UseWeatherSeed(weather.Seed);
            SnowDepths.Restore(weather.TopCm, weather.ValleyCm);
            BalanceTaler = snapshot.Economy.BalanceTaler;
            PassPrices.Restore(snapshot.Economy.PassPrices);
            PassPrices.RestorePercents(snapshot.Economy.PricePeriodPercents);
            var remainders = FinanceSaving.RemaindersOf(snapshot.Finance);
            if (remainders != null)
            {
                RunningCosts.Restore(remainders, snapshot.Economy.SecondsIntoHour);
            }
            else
            {
                RunningCosts.Restore(snapshot.Economy.AccruedRunningCostTaler, snapshot.Economy.SecondsIntoHour);
            }

            FinanceSaving.Restore(Finance, snapshot.Finance, Calendar.LocalDateTime);
            StatisticsSaving.Restore(Statistics, snapshot.Statistics, Calendar.LocalDateTime); // format 38; older saves: empty history
            RestoreStructures(snapshot);
            RestoreVisitors(snapshot);
            RestoreInfrastructure(snapshot.Infrastructure); // format 35; older saves migrate here
            Research.Restore(snapshot.Research);
            // Every load: a node whose items the save already built counts as invented, so the player can build them again
            // (game-research-tree design §8; game-play-tbar-start-lift design §4 covers gondolas and cable cars built before
            // they were gated). Planned nodes are skipped and no notification is raised.
            Research.GrantBuilt(BuiltItemIds(snapshot, snapshot.Research == null));
            // Then a project whose saved points already reach its (possibly lowered) cost is invented, its extra points held
            // as unassigned points, without notifications (game-research-cost-tiers D4).
            Research.InventReached();

            Maintenance.RestoreFrom(snapshot);
            Rescue.RestoreFrom(snapshot.Rescue); // format 46; older saves: no patrollers, rescues or patients
            Inspections.RestoreFrom(snapshot);
            RestoreLiftWorks(snapshot);
            RestoreEmptyingLifts(snapshot.EmptyingLifts); // format 41; older saves: none emptying
            RestoreClosedLifts(snapshot.ClosedLifts); // format 44; older saves: no lift closed
            var resortValue = snapshot.ResortValue ?? new ResortValueSnapshot();
            ResortValue.Restore(resortValue.Reputation, resortValue.ReputationHistory, resortValue.LowAppealNights);
            ResortValue.RestoreDayRatings(resortValue.RatingSum, resortValue.RatedVisitors); // format 28; none in an older save
            if (!string.IsNullOrEmpty(snapshot.Resort.Name))
            {
                SetResort(new ResortIdentity(snapshot.Resort.Name, snapshot.Resort.Slug));
            }

            Grooming.Restore(snapshot.Grooming); // after the slopes, garages and calendar (format 32; older saves migrate here)
            if (!BankSaving.Restore(Bank, snapshot.Bank, Calendar.LocalDateTime))
            {
                MigrateBank(snapshot); // format 34: an older save gets no loans and collateral from today's price list
            }
            RestoreMilestones(snapshot.Milestones); // after the visitors, which reset the daily visitor count
            RestoreAchievements(snapshot.Achievements); // format 48; an older save is eligible with zero counts
            Milestones.Suspended = false;
            if (snapshot.Milestones?.States == null || snapshot.Milestones.States.Count == 0)
            {
                Milestones.Evaluate(); // a save from before format 31 completes what it already meets (game-play-milestones design §7)
            }

            DemolitionSaving.Restore(this, snapshot.Demolition); // format 39, after every structure list; older saves: none

            Achievements.Suspended = false;
            Achievements.Evaluate(); // once after the restore (without a profile yet, attaching one evaluates instead)

            ApplySandbox(); // a loaded Sandbox game opens everything again (game-play-new-game-setup design §5)
            Scenario?.RestoreReason(); // the saved outcome and goal values stand; a lost game stays paused (game-scenarios)
            Unlocks.Suspended = false;
            Unlocks.Refresh();
            ReopenLostScenario(); // a lost save opens on the lose screen (game-scenarios "Continue a lost scenario")
        }

        /// <summary>
        /// The catalogue ids of every lift and building in <paramref name="snapshot"/>; fitted upgrades only for a save from
        /// before research (<paramref name="withUpgrades"/>), since a covered detachable type does not mean Weather covers was researched.
        /// </summary>
        private static IEnumerable<string> BuiltItemIds(SaveSnapshot snapshot, bool withUpgrades) =>
            (snapshot.TowLifts ?? new List<TowLiftSnapshot>()).Select(l => l.Plan?.TypeId)
                .Concat((snapshot.ChairLifts ?? new List<ChairLiftSnapshot>()).Select(l => l.TypeId))
                .Concat((snapshot.DetachableLifts ?? new List<DetachableLiftSnapshot>()).Select(l => l.TypeId))
                .Concat((snapshot.GondolaLifts ?? new List<GondolaLiftSnapshot>()).Select(l => l.TypeId))
                .Concat((snapshot.CableCars ?? new List<CableCarSnapshot>()).Select(l => l.TypeId))
                .Concat((snapshot.Apartments ?? new List<ApartmentSnapshot>()).Select(a => a.DesignId))
                .Concat((snapshot.Hotels ?? new List<HotelSnapshot>()).Select(h => h.DesignId))
                .Concat((snapshot.Venues ?? new List<VenueSnapshot>()).Select(v => v.DesignId))
                .Concat((snapshot.ServiceBuildings ?? new List<ServiceBuildingSnapshot>()).Select(b => b.DesignId))
                .Concat((snapshot.Retail ?? new List<RetailSnapshot>()).Select(r => r.DesignId))
                .Concat((snapshot.Amenities ?? new List<AmenitySnapshot>()).Select(a => a.DesignId))
                .Concat((snapshot.Lodging ?? new List<LodgingSnapshot>()).Select(l => l.DesignId))
                .Concat(withUpgrades ? UpgradeItemIds(snapshot) : Enumerable.Empty<string>())
                .Where(id => !string.IsNullOrEmpty(id));

        /// <summary>
        /// The lift upgrade ids fitted in <paramref name="snapshot"/>; a detachable with covers counts as having Weather
        /// covers (game-play-lift-upgrades design §6).
        /// </summary>
        private static IEnumerable<string> UpgradeItemIds(SaveSnapshot snapshot) =>
            (snapshot.DetachableLifts ?? new List<DetachableLiftSnapshot>()).Where(l => l.HasCovers)
                .Select(_ => Mogul.Simulation.Lifts.LiftUpgradeCatalogue.WeatherCoversId)
                .Take(1);

        /// <summary>Restores the zones and slopes on the restored ground, connects them to the lifts and raises <see cref="SlopeBuilt"/> per slope.</summary>
        private void RestoreSlopes(SaveSnapshot snapshot)
        {
            foreach (var z in (snapshot.SlopeZones ?? new List<SlopeZoneSnapshot>()).OrderBy(z => z.Id))
            {
                SlopeNetwork.RestoreZone(z.Id, F(z.Centre), z.Diameter, z.HostSlopeId, z.HostDistance);
            }

            var restored = new List<Mogul.Simulation.Slopes.Slope>();
            foreach (var s in (snapshot.Slopes ?? new List<SlopeSnapshot>()).OrderBy(s => s.Id))
            {
                var slope = new Mogul.Simulation.Slopes.Slope(s.Id, s.StartZoneId, s.EndZoneId, s.ControlPoints.Select(F).ToArray(), s.Width, RequireField());
                SlopeNetwork.AddSlope(slope);
                restored.Add(slope);
            }

            ConnectSlopeZones();
            foreach (var slope in restored)
            {
                SlopeBuilt?.Invoke(slope);
            }
        }

        // --- terrain -------------------------------------------------------------------------------------------

        private int BlocksX => Field == null ? 0 : (Field.SizeX + TerrainSnapshot.BlockSize - 1) / TerrainSnapshot.BlockSize;

        private SampleRect BlockRect(int key)
        {
            const int size = TerrainSnapshot.BlockSize;
            var bx = key % BlocksX;
            var by = key / BlocksX;
            var x0 = bx * size;
            var y0 = by * size;
            return new SampleRect(x0, y0, Math.Min(size, Field.SizeX - x0), Math.Min(size, Field.SizeZ - y0));
        }

        /// <summary>Copies the base heights of every block <paramref name="region"/> touches that has not been edited yet.</summary>
        private void RememberBase(SampleRect region)
        {
            const int size = TerrainSnapshot.BlockSize;
            for (var by = region.YMin / size; by <= (region.YMax - 1) / size; by++)
            {
                for (var bx = region.XMin / size; bx <= (region.XMax - 1) / size; bx++)
                {
                    var key = by * BlocksX + bx;
                    if (_baseBlocks.ContainsKey(key))
                    {
                        continue;
                    }

                    var r = BlockRect(key);
                    var copy = new float[r.Width * r.Height];
                    for (var z = 0; z < r.Height; z++)
                    {
                        Array.Copy(Field.Heights, (r.YMin + z) * Field.SizeX + r.XMin, copy, z * r.Width, r.Width);
                    }

                    _baseBlocks.Add(key, copy);
                }
            }
        }

        /// <summary>
        /// Rounds the edited samples of <paramref name="region"/> to whole centimetres from the base map (design §4), so
        /// the saved int16 differences restore the field exactly.
        /// </summary>
        private void RoundToCentimetres(SampleRect region)
        {
            for (var z = region.YMin; z < region.YMax; z++)
            {
                for (var x = region.XMin; x < region.XMax; x++)
                {
                    var b = BaseAt(x, z);
                    var i = z * Field.SizeX + x;
                    Field.Heights[i] = b + (short)math.round((Field.Heights[i] - b) * 100f) * 0.01f;
                }
            }
        }

        private float BaseAt(int x, int z)
        {
            const int size = TerrainSnapshot.BlockSize;
            var key = z / size * BlocksX + x / size;
            if (!_baseBlocks.TryGetValue(key, out var block))
            {
                return Field.Heights[z * Field.SizeX + x];
            }

            var r = BlockRect(key);
            return block[(z - r.YMin) * r.Width + (x - r.XMin)];
        }

        private TerrainSnapshot CaptureTerrain()
        {
            var terrain = new TerrainSnapshot();
            foreach (var key in _baseBlocks.Keys.OrderBy(k => k))
            {
                var r = BlockRect(key);
                var block = _baseBlocks[key];
                var delta = new short[block.Length];
                var any = false;
                for (var z = 0; z < r.Height; z++)
                {
                    for (var x = 0; x < r.Width; x++)
                    {
                        var i = z * r.Width + x;
                        var d = (short)math.round((Field.Heights[(r.YMin + z) * Field.SizeX + r.XMin + x] - block[i]) * 100f);
                        delta[i] = d;
                        any |= d != 0;
                    }
                }

                if (any)
                {
                    terrain.Blocks.Add(new TerrainBlockSnapshot { BX = key % BlocksX, BY = key / BlocksX, DeltaCm = delta });
                }
            }

            foreach (var f in _flattens)
            {
                terrain.Flattens.Add(new FlattenSnapshot { Centre = V(f.Centre), Side = f.Side });
            }

            return terrain;
        }

        private void RestoreTerrain(TerrainSnapshot terrain)
        {
            foreach (var b in terrain.Blocks)
            {
                var key = b.BY * BlocksX + b.BX;
                var r = BlockRect(key);
                if (b.DeltaCm.Length != r.Width * r.Height)
                {
                    throw new InvalidOperationException($"Terrain block {b.BX}, {b.BY} has {b.DeltaCm.Length} samples, expected {r.Width * r.Height}.");
                }

                RememberBase(r);
                var block = _baseBlocks[key];
                for (var z = 0; z < r.Height; z++)
                {
                    for (var x = 0; x < r.Width; x++)
                    {
                        var i = z * r.Width + x;
                        Field.Heights[(r.YMin + z) * Field.SizeX + r.XMin + x] = block[i] + b.DeltaCm[i] * 0.01f;
                    }
                }

                TerrainEdited?.Invoke(r);
            }
        }

        // --- lifts ---------------------------------------------------------------------------------------------

        private void RestoreTowLift(TowLiftSnapshot s)
        {
            var lift = AddTowLift(LoadPlan(s.Plan));
            ApplyDrive(ref lift.State, s.Drive);
            lift.PreviousOffset = s.Drive.PreviousOffset;
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                lift.RestoreRidden(i, Bit(s.Ridden, i));
            }
        }

        private void RestoreChairLift(ChairLiftSnapshot s)
        {
            var line = new ChairLiftLine(s.TypeId, F(s.BaseGround), F(s.TopGround), s.Towers.Select(LoadTower).ToList());
            var lift = Lifts.AddChairLift(ChairCablePath.Build(line, RequireField()),
                ChairLineChecker.Occupied(ChairLineSpec.From(line.Type), line.BaseGround, line.TopGround)); // corridor back in the occupancy
            ApplyDrive(ref lift.State, s.Drive);
            lift.PreviousOffset = s.Drive.PreviousOffset;
            lift.RestoreRiders(s.Riders);
        }

        private void RestoreDetachableLift(DetachableLiftSnapshot s)
        {
            var line = new DetachableLiftLine(s.TypeId, F(s.BaseGround), F(s.TopGround), s.Towers.Select(LoadTower).ToList());
            var lift = Lifts.AddDetachableLift(DetachableCablePath.Build(line, RequireField()),
                ChairLineChecker.Occupied(ChairLineSpec.From(line.Type), line.BaseGround, line.TopGround));
            ApplyDrive(ref lift.State, s.Drive);
            lift.PreviousOffset = s.Drive.PreviousOffset;
            lift.CableTravel = s.CableTravel;
            lift.PreviousCableTravel = s.PreviousCableTravel;
            lift.SetCovers(s.HasCovers); // before the riders: fitting covers changes nobody's wish then
            lift.RestoreRiders(s.Riders, i => Bit(s.WantsCover, i));
        }

        private static CableCarSnapshot SaveCableCar(Mogul.Simulation.Lifts.CableCar.CableCar car)
        {
            var st = car.State;
            return new CableCarSnapshot
            {
                Id = car.Id,
                TypeId = car.Line.TypeId,
                Base = V(car.Line.Base),
                Top = V(car.Line.Top),
                Towers = car.Line.Towers.Select(t => new CableCarTowerSnapshot { Along = t.Along, Height = t.Height }).ToList(),
                Occupied = car.Occupied.Select(R).ToList(),
                Running = st.Running,
                Phase = (int)st.Phase,
                Trip = st.Trip,
                TimeInPhase = st.TimeInPhase,
                LineSpeed = st.LineSpeed,
                TripSpeed = st.TripSpeed,
                ProfileStart = st.ProfileStart,
                Progress = st.Progress,
                Speed = st.Speed,
                Halted = st.Halted,
                Swing = (float[])car.Swing.Clone(),
                SwingRate = (float[])car.SwingRate.Clone(),
                Riders = new[] { car.RidersOn(0), car.RidersOn(1) },
            };
        }

        private void RestoreCableCar(CableCarSnapshot s)
        {
            var line = new Mogul.Simulation.Lifts.CableCar.CableCarLine(s.TypeId, F(s.Base), F(s.Top),
                (s.Towers ?? new List<CableCarTowerSnapshot>()).Select(t => new Mogul.Simulation.Lifts.CableCar.CableCarTower(t.Along, t.Height)).ToList());
            var car = Lifts.AddCableCar(Mogul.Simulation.Lifts.CableCar.CableCarPath.Build(line, TowTerrain),
                (s.Occupied ?? new List<OrientedRectSnapshot>()).Select(R).ToList());
            var st = car.State;
            st.Running = s.Running;
            st.Phase = (Mogul.Simulation.Lifts.CableCar.CableCarPhase)s.Phase;
            st.Trip = s.Trip;
            st.TimeInPhase = s.TimeInPhase;
            st.LineSpeed = s.LineSpeed;
            st.TripSpeed = s.TripSpeed;
            st.ProfileStart = s.ProfileStart;
            st.Progress = s.Progress;
            st.Speed = s.Speed;
            st.Halted = s.Halted;
            for (var c = 0; c < 2; c++)
            {
                car.Swing[c] = s.Swing != null && s.Swing.Length > c ? s.Swing[c] : 0f;
                car.SwingRate[c] = s.SwingRate != null && s.SwingRate.Length > c ? s.SwingRate[c] : 0f;
                car.SetRiders(c, s.Riders != null && s.Riders.Length > c ? s.Riders[c] : 0);
            }
        }

        private static GondolaLiftSnapshot SaveGondola(Mogul.Simulation.Lifts.Gondola.GondolaLift lift)
        {
            var s = new GondolaLiftSnapshot
            {
                Id = lift.Id,
                TypeId = lift.Line.TypeId,
                BaseGround = V(lift.Line.BaseGround),
                TopGround = V(lift.Line.TopGround),
                HasMidStation = lift.HasMidStation,
                MidStationAlong = lift.HasMidStation ? lift.Line.MidStationAlong : 0f,
                Towers = lift.Line.Towers.Select(SaveTower).ToList(),
                Occupied = lift.Occupied.Select(R).ToList(),
                Drive = SaveDrive(lift.State, lift.PreviousOffset),
                CableTravel = lift.CableTravel,
                PreviousCableTravel = lift.PreviousCableTravel,
                CabinColour = lift.CabinColour,
                SwingTheta = lift.SwingTheta,
                SwingOmega = lift.SwingOmega,
            };
            for (var cabin = 0; cabin < lift.CabinCount; cabin++)
            {
                foreach (var r in lift.Riders(cabin))
                {
                    s.Riders.Add(new GondolaRiderSnapshot { Cabin = cabin, Visitor = r.Visitor, Destination = r.Destination, Up = r.Up });
                }
            }

            return s;
        }

        private void RestoreGondolaLift(GondolaLiftSnapshot s)
        {
            var line = new Mogul.Simulation.Lifts.Gondola.GondolaLiftLine(s.TypeId, F(s.BaseGround), F(s.TopGround),
                s.Towers.Select(LoadTower).ToList(), s.HasMidStation ? s.MidStationAlong : float.NaN);
            var lift = Lifts.AddGondolaLift(Mogul.Simulation.Lifts.Gondola.GondolaCablePath.Build(line, RequireField()),
                (s.Occupied ?? new List<OrientedRectSnapshot>()).Select(R).ToList());
            ApplyDrive(ref lift.State, s.Drive);
            lift.PreviousOffset = s.Drive.PreviousOffset;
            lift.CableTravel = s.CableTravel;
            lift.PreviousCableTravel = s.PreviousCableTravel;
            lift.SetCabinColour(s.CabinColour);
            lift.SwingTheta = s.SwingTheta;
            lift.SwingOmega = s.SwingOmega;
            foreach (var cabin in (s.Riders ?? new List<GondolaRiderSnapshot>()).GroupBy(r => r.Cabin))
            {
                if (cabin.Key >= 0 && cabin.Key < lift.CabinCount)
                {
                    lift.RestoreRiders(cabin.Key, cabin.Select(r => new Mogul.Simulation.Lifts.Gondola.GondolaRider(r.Visitor, r.Destination, r.Up)));
                }
            }
        }

        private static CableDriveSnapshot SaveDrive(in CableDrive d, double previous) => new CableDriveSnapshot
        {
            CableOffset = d.CableOffset, Speed = d.Speed, TargetSpeed = d.TargetSpeed, Running = d.Running, PreviousOffset = previous,
        };

        private static void ApplyDrive(ref CableDrive d, CableDriveSnapshot s)
        {
            d.CableOffset = s.CableOffset;
            d.Speed = s.Speed;
            d.TargetSpeed = s.TargetSpeed;
            d.Running = s.Running;
        }

        private static ChairTowerSnapshot SaveTower(ChairTower t) =>
            new ChairTowerSnapshot { DistanceAlong = t.DistanceAlong, Height = t.Height, Head = (int)t.Head };

        private static ChairTower LoadTower(ChairTowerSnapshot t) => new ChairTower(t.DistanceAlong, t.Height, (ChairTowerHead)t.Head);

        private static TowPlanSnapshot SavePlan(TowLinePlan p) => new TowPlanSnapshot
        {
            TypeId = p.Type.Id,
            Base = V(p.Request.Base),
            Top = V(p.Request.Top),
            BaseAltitude = p.BaseAltitude,
            TopAltitude = p.TopAltitude,
            Length = p.Length,
            SteepestGradientDeg = p.SteepestGradientDeg,
            Poles = p.Poles.Select(q => new TowPoleSnapshot { DistanceAlong = q.DistanceAlong, Position = V(q.Position), GroundAltitude = q.GroundAltitude, Height = q.Height }).ToList(),
            MinClearance = p.MinClearance,
            MaxClearance = p.MaxClearance,
            BaseFootprint = R(p.BaseFootprint),
            TopFootprint = R(p.TopFootprint),
            Corridor = R(p.Corridor),
            ClearedTrees = p.ClearedTrees.ToArray(),
            LoopLength = p.LoopLength,
        };

        private static TowLinePlan LoadPlan(TowPlanSnapshot s)
        {
            var plan = new TowLinePlan(new TowLineRequest(TowLiftCatalogue.Get(s.TypeId), F(s.Base), F(s.Top)))
            {
                BaseAltitude = s.BaseAltitude,
                TopAltitude = s.TopAltitude,
                Length = s.Length,
                SteepestGradientDeg = s.SteepestGradientDeg,
                Poles = s.Poles.Select(q => new TowPole(q.DistanceAlong, F(q.Position), q.GroundAltitude, q.Height)).ToArray(),
                MinClearance = s.MinClearance,
                MaxClearance = s.MaxClearance,
                BaseFootprint = R(s.BaseFootprint),
                TopFootprint = R(s.TopFootprint),
                Corridor = R(s.Corridor),
                ClearedTrees = s.ClearedTrees.ToArray(),
                LoopLength = s.LoopLength,
            };
            return plan;
        }

        // --- small conversions -----------------------------------------------------------------------------------

        private static Vec2 V(float2 v) => new Vec2 { X = v.x, Y = v.y };

        private static float2 F(Vec2 v) => new float2(v.X, v.Y);

        private static OrientedRectSnapshot R(OrientedRect r) => new OrientedRectSnapshot
        {
            Centre = V(r.Centre), AxisZ = V(r.AxisZ), HalfLength = r.HalfLength, HalfWidth = r.HalfWidth,
        };

        private static OrientedRect R(OrientedRectSnapshot r) => new OrientedRect(F(r.Centre), F(r.AxisZ), r.HalfLength, r.HalfWidth);

        private static byte[] PackBits(int count, Func<int, bool> bit)
        {
            var bytes = new byte[(count + 7) / 8];
            for (var i = 0; i < count; i++)
            {
                if (bit(i))
                {
                    bytes[i >> 3] |= (byte)(1 << (i & 7));
                }
            }

            return bytes;
        }

        private static bool Bit(byte[] bytes, int i) => (i >> 3) < bytes.Length && (bytes[i >> 3] & (1 << (i & 7))) != 0;
    }
}
