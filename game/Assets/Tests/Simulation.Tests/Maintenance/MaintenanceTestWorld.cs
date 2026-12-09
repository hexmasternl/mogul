using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>A 2.4 km map with helpers that build every lift kind and a maintenance garage.</summary>
    public static class MaintenanceTestWorld
    {
        /// <summary>Where the valley floor ends and the 12° slope starts (z, m); build lifts above, garages below.</summary>
        public const float SlopeFrom = 300f;

        /// <summary>A flat valley floor up to z = <see cref="SlopeFrom"/>, then a 12° slope rising northwards.</summary>
        public static Mogul.Simulation.Terrain.HeightField ValleyAndSlope() =>
            ChairLiftTestLines.Field((x, z) => 1400f + math.max(0f, z - SlopeFrom) * math.tan(math.radians(12f)));

        public static GameSession Session(Mogul.Simulation.Terrain.HeightField field = null)
        {
            var session = GameSession.FromMap(field ?? ValleyAndSlope(), new MapCover());
            session.InPlayArea = _ => true;
            return session;
        }

        public static TowLift Tow(GameSession session, string typeId, float2 basePoint, float length)
        {
            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            var result = new BuildTowLiftCommand(typeId, basePoint, basePoint + new float2(0f, length)).Execute(session);
            Assert.IsTrue(result.Built, "the tow lift is built: " + string.Join(", ", result.Plan.Issues));
            return result.Lift;
        }

        public static ChairLift Chair(GameSession session, float2 basePoint, float length = 500f) =>
            session.Lifts.AddChairLift(ChairCablePath.Build(
                new ChairLiftLine(ChairLiftCatalogue.DoubleId, basePoint, basePoint + new float2(0f, length), Towers(length, 10)), session.Field));

        public static DetachableLift Detachable(GameSession session, float2 basePoint, float length = 800f, string typeId = DetachableLiftCatalogue.QuadId) =>
            session.Lifts.AddDetachableLift(DetachableCablePath.Build(
                new DetachableLiftLine(typeId, basePoint, basePoint + new float2(0f, length), Towers(length, 12)), session.Field));

        public static BuiltServiceBuilding Garage(GameSession session, float2 centre)
        {
            var result = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, centre, 0f).Execute(session);
            Assert.IsTrue(result.Built, "the garage is built: " + result.Placement.Issue);
            return result.Building;
        }

        private static ChairTower[] Towers(float length, int height)
        {
            var count = math.max(1, (int)math.ceil(length / 180f) - 1);
            var towers = new ChairTower[count];
            for (var i = 0; i < count; i++)
            {
                towers[i] = new ChairTower(length * (i + 1) / (count + 1), height);
            }

            return towers;
        }
    }
}
