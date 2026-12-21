using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Presentation.Progression;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using UnityEditor;

namespace Mogul.Editor.Balance
{
    /// <summary>A starter resort part the normal build rules refused (starter-resort-economy "Map changed").</summary>
    public sealed class StarterResortBuildException : Exception
    {
        public StarterResortBuildException(StarterPart part, string reason)
            : base($"The starter resort's {part.Name} cannot be built: {reason}.")
        {
            Part = part;
            Reason = reason;
        }

        public StarterPart Part { get; }

        public string Reason { get; }
    }

    /// <summary>What building the starter resort did: the price paid per part and in total.</summary>
    public sealed class StarterResortBuild
    {
        public Dictionary<string, long> PaidTaler { get; } = new Dictionary<string, long>();

        /// <summary>The built length of each lift and slope (m).</summary>
        public Dictionary<string, float> LengthM { get; } = new Dictionary<string, float>();

        public long TotalTaler => PaidTaler.Values.Sum();
    }

    /// <summary>
    /// Builds the reference starter resort into a new game on the shipped map through the player's build commands, so
    /// every part passes the normal validation and is charged its price (design D2). A refused part throws a
    /// <see cref="StarterResortBuildException"/> naming the part and the reason.
    /// </summary>
    public static class StarterResortBuilder
    {
        public const string MapPath = "Assets/Mogul/Content/Maps/Base/BaseMap.asset";

        /// <summary>The weather seed of the starter resort run: any fixed seed makes the run repeatable.</summary>
        public const ulong WeatherSeed = 20261101UL;

        /// <summary>
        /// A new game on the shipped map set up the way the game scene sets one up (base map, visitor, resort value,
        /// play area and unlock settings, review templates, a new resort identity), with a fixed weather seed.
        /// </summary>
        public static GameSession NewGame(ulong weatherSeed = WeatherSeed, Mogul.Simulation.Setup.GameSetup setup = null)
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(MapPath)
                      ?? throw new InvalidOperationException("No base map at " + MapPath);
            var session = GameSession.FromMap(map.LoadHeightField(), map.BuildCover(), profile: map.Profile, setup: setup);
            var resortValue = AssetDatabase.LoadAssetAtPath<ResortValueSettingsAsset>(ResortValueSettingsAsset.AssetPath);
            if (resortValue != null)
            {
                session.ResortValueTuning = resortValue.ToTuning();
            }

            var visitors = AssetDatabase.LoadAssetAtPath<VisitorSettingsAsset>(VisitorSettingsAsset.AssetPath);
            if (visitors != null)
            {
                session.VisitorTuning = visitors.ToTuning();
            }

            session.Visitors.ReviewTemplates = ReviewTemplatesAsset.Load();
            if (map.Settings != null)
            {
                session.Regions = new MapRegions(map.Settings.Settings);
            }

            var playArea = AssetDatabase.LoadAssetAtPath<PlayAreaSettingsAsset>(PlayAreaSettingsAsset.AssetPath)
                           ?? throw new InvalidOperationException("No play area settings at " + PlayAreaSettingsAsset.AssetPath);
            var definition = playArea.ToDefinition();
            var unlocks = AssetDatabase.LoadAssetAtPath<AreaUnlockSettingsAsset>(AreaUnlockSettingsAsset.AssetPath);
            if (unlocks != null)
            {
                session.UnlockSettings = unlocks.ToSettings();
            }

            session.UsePlayArea(definition);
            session.SetResort(ResortIdentity.NewGame(Array.Empty<string>()));
            session.UseWeatherSeed(weatherSeed);
            return session;
        }

        /// <summary>Builds every part of <paramref name="resort"/>, hires its mechanics and sets its research budget.</summary>
        public static StarterResortBuild Build(GameSession session, StarterResort resort)
        {
            var build = new StarterResortBuild();
            foreach (var part in resort.Parts)
            {
                var before = session.Ledger.BalanceTaler;
                BuildPart(session, part, build);
                build.PaidTaler[part.Name] = before - session.Ledger.BalanceTaler;
            }

            for (var i = 0; i < resort.Mechanics; i++)
            {
                if (new HireMechanicCommand().Execute(session) == null)
                {
                    throw new InvalidOperationException("The starter resort's mechanic cannot be hired: " + session.Mechanics.HireBlockedText);
                }
            }

            session.SetResearchBudget(resort.Research);
            return build;
        }

