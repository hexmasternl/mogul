namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>
    /// How a hotel's price grows with its layout (build-costs "Building price includes clearing", game-play-hotel-build-tool
    /// design D4): the price list entry is the smallest layout's cost, and both the build cost and the running cost scale
    /// by rooms ÷ the smallest layout's rooms. A per-section price entry would replace only this class.
    /// </summary>
    public static class HotelPricing
    {
        /// <summary>The rooms of the design's smallest layout (no sections): guest floors × 6.</summary>
        public static int SmallestRooms(in HotelDesign design) =>
            design.GuestFloors * (2 * HotelCapacity.EndCapRooms + HotelCapacity.EntranceRooms);

        /// <summary>The cost factor of <paramref name="layout"/>: 1 for no sections, 3 for a Small with 3 sections.</summary>
        public static double Factor(in HotelLayout layout) => Factor(layout.Design, HotelCapacity.Rooms(layout));

        /// <summary>The cost factor of a hotel of <paramref name="design"/> with <paramref name="rooms"/> rooms (old saves keep their rooms).</summary>
        public static double Factor(in HotelDesign design, int rooms)
        {
            var smallest = SmallestRooms(design);
            return smallest <= 0 || rooms <= 0 ? 1.0 : rooms / (double)smallest;
        }
    }
}
