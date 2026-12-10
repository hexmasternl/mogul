using System;
using System.Collections.Generic;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The one resort-wide locker price (lockers spec, game-play-guest-amenities design §6).</summary>
    public sealed class LockerPricing
    {
        private int _price = AmenityTuning.LockerDefaultPrice;

        /// <summary>Tl per day, 0–99.</summary>
        public int Price
        {
            get => _price;
            set
            {
                var clamped = Math.Max(0, Math.Min(AmenityTuning.LockerMaxPrice, value));
                if (clamped != _price)
                {
                    _price = clamped;
                    PriceChanged?.Invoke(clamped);
                }
            }
        }

        public event Action<int> PriceChanged;

        /// <summary>Whether a group with <paramref name="tolerance"/> accepts the price (price ≤ 8 × tolerance).</summary>
        public bool Accepts(float tolerance) => _price <= AmenityTuning.LockerExpectedPrice * tolerance + 1e-4f;
    }

    /// <summary>Locker rentals when going out (game-play-guest-amenities design §6).</summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The locker price.</summary>
        public LockerPricing LockerPricing { get; } = new LockerPricing();

        /// <summary>Raised when a visitor rents a locker (room id, visitor id).</summary>
        public event Action<int, int> LockerRented;

        /// <summary>Raised when a visitor wants a locker but goes without (room id or −1 when all were full, visitor id, refused the price).</summary>
        public event Action<int, int, bool> LockerRefused;

        /// <summary>Lockers in use in locker room <paramref name="roomId"/>.</summary>
        public int LockersInUse(int roomId)
        {
            var n = 0;
            foreach (var v in Registry.All)
            {
                if (v.LockerRoom == roomId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>
        /// Whether <paramref name="v"/> wants a locker: a day visitor, or a stay guest whose home is more than 300 m from
        /// the nearest lift base.
        /// </summary>
        private bool WantsLocker(IVisitorWorld world, Visitor v)
        {
            if (v.Kind == VisitorKind.DayVisitor)
            {
                return true;
            }

            var home = HomePosition(world, v.HomeKind, v.HomeId);
            var nearest = float.MaxValue;
            foreach (var lift in _network.Lifts.Values)
            {
                if (!lift.Down)
                {
                    nearest = math.min(nearest, math.distance(home, lift.Entrance));
                }
            }

            return nearest > AmenityTuning.LockerHomeDistanceM;
        }

        /// <summary>
        /// Once a day when going out: a visitor who wants a locker rents one in the nearest locker room with a free locker
        /// within 200 m of the lift base they set out for (the nearest one), if they accept the price. Renting is instant;
        /// this never starts a walk, so it returns false.
        /// </summary>
        private bool TryRentLocker(IVisitorWorld world, Visitor v, long now)
        {
            var day = DayOf(now);
            var amenities = (world as IAmenityWorld)?.Amenities;
            if (v.LockerDay == day || v.LockerRoom >= 0 || amenities == null || amenities.Count == 0)
            {
                return false;
            }

            v.LockerDay = day;
            if (!WantsLocker(world, v))
            {
                return false;
            }

            var hasBase = false;
            var liftBase = float2.zero;
            var nearest = float.MaxValue;
            foreach (var lift in _network.Lifts.Values)
            {
                var d = math.distance(v.Position, lift.Entrance);
                if (!lift.Down && d < nearest)
                {
                    nearest = d;
                    liftBase = lift.Entrance;
                    hasBase = true;
                }
            }

            if (!hasBase)
            {
                return false;
            }

            var rooms = new List<(float D, VisitorAmenity Room)>();
            foreach (var a in amenities)
            {
                var d = math.distance(a.Entrance, liftBase);
                if (a.Kind == AmenityKind.Lockers && d <= AmenityTuning.LockerReachM)
                {
                    rooms.Add((d, a));
                }
            }

            if (rooms.Count == 0)
            {
                return false;
            }

            rooms.Sort((a, b) => a.D != b.D ? a.D.CompareTo(b.D) : a.Room.Id.CompareTo(b.Room.Id));
            foreach (var (_, room) in rooms)
            {
                if (LockersInUse(room.Id) >= room.Capacity)
                {
                    continue;
                }

                var tolerance = Registry.FindGroup(v.GroupId)?.Tolerance ?? 1f;
                if (!LockerPricing.Accepts(tolerance))
                {
                    LockerRefused?.Invoke(room.Id, v.Id, true);
                    return false;
                }

                v.LockerRoom = room.Id;
                var price = LockerPricing.Price;
                Income.StartDay(day);
                if (price > 0)
                {
                    world.Receive(price, Economy.Finance.FinanceCategory.OtherIncome, room.Structure);
                    Spend(v, price);
                }

                Income.Lockers(room.Structure, price);
                OnLockerRented(v, now);
                LockerRented?.Invoke(room.Id, v.Id);
                return false;
            }

            LockerRefused?.Invoke(-1, v.Id, false);
            return false;
        }

        /// <summary>Frees the lockers of visitors who went home (walking home, at home or gone).</summary>
        private void StepLockers()
        {
            foreach (var v in Registry.All)
            {
                if (v.LockerRoom >= 0 && (v.State is VisitorState.InAccommodation or VisitorState.Leaving
                                          || v.State == VisitorState.Walking && v.WalkPurpose == ToHome))
                {
                    v.LockerRoom = -1;
                }
            }
        }

        private void ResetLockers() => LockerPricing.Price = AmenityTuning.LockerDefaultPrice;
    }
}
