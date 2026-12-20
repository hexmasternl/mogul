using System;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Session
{
    /// <summary>Saving build dates, hotels, venues and accommodation options (format 8, design §7).</summary>
    public sealed partial class GameSession
    {
        private void CaptureStructures(SaveSnapshot s)
        {
            foreach (var pair in BuildDates.Sorted())
            {
                s.BuildDates.Add(new BuildDateSnapshot { Kind = pair.Key.Kind.ToString(), Id = pair.Key.Id, GameSeconds = pair.Value });
            }

            foreach (var h in Hotels.All)
            {
                s.Hotels.Add(new HotelSnapshot
                {
                    Id = h.Id, DesignId = h.DesignId, Rooms = h.Rooms, Position = Pos(h.Position), Shape = h.Shape.ToString(),
                    LeftSections = h.LeftSections, RightSections = h.RightSections, YawDegrees = h.YawDegrees, FloorAltitude = h.FloorAltitude,
                });
            }

            foreach (var v in Venues.All)
            {
                s.Venues.Add(new VenueSnapshot
                {
                    Id = v.Id, DesignId = v.DesignId, Position = Pos(v.Position), YawDegrees = v.YawDegrees, FloorHeight = v.FloorHeight,
                });
            }

            foreach (var pair in AccommodationOptions.Sorted())
            {
                var saved = new AccommodationOptionsSnapshot { Kind = pair.Key.Kind.ToString(), Id = pair.Key.Id };
                foreach (var option in (AccommodationOption[])Enum.GetValues(typeof(AccommodationOption)))
                {
                    if (pair.Value.IsEnabled(option))
                    {
                        saved.PaidTaler[option.ToString()] = pair.Value.PaidTaler(option);
                    }
                }

                s.AccommodationOptions.Add(saved);
            }
        }

        /// <summary>
        /// Restores hotels and venues, then replaces the build dates the restore's add calls recorded with the saved ones
        /// (none in an older save: "Before records"), then the options. Unknown kinds, designs and options are skipped.
        /// </summary>
        /// <summary>
        /// A saved hotel's layout (game-play-hotel-build-tool design D6): its shape and sections, or for a record from before
        /// format 47 (no shape) or with sections out of range, the Straight layout derived from its rooms.
        /// </summary>
        private static Mogul.Simulation.Accommodation.Hotels.HotelLayout RestoredLayout(HotelSnapshot h)
        {
            var max = Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.Get(h.DesignId).MaxSectionsPerWing;
            if (!string.IsNullOrEmpty(h.Shape) && Enum.TryParse<Mogul.Simulation.Accommodation.Hotels.HotelShape>(h.Shape, out var shape)
                && h.LeftSections >= 0 && h.LeftSections <= max && h.RightSections >= 0 && h.RightSections <= max)
            {
                return new Mogul.Simulation.Accommodation.Hotels.HotelLayout(h.DesignId, shape, h.LeftSections, h.RightSections);
            }

            return Mogul.Simulation.Accommodation.Hotels.HotelLayouts.Derive(h.DesignId, h.Rooms);
        }

        private void RestoreStructures(SaveSnapshot s)
        {
            foreach (var h in s.Hotels ?? new System.Collections.Generic.List<HotelSnapshot>())
            {
                if (Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.TryGet(h.DesignId, out _))
                {
                    var hotel = Hotels.Restore(h.Id, RestoredLayout(h), h.Rooms, Pos(h.Position), h.YawDegrees, h.FloorAltitude);
                    HotelBuilt?.Invoke(hotel); // the views draw it (no build date, no trees cleared)
                }
            }

            foreach (var v in s.Venues ?? new System.Collections.Generic.List<VenueSnapshot>())
            {
                if (Mogul.Simulation.Services.FoodAndDrink.VenueCatalogue.TryGet(v.DesignId, out _))
                {
                    var venue = Venues.Restore(v.Id, v.DesignId);
                    venue.Position = Pos(v.Position);
                    venue.YawDegrees = v.YawDegrees;
                    venue.FloorHeight = v.FloorHeight;
                }
            }

            BuildDates.Clear();
            foreach (var d in s.BuildDates ?? new System.Collections.Generic.List<BuildDateSnapshot>())
            {
                if (Enum.TryParse<StructureKind>(d.Kind, out var kind))
                {
                    BuildDates.Record(new StructureRef(kind, d.Id), d.GameSeconds);
                }
            }

            AccommodationOptions.Clear();
            foreach (var o in s.AccommodationOptions ?? new System.Collections.Generic.List<AccommodationOptionsSnapshot>())
            {
                if (!Enum.TryParse<StructureKind>(o.Kind, out var kind) || o.PaidTaler == null)
                {
                    continue;
                }

                var building = new StructureRef(kind, o.Id);
                foreach (var paid in o.PaidTaler)
                {
                    if (Enum.TryParse<AccommodationOption>(paid.Key, out var option) && CheckOption(building, option) == OptionChangeKind.Enabled)
                    {
                        AccommodationOptions.For(building).Enable(option, paid.Value);
                    }
                }
            }
        }

        private static Vec2 Pos(Unity.Mathematics.float2? p) => p.HasValue ? new Vec2 { X = p.Value.x, Y = p.Value.y } : null;

        private static Unity.Mathematics.float2? Pos(Vec2 v) => v == null ? (Unity.Mathematics.float2?)null : new Unity.Mathematics.float2(v.X, v.Y);

        /// <summary>Parking lots and the visitor simulation (format 10, game-play-visitor-spawning).</summary>
        private void CaptureVisitors(SaveSnapshot s)
        {
            foreach (var lot in ParkingLots.All)
            {
                s.ParkingLots.Add(new ParkingLotSnapshot { Id = lot.Id, Centre = new Vec2 { X = lot.Centre.x, Y = lot.Centre.y }, YawDegrees = lot.YawDegrees, Size = new Vec2 { X = lot.SizeM.x, Y = lot.SizeM.y }, Type = lot.TypeId });
            }

            Visitors.CaptureInto(s);
        }

        private void RestoreVisitors(SaveSnapshot s)
        {
            ParkingLots.Clear();
            foreach (var lot in s.ParkingLots ?? new System.Collections.Generic.List<ParkingLotSnapshot>())
            {
                // format 37 (game-play-parking-lot-upgrade 6.1): an older lot gets its type from its size
                var size = lot.Size == null ? (Unity.Mathematics.float2?)null : new Unity.Mathematics.float2(lot.Size.X, lot.Size.Y);
                var type = Mogul.Simulation.Visitors.ParkingLotTypes.Find(lot.Type)?.Id
                           ?? Mogul.Simulation.Visitors.ParkingLotTypes.ForOlderLot(size ?? Mogul.Simulation.Visitors.ParkingLotTypes.Small.DefaultSizeM).Id;
                ParkingLots.Restore(lot.Id, new Unity.Mathematics.float2(lot.Centre.X, lot.Centre.Y), lot.YawDegrees,
                    size, type);
            }

            Visitors.RestoreFrom(s);
            Visitors.FillMissingBudgets(g => BudgetsOf(Mogul.Simulation.Visitors.VisitorHomeKinds.StructureOf(g.HomeKind, g.HomeId)));
        }
    }
}