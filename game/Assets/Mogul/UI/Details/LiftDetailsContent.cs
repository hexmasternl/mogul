using System;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A lift's details (object-details-panel spec "Lift details"): its label, its condition as a whole percentage with
    /// the band, and its status, including "Mechanic on the way" and "Being serviced" worked out from the claiming
    /// mechanic. Refreshed every frame the panel is open. Later changes add capacity, queues and controls below.
    /// </summary>
    public sealed class LiftDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;

        public LiftDetailsContent(Func<GameSession> session, int liftId)
        {
            _session = session;
            LiftId = liftId;
            Root = new VisualElement { name = "lift-details" };
            ConditionLabel = DetailsRows.Row(Root, "Condition", "lift-condition");
            StatusLabel = DetailsRows.Row(Root, "Status", "lift-status");
        }

        public int LiftId { get; }

        public VisualElement Root { get; }

        public Label ConditionLabel { get; }

        public Label StatusLabel { get; }

        private LiftCondition Condition => _session()?.Maintenance.ConditionOf(LiftId);

        public string Title => Condition?.Lift.Label ?? "Lift";

        public bool IsValid => Condition != null;

        public void Refresh()
        {
            var session = _session();
            var c = Condition;
            if (session == null || c == null)
            {
                return;
            }

            ConditionLabel.text = ConditionText(c);
            StatusLabel.text = StatusText(session.Maintenance, c);
        }

        /// <summary><c>86% · Good</c>: the condition rounded down to a whole percent, and the band.</summary>
        public static string ConditionText(LiftCondition c) =>
            (int)Math.Floor(c.Percent) + "% · " + LiftWearTable.NameOf(c.Band);

        /// <summary>
        /// Running, Broken down or Closed for safety; while a mechanic has claimed the lift, "Mechanic on the way" until
        /// they arrive and "Being serviced" while they are at the station.
        /// </summary>
        public static string StatusText(MaintenanceSystem maintenance, LiftCondition c)
        {
            var mechanic = c.ClaimedBy != 0 ? maintenance.State.FindMechanic(c.ClaimedBy) : null;
            if (mechanic != null && mechanic.ClaimedLiftId == c.LiftId)
            {
                if (mechanic.IsAtStation)
                {
                    return "Being serviced";
                }

                if (mechanic.Activity == MechanicActivity.Riding)
                {
                    return "Mechanic on the way";
                }
            }

            return LiftWearTable.NameOf(c.Status);
        }
    }
}
