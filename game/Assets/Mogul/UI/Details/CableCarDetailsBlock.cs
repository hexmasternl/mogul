using System;
using Mogul.Simulation.Session;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The cable car rows of a lift panel (cable-car-operation "Cable car facts in the details panel"): its type, cabin
    /// size, trip time (travel and one dwell), ride time and number of towers. The line speed is the common speed row
    /// with its − / + control; "Summit station" is the common summit row every summit lift shows.
    /// </summary>
    public sealed class CableCarDetailsBlock
    {
        private readonly Func<GameSession> _session;
        private readonly int _liftId;

        private CableCarDetailsBlock(VisualElement root, Func<GameSession> session, int liftId)
        {
            _session = session;
            _liftId = liftId;
            TypeLabel = DetailsRows.Row(root, "Type", "cablecar-type");
            CabinLabel = DetailsRows.Row(root, "Cabin", "cablecar-cabin");
            TripLabel = DetailsRows.Row(root, "Trip time", "cablecar-trip");
            RideLabel = DetailsRows.Row(root, "Ride time", "cablecar-ride");
            TowersLabel = DetailsRows.Row(root, "Towers", "cablecar-towers");
        }

        /// <summary>The block for a cable car, or null for any other lift.</summary>
        public static CableCarDetailsBlock For(VisualElement root, Func<GameSession> session, int liftId) =>
            session()?.Lifts.FindCableCar(liftId) != null ? new CableCarDetailsBlock(root, session, liftId) : null;

        public Label TypeLabel { get; }

        public Label CabinLabel { get; }

        public Label TripLabel { get; }

        public Label RideLabel { get; }

        public Label TowersLabel { get; }

        public void Refresh()
        {
            var car = _session()?.Lifts.FindCableCar(_liftId);
            if (car == null)
            {
                return;
            }

            var figures = car.Figures;
            TypeLabel.text = car.Type.DisplayName;
            CabinLabel.text = car.Type.CabinSize + " people per cabin";
            TripLabel.text = Duration(figures.TripTime);
            RideLabel.text = Duration(figures.RideTime);
            TowersLabel.text = car.Line.Towers.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary><c>5 min 52 s</c>: a duration in whole seconds.</summary>
        public static string Duration(float seconds)
        {
            var s = (int)Math.Round(seconds);
            return s >= 60 ? $"{s / 60} min {s % 60} s" : $"{s} s";
        }
    }
}
