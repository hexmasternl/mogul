using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// What building a tow lift did: the lift (null if the line was invalid or not paid for), the plan it was built
    /// from, the price and whether the balance paid for it.
    /// </summary>
    public readonly struct BuildTowLiftResult
    {
        public BuildTowLiftResult(TowLift lift, TowLinePlan plan, Quote quote = null, Affordability affordability = default)
        {
            Lift = lift;
            Plan = plan;
            Quote = quote;
            Affordability = affordability;
        }

        public TowLift Lift { get; }

        public TowLinePlan Plan { get; }

        /// <summary>The price of the line at build time; null when the line was invalid.</summary>
        public Quote Quote { get; }

        /// <summary>Whether the balance paid for the line (not checked when the line was invalid).</summary>
        public Affordability Affordability { get; }

        public bool Built => Lift != null;
    }

    /// <summary>
    /// The player's "build this tow lift" (design §5). It re-solves the line against the session's terrain and
    /// built lifts, so a stale preview can never build an invalid line; a valid line is priced again, charged from the
    /// balance (game-play-economy design §3) and becomes a running lift, and its corridor trees are removed
    /// (<see cref="GameSession.TreesCleared"/>). An invalid, unaffordable or re-priced one changes nothing.
    /// </summary>
    public sealed class BuildTowLiftCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildTowLiftCommand(string typeId, float2 basePosition, float2 topPosition, Quote quote = null)
        {
            TypeId = typeId;
            Base = basePosition;
            Top = topPosition;
            Quote = quote;
        }

        public string TypeId { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public Quote Quote { get; }

        public BuildTowLiftResult Execute(GameSession session)
        {
            var plan = session.PlanTowLine(TowLiftCatalogue.Get(TypeId), Base, Top);
            if (!plan.IsValid)
            {
                return new BuildTowLiftResult(null, plan);
            }

            var price = session.QuoteTowLine(plan);
            var paid = session.ChargeBuild(price, Quote, TypeId);
            return paid.IsOk
                ? new BuildTowLiftResult(session.AddTowLift(session.Levelled(plan, plan.Levellings)), plan, price, paid)
                : new BuildTowLiftResult(null, plan, price, paid);
        }
    }
}
