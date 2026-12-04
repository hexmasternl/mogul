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
                s.Hotels.Add(new HotelSnapshot { Id = h.Id, DesignId = h.DesignId, Rooms = h.Rooms });
            }

            foreach (var v in Venues.All)
            {
                s.Venues.Add(new VenueSnapshot { Id = v.Id, DesignId = v.DesignId });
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
        private void RestoreStructures(SaveSnapshot s)
        {
            foreach (var h in s.Hotels ?? new System.Collections.Generic.List<HotelSnapshot>())
            {
                if (Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.TryGet(h.DesignId, out _))
                {
                    Hotels.Restore(h.Id, h.DesignId, h.Rooms);
                }
            }

            foreach (var v in s.Venues ?? new System.Collections.Generic.List<VenueSnapshot>())
            {
                if (Mogul.Simulation.Services.FoodAndDrink.VenueCatalogue.TryGet(v.DesignId, out _))
                {
                    Venues.Restore(v.Id, v.DesignId);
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
    }
}
