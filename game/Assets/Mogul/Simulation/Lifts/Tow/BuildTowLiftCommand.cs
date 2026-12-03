using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>What building a tow lift did: the lift (null if the line was invalid) and the plan it was built from.</summary>
    public readonly struct BuildTowLiftResult
    {
        public BuildTowLiftResult(TowLift lift, TowLinePlan plan)
        {
            Lift = lift;
            Plan = plan;
        }

        public TowLift Lift { get; }

        public TowLinePlan Plan { get; }

        public bool Built => Lift != null;
    }

    /// <summary>
    /// The player's "build this tow lift" (design §5). It re-solves the line against the session's terrain and
    /// built lifts, so a stale preview can never build an invalid line; a valid line becomes a running lift and
    /// its corridor trees are removed (<see cref="GameSession.TreesCleared"/>). An invalid one changes nothing.
    /// </summary>
    public sealed class BuildTowLiftCommand
    {
        public BuildTowLiftCommand(string typeId, float2 basePosition, float2 topPosition)
        {
            TypeId = typeId;
            Base = basePosition;
            Top = topPosition;
        }

        public string TypeId { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public BuildTowLiftResult Execute(GameSession session)
        {
            var plan = session.PlanTowLine(TowLiftCatalogue.Get(TypeId), Base, Top);
            return plan.IsValid ? new BuildTowLiftResult(session.AddTowLift(plan), plan) : new BuildTowLiftResult(null, plan);
        }
    }
}