        private static void BuildPart(GameSession session, StarterPart part, StarterResortBuild build)
        {
            var p = part.Points;
            switch (part.Kind)
            {
                case StarterPartKind.ButtonLift:
                case StarterPartKind.TBar:
                {
                    var type = part.Kind == StarterPartKind.TBar ? TowLiftCatalogue.TBarId : TowLiftCatalogue.ButtonId;
                    var result = new BuildTowLiftCommand(type, p[0], p[1]).Execute(session);
                    if (!result.Built)
                    {
                        throw new StarterResortBuildException(part, result.Plan.Issues.Count > 0 ? TowReason(result.Plan.Issues[0]) : Unpaid(result.Affordability));
                    }

                    build.LengthM[part.Name] = result.Lift.Plan.Length;
                    break;
                }

                case StarterPartKind.Slope:
                {
                    var bends = p.Skip(1).Take(p.Count - 2).ToList();
                    var result = session.BuildSlope(new SlopeRequest(p[0], part.ZoneDiameterM, p[p.Count - 1], part.ZoneDiameterM, bends));
                    if (!result.Built)
                    {
                        var issues = result.Estimate?.Plan?.Issues;
                        throw new StarterResortBuildException(part, issues != null && issues.Count > 0 ? Words(issues[0].Kind.ToString()) : Unpaid(result.Paid));
                    }

                    build.LengthM[part.Name] = result.Slope.Length;
                    break;
                }

                case StarterPartKind.Road:
                {
                    var result = new BuildRoadCommand(p.ToArray()).Execute(session);
                    if (!result.Built)
                    {
                        throw new StarterResortBuildException(part, result.Plan.IsValid ? Unpaid(result.Affordability) : Words(result.Plan.FirstIssue.ToString()));
                    }

                    build.LengthM[part.Name] = result.Plan.LengthM;
                    break;
                }

                case StarterPartKind.ParkingLot:
                {
                    var result = new BuildParkingLotCommand(p[0], part.YawDegrees).Execute(session);
                    if (result.Lot == null)
                    {
                        throw new StarterResortBuildException(part, result.Placement.IsValid ? Unpaid(result.Affordability) : Words(result.Placement.Issue.ToString()));
                    }

                    if (!session.IsLotConnected(result.Lot))
                    {
                        throw new StarterResortBuildException(part, "not connected to the main road");
                    }

                    break;
                }

                case StarterPartKind.PassOffice:
                {
                    var result = new BuildAmenityCommand(AmenityCatalogue.PassOfficeId, p[0], part.YawDegrees).Execute(session);
                    if (!result.Built)
                    {
                        throw new StarterResortBuildException(part, result.Placement.IsValid ? Unpaid(result.Affordability) : Words(result.Placement.Issue.ToString()));
                    }

                    break;
                }

                case StarterPartKind.Apartment:
                {
                    var id = ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular);
                    var result = new BuildApartmentCommand(id, p[0], part.YawDegrees).Execute(session);
                    if (!result.Built)
                    {
                        throw new StarterResortBuildException(part, result.Placement.IsValid ? Unpaid(result.Affordability) : Words(result.Placement.Issue.ToString()));
                    }

                    break;
                }

                case StarterPartKind.Garage:
                {
                    var result = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, p[0], part.YawDegrees).Execute(session);
                    if (!result.Built)
                    {
                        throw new StarterResortBuildException(part, Words(result.Placement.Issue.ToString()));
                    }

                    break;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(part), part.Kind, null);
            }
        }

        /// <summary>The reason text of a tow line issue: "too steep" for a line or station on ground too steep for it.</summary>
        public static string TowReason(TowLineIssue issue) => issue.Kind switch
        {
            TowLineIssueKind.TooSteep => "too steep",
            TowLineIssueKind.BaseTooSteepToLevel => "too steep to level the base station",
            TowLineIssueKind.TopTooSteepToLevel => "too steep to level the top station",
            TowLineIssueKind.Levelling => Words(((Mogul.Simulation.Terrain.Editing.LevellingIssue)(int)issue.Actual).ToString())
                                          + (issue.Limit > 0.5f ? " at the top station" : " at the base station"),
            _ => Words(issue.Kind.ToString()),
        };

        private static string Unpaid(Mogul.Simulation.Economy.Affordability paid) => "not affordable (" + paid + ")";

        /// <summary>"OutsidePlayArea" → "outside play area".</summary>
        private static string Words(string name) => Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
    }
}
