using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Viewing;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Progression
{
    /// <summary>A small map with the six area ids of the game on the valley-and-slope test field (game-play-area-unlocks).</summary>
    public static class ProgressionTestWorld
    {
        private static AreaDefinition Rect(string id, string name, float x1, float x2, float z1, float z2) =>
            new AreaDefinition(id, name, new[] { new float2(x1, z1), new float2(x2, z1), new float2(x2, z2), new float2(x1, z2) });

        /// <summary>Foot 0–1000 × 0–700; Lower slopes above it; East flank touches the foot at x = 1000 in the flat valley.</summary>
        public static PlayAreaDefinition Map() => new PlayAreaDefinition(new[]
        {
            Rect("foot", "Foot of the mountain", 0f, 1000f, 0f, 700f),
            Rect("lower-slopes", "Lower slopes", 0f, 1000f, 700f, 1200f),
            Rect("west-flank", "West flank", 0f, 1000f, 1200f, 1600f),
            Rect("east-flank", "East flank", 1000f, 2000f, 0f, 1200f),
            Rect("upper-mountain", "Upper mountain", 0f, 2000f, 1600f, 2000f),
            Rect("summit", "Summit", 0f, 2000f, 2000f, 2400f),
        }, "foot", new[] { "lower-slopes", "west-flank", "east-flank", "upper-mountain", "summit" });

        /// <summary>The default table, but Lower slopes asks for 2 lifts, 150 daily skiers and reputation 40 (no slopes) at Tl 750,000.</summary>
        public static AreaUnlockSettings Settings()
        {
            var d = AreaUnlockSettings.Default;
            var offers = new System.Collections.Generic.List<AreaOffer>
            {
                new AreaOffer("lower-slopes", 750_000, new[]
                {
                    new AreaRequirement(RequirementKind.Lifts, 2), new AreaRequirement(RequirementKind.DailySkiers, 150),
                    new AreaRequirement(RequirementKind.Reputation, 40),
                }),
            };
            for (var i = 1; i < d.Offers.Count; i++)
            {
                offers.Add(d.Offers[i]);
            }

            return new AreaUnlockSettings(offers, d.LevelTitles);
        }

        /// <summary>A session on the valley-and-slope field with this map's play area (only the foot revealed).</summary>
        public static GameSession Session(HeightField field = null, bool easySettings = true)
        {
            var session = GameSession.FromMap(field ?? MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            if (easySettings)
            {
                session.UnlockSettings = Settings();
            }

            session.UsePlayArea(Map());
            return session;
        }

        /// <summary>A button lift of 300 m north from x, z = 100.</summary>
        public static TowLift Button(GameSession session, float x)
        {
            var result = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, new float2(x, 100f), new float2(x, 400f)).Execute(session);
            Assert.IsTrue(result.Built, "the button lift is built: " + string.Join(", ", result.Plan.Issues));
            return result.Lift;
        }

        /// <summary>Meets the easy Lower slopes offer: 2 lifts, a best day of 150 and reputation 40.</summary>
        public static void MeetLowerSlopes(GameSession session)
        {
            Button(session, 300f);
            Button(session, 500f);
            session.DailySkiers.RaiseBestTo(150);
            session.ResortValue.Reputation.Restore(40, null);
            session.Unlocks.Refresh();
        }

        /// <summary>Saves and loads through JSON, then hands the play area over as the scene does.</summary>
        public static GameSession RoundTrip(GameSession session, HeightField field, bool easySettings = true)
        {
            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());
            if (easySettings)
            {
                loaded.UnlockSettings = Settings();
            }

            loaded.UsePlayArea(Map());
            return loaded;
        }
    }
}
