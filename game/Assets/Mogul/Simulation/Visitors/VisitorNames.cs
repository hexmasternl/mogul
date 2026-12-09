using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Visitor names and patience (visitor-arrivals "Visitors have a name", visitor-mood "Patience sets the accepted
    /// wait"). Both come from the visitor's appearance seed with their own hashes, so nothing is stored or drawn from
    /// the generator stream and the same visitor always has the same name and patience.
    /// </summary>
    public static class VisitorNames
    {
        public static readonly string[] Female =
        {
            "Lena", "Anna", "Marie", "Sophie", "Laura", "Julia", "Hannah", "Clara", "Emma", "Mia",
            "Lisa", "Nina", "Katharina", "Sabine", "Greta", "Ingrid", "Elena", "Franziska", "Lotte", "Johanna",
            "Petra", "Heidi", "Monika", "Eva", "Vera", "Alina", "Carla", "Chiara", "Giulia", "Martina",
            "Elsa", "Karin", "Maja", "Ida", "Paula", "Theresa", "Sandra", "Birgit", "Lea", "Anja",
        };

        public static readonly string[] Male =
        {
            "Lukas", "Jonas", "Felix", "Max", "Paul", "Leon", "Tobias", "Stefan", "Markus", "Andreas",
            "Florian", "Matthias", "Thomas", "Michael", "David", "Daniel", "Simon", "Jakob", "Moritz", "Fabian",
            "Hans", "Peter", "Klaus", "Martin", "Georg", "Franz", "Anton", "Niklas", "Elias", "Noah",
            "Luca", "Marco", "Matteo", "Johann", "Karl", "Erik", "Sven", "Bruno", "Rudi", "Emil",
        };

        /// <summary>The surname initials: A–Z without Q, X and Y.</summary>
        public const string Initials = "ABCDEFGHIJKLMNOPRSTUVWZ";

        private const uint FirstSalt = 0x6E616D31; // "nam1"
        private const uint InitialSalt = 0x6E616D32; // "nam2"
        private const uint PatienceSalt = 0x70617469; // "pati"

        /// <summary>The first name of a visitor of <paramref name="sex"/> with <paramref name="seed"/>.</summary>
        public static string FirstName(VisitorSex sex, ulong seed)
        {
            var list = sex == VisitorSex.Female ? Female : Male;
            return list[(int)(Hash(seed, FirstSalt) % (uint)list.Length)];
        }

        /// <summary>The surname initial, such as 'K'.</summary>
        public static char Initial(ulong seed) => Initials[(int)(Hash(seed, InitialSalt) % (uint)Initials.Length)];

        /// <summary>The display name, such as "Lena K.".</summary>
        public static string NameOf(VisitorSex sex, ulong seed) => FirstName(sex, seed) + " " + Initial(seed) + ".";

        /// <summary>Patience 20–90 from the seed (visitor-mood; solo visitors get <see cref="SoloBonus"/> more).</summary>
        public static byte PatienceOf(ulong seed) => (byte)(20 + Hash(seed, PatienceSalt) % 71u);

        public const int SoloBonus = 10;

        /// <summary>Patience when the visitor travels alone: +10, capped at 100.</summary>
        public static byte WithSoloBonus(byte patience) => (byte)math.min(100, patience + SoloBonus);

        /// <summary>A patience drawn for a visitor loaded from a save without one: from the visitor id (older saves have no seed-bound value).</summary>
        public static byte PatienceForId(int visitorId) => PatienceOf((ulong)visitorId * 0x9E3779B97F4A7C15UL);

        private static uint Hash(ulong seed, uint salt) => math.hash(new uint3((uint)seed, (uint)(seed >> 32), salt));
    }
}
