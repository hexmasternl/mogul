using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Visitors.Appearance
{
    /// <summary>
    /// The 20 visitor characters: per sex 7 skiers and 3 snowboarders (assets-visitor-characters design §1). Most
    /// snowboarders wear the baggy style, each sex has one-piece suits, and no two characters of one sex share both
    /// outfit style and headwear, so they read apart. Ids are saved: never rename or reorder them.
    /// </summary>
    public static class VisitorCharacterCatalogue
    {
        private static readonly VisitorCharacter[] Characters =
        {
            F(VisitorSport.Ski, 1, OutfitStyle.TwoPiece, VisitorHeadwear.Helmet),
            F(VisitorSport.Ski, 2, OutfitStyle.TwoPiece, VisitorHeadwear.Beanie),
            F(VisitorSport.Ski, 3, OutfitStyle.OnePiece, VisitorHeadwear.Helmet),
            F(VisitorSport.Ski, 4, OutfitStyle.OnePiece, VisitorHeadwear.Beanie),
            F(VisitorSport.Ski, 5, OutfitStyle.TwoPiece, VisitorHeadwear.Cap),
            F(VisitorSport.Ski, 6, OutfitStyle.TwoPiece, VisitorHeadwear.Hood),
            F(VisitorSport.Ski, 7, OutfitStyle.OnePiece, VisitorHeadwear.Hood),
            F(VisitorSport.Snowboard, 1, OutfitStyle.Baggy, VisitorHeadwear.Beanie),
            F(VisitorSport.Snowboard, 2, OutfitStyle.Baggy, VisitorHeadwear.Hood),
            F(VisitorSport.Snowboard, 3, OutfitStyle.Baggy, VisitorHeadwear.Helmet),
            M(VisitorSport.Ski, 1, OutfitStyle.TwoPiece, VisitorHeadwear.Helmet),
            M(VisitorSport.Ski, 2, OutfitStyle.TwoPiece, VisitorHeadwear.Beanie),
            M(VisitorSport.Ski, 3, OutfitStyle.TwoPiece, VisitorHeadwear.Cap),
            M(VisitorSport.Ski, 4, OutfitStyle.TwoPiece, VisitorHeadwear.Hood),
            M(VisitorSport.Ski, 5, OutfitStyle.OnePiece, VisitorHeadwear.Helmet),
            M(VisitorSport.Ski, 6, OutfitStyle.OnePiece, VisitorHeadwear.Beanie),
            M(VisitorSport.Ski, 7, OutfitStyle.Baggy, VisitorHeadwear.Helmet),
            M(VisitorSport.Snowboard, 1, OutfitStyle.Baggy, VisitorHeadwear.Beanie),
            M(VisitorSport.Snowboard, 2, OutfitStyle.Baggy, VisitorHeadwear.Cap),
            M(VisitorSport.Snowboard, 3, OutfitStyle.Baggy, VisitorHeadwear.Hood),
        };

        private static readonly Dictionary<string, VisitorCharacter> ById = BuildIndex();

        /// <summary>All 20 characters in a fixed order.</summary>
        public static IReadOnlyList<VisitorCharacter> All => Characters;

        /// <summary>The character with this id; throws for an unknown id.</summary>
        public static VisitorCharacter Get(string id)
        {
            if (id != null && ById.TryGetValue(id, out var character))
            {
                return character;
            }

            throw new ArgumentException($"Unknown visitor character '{id}'.", nameof(id));
        }

        /// <summary>Whether <paramref name="id"/> names a catalogue character.</summary>
        public static bool Contains(string id) => id != null && ById.ContainsKey(id);

        /// <summary>The characters of one sex and sport, in catalogue order.</summary>
        public static IReadOnlyList<VisitorCharacter> For(VisitorSex sex, VisitorSport sport)
        {
            var result = new List<VisitorCharacter>();
            foreach (var character in Characters)
            {
                if (character.Sex == sex && character.Sport == sport)
                {
                    result.Add(character);
                }
            }

            return result;
        }

        /// <summary>The id of character <paramref name="number"/> of a sex and sport, e.g. <c>visitor.female.snowboard.02</c>.</summary>
        public static string MakeId(VisitorSex sex, VisitorSport sport, int number) =>
            $"visitor.{(sex == VisitorSex.Female ? "female" : "male")}.{(sport == VisitorSport.Ski ? "ski" : "snowboard")}.{number:00}";

        private static VisitorCharacter F(VisitorSport sport, int number, OutfitStyle style, VisitorHeadwear headwear) =>
            new VisitorCharacter(MakeId(VisitorSex.Female, sport, number), VisitorSex.Female, sport, style, headwear);

        private static VisitorCharacter M(VisitorSport sport, int number, OutfitStyle style, VisitorHeadwear headwear) =>
            new VisitorCharacter(MakeId(VisitorSex.Male, sport, number), VisitorSex.Male, sport, style, headwear);

        private static Dictionary<string, VisitorCharacter> BuildIndex()
        {
            var index = new Dictionary<string, VisitorCharacter>(StringComparer.Ordinal);
            foreach (var character in Characters)
            {
                index.Add(character.Id, character);
            }

            return index;
        }
    }
}
