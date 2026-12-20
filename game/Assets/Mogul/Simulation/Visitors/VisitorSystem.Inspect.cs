using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The sentences the visitor details panel shows (visitor-inspection "Visitor details panel"): what the visitor is
    /// doing, where they sleep or park, the day of their stay and the rest of today's plan. Plain text from simulation
    /// state, so they are tested without a UI. Places are named as they are called now.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>"Queueing at Dorfbahn", "Riding Dorfbahn", "Skiing Slope 2", "In Hotel Alpenrose", "At Bar Edelweiss", "Stuck near …".</summary>
        public string ActivityText(Visitor v)
        {
            switch (v.State)
            {
                case VisitorState.Queueing:
                    return "Queueing at " + SubjectName(ThoughtSubjectKind.Lift, QueueLiftOf(v));
                case VisitorState.Riding:
                {
                    var lift = v.LiftId >= 0 ? v.LiftId : (_network.Edge(v.Edge)?.RefId ?? -1);
                    return "Riding " + SubjectName(ThoughtSubjectKind.Lift, lift);
                }

                case VisitorState.Skiing:
                    return "Skiing " + SubjectName(ThoughtSubjectKind.Slope, _network.Edge(v.Edge)?.RefId ?? -1);
                case VisitorState.Injured:
                    return "Injured on " + SubjectName(ThoughtSubjectKind.Slope, v.InjurySlopeId) + ", waiting for the ski patrol";
                case VisitorState.Carried:
                    return "Taken down by the ski patrol";
                case VisitorState.InTreatment:
                    return "In treatment at the medical centre";
                case VisitorState.Stuck:
                    return "Stuck near "+ SubjectName(ThoughtSubjectKind.StuckPlace, KeyOf(_network.Node(v.Node)));
                case VisitorState.Walking:
                    return v.WalkPurpose == Glide ? (_network.Node(v.Node) is { Kind: NetworkNodeKind.LiftBase } toLift ? "Gliding to " + toLift.Name : "Gliding onto the piste")
                        : v.WalkPurpose == ToHome ? "Walking to " + HomeName(v)
                        : v.WalkPurpose == ToVenue ? "Walking to " + SubjectName(ThoughtSubjectKind.Venue, v.VenueId)
                        : v.WalkPurpose == ToRetail ? "Walking to a shop"
                        : v.WalkPurpose == ToSales ? "Walking to buy a lift pass"
                        : v.WalkPurpose == ToToilet ? "Walking to a toilet"
                        : v.WalkPurpose == ToClinic ? "Walking to the medical centre"
                        : _network.Node(v.Node) is { } node && !string.IsNullOrEmpty(node.Name) ? "Walking to " + node.Name : "Walking";
                case VisitorState.InVenue when v.SalesPhase == 2:
                    return "Waiting in the lift pass line";
                case VisitorState.InVenue when v.ToiletPhase == 2:
                    return "Waiting for a toilet";
                case VisitorState.InVenue when v.ToiletPhase == 3:
                    return "At the toilet";
                case VisitorState.InVenue:
                    return v.RetailId >= 0
                        ? (v.RetailPhase == 1 ? "Waiting in the rental line" : v.RetailPhase == 2 ? "Being fitted for gear" : "Shopping")
                        : "At " + SubjectName(ThoughtSubjectKind.Venue, v.VenueId);
                case VisitorState.InAccommodation:
                    return (v.HomeKind == VisitorHomeKind.ParkingLot ? "At " : "In ") + HomeName(v);
                case VisitorState.Leaving:
                    return "Leaving";
                default:
                    return "On the way";
            }
        }

        /// <summary>The name of the visitor's home, "Hotel Alpenrose" or "Parking lot 1".</summary>
        public string HomeName(Visitor v) => SubjectName(SubjectOf(v.HomeKind), v.HomeId);

        /// <summary>Where the camera follows a visitor to: their position, which is their building's position while indoors.</summary>
        public static Unity.Mathematics.float2 FollowPoint(Visitor v) => v.Position;

        /// <summary>The place a visitor is in while indoors ("Hotel Alpenrose"), or null when they are outside.</summary>
        public string IndoorPlace(Visitor v) => v.State switch
        {
            VisitorState.InAccommodation => HomeName(v),
            VisitorState.InVenue => v.RetailId >= 0 ? "a shop" : SubjectName(ThoughtSubjectKind.Venue, v.VenueId),
            _ => null,
        };

        /// <summary>"Day 3 of 7, leaves 14 Jan", or "Leaves today" for a day visitor.</summary>
        public string StayText(Visitor v, long now)
        {
            if (v.Kind == VisitorKind.DayVisitor)
            {
                return "Leaves today";
            }

            var today = DayOf(now);
            var day = System.Math.Max(1L, System.Math.Min(v.StayDays, today - v.StayStartDay + 1));
            var leaves = GameCalendar.LocalDateTimeAt(At(v.StayStartDay + v.StayDays, 12.0));
            return "Day " + day + " of " + v.StayDays + ", leaves " + leaves.ToString("d MMM", CultureInfo.InvariantCulture);
        }

        /// <summary>Today's remaining steps, from the group's plan and the visitor's state; empty when nothing is left.</summary>
        public List<string> PlanToday(Visitor v, long now)
        {
            var steps = new List<string>();
            var group = Registry.FindGroup(v.GroupId);
            var hour = HourOf(now);
            if (group == null)
            {
                return steps;
            }

            if (!group.HasArrived)
            {
                steps.Add("Arrives at " + Clock(group.ArriveAt));
            }
            else if (!double.IsNaN(group.GoOutAt) && group.GoOutAt > now)
            {
                steps.Add("Goes out at " + Clock(group.GoOutAt));
            }

            if (v.Kind == VisitorKind.DayVisitor)
            {
                if (!double.IsNaN(group.LeaveAt) && now < group.LeaveAt)
                {
                    steps.Add("Skiing until " + Clock(group.LeaveAt));
                }

                return steps;
            }

            if (hour < Tuning.LiftHours.CloseHour)
            {
                steps.Add("Skiing until " + HourText(Tuning.LiftHours.CloseHour));
            }

            if (v.VenuesLeft > 0 && hour < Tuning.NightHour)
            {
                steps.Add("Evening out: " + v.VenuesLeft + (v.VenuesLeft == 1 ? " venue" : " venues"));
            }

            if (hour < Tuning.NightHour)
            {
                steps.Add("Home by " + HourText(Tuning.NightHour));
            }
            else
            {
                steps.Add("Staying in tonight");
            }

            return steps;
        }

        private static string Clock(double gameSeconds) => GameCalendar.LocalDateTimeAt(gameSeconds).ToString("HH:mm", CultureInfo.InvariantCulture);

        private static string HourText(float hour) => ((int)hour).ToString("00", CultureInfo.InvariantCulture) + ":" + ((int)((hour - (int)hour) * 60f)).ToString("00", CultureInfo.InvariantCulture);

        private int QueueLiftOf(Visitor v)
        {
            foreach (var pair in Queues)
            {
                if (pair.Value.Contains(v.Id))
                {
                    return pair.Key;
                }
            }

            return _network.Node(v.Node)?.Kind == NetworkNodeKind.LiftBase ? _network.Node(v.Node).RefId : -1;
        }
    }
}
