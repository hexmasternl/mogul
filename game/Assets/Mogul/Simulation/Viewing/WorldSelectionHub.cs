using System;

namespace Mogul.Simulation.Viewing
{
    /// <summary>What kind of built object a selection points at (object-details-panel spec).</summary>
    public enum SelectionKind
    {
        Lift,
        ServiceBuilding,
        Apartment,
        Hotel,
        Venue,

        /// <summary>A ski rental or sports shop (game-play-ski-rental-and-shop).</summary>
        Retail,

        /// <summary>A chalet, guesthouse or hostel (game-play-chalets-guesthouses-hostels).</summary>
        Lodging,

        /// <summary>A visitor (game-play-visitor-inspect); the id is the visitor id. Picked on screen, since visitors have no colliders.</summary>
        Visitor,

        /// <summary>A ski school (game-play-ski-school-lessons): instructors, lesson prices and today's lessons.</summary>
        SkiSchool,

        /// <summary>A lift pass office, locker room or toilet block (game-play-guest-amenities).</summary>
        Amenity,

        /// <summary>A built slope (slope-details): picked on the ground under the tap, since slopes have no colliders.</summary>
        Slope,

        /// <summary>A parking lot (game-play-parking-roads-shuttle 6.4): picked on the ground, like slopes.</summary>
        ParkingLot,

        /// <summary>A bus stop (game-play-parking-roads-shuttle 6.4).</summary>
        BusStop,

        /// <summary>A shuttle line, opened from a bus stop's panel (game-play-parking-roads-shuttle 6.4).</summary>
        ShuttleLine,
    }

    /// <summary>One selected object: its kind and its id in that kind's registry.</summary>
    public readonly struct SelectionTarget : IEquatable<SelectionTarget>
    {
        public SelectionTarget(SelectionKind kind, int id)
        {
            Kind = kind;
            Id = id;
        }

        public SelectionKind Kind { get; }

        public int Id { get; }

        public bool Equals(SelectionTarget other) => Kind == other.Kind && Id == other.Id;

        public override bool Equals(object obj) => obj is SelectionTarget other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ Id;

        public override string ToString() => Kind + " " + Id;
    }

    /// <summary>
    /// The world selection shared between the world picker (Presentation's <c>WorldSelection</c>) and the details
    /// panel (UI), which cannot see each other (game-play-lift-maintenance design §6). The UI sets <see cref="Blocked"/>
    /// (a build tool is active); the picker calls <see cref="Select"/>; the panel listens to <see cref="Selected"/>
    /// and <see cref="Cleared"/>. Later object kinds add a <see cref="SelectionKind"/> and a details content.
    /// </summary>
    public static class WorldSelectionHub
    {
        /// <summary>True while selecting is off (a build tool is open); set by the UI.</summary>
        public static Func<bool> Blocked { get; set; }

        public static bool IsBlocked => Blocked != null && Blocked();

        /// <summary>The selected object; null when nothing is selected.</summary>
        public static SelectionTarget? Current { get; private set; }

        public static event Action<SelectionTarget> Selected;

        public static event Action Cleared;

        /// <summary>Selects <paramref name="target"/> (replacing any selection); ignored while <see cref="IsBlocked"/>.</summary>
        public static bool Select(SelectionTarget target)
        {
            if (IsBlocked)
            {
                return false;
            }

            Current = target;
            Selected?.Invoke(target);
            return true;
        }

        /// <summary>Clears the selection (the panel closed).</summary>
        public static void Clear()
        {
            if (Current == null)
            {
                return;
            }

            Current = null;
            Cleared?.Invoke();
        }

        /// <summary>Forgets the selection and every listener: a scene that owned them is gone.</summary>
        public static void Reset()
        {
            Current = null;
            Blocked = null;
            Selected = null;
            Cleared = null;
        }
    }
}
