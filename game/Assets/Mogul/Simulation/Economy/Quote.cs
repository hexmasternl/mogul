using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>What one labelled part of a quote pays for (game-play-economy design §3).</summary>
    public enum QuotePartKind
    {
        /// <summary>A lift's two stations.</summary>
        Stations,

        /// <summary>A lift's line, per whole metre.</summary>
        Line,

        /// <summary>A hotel's or apartment's design.</summary>
        Building,

        /// <summary>A terrain edit's earth moved and ground reshaped.</summary>
        Earthworks,

        /// <summary>Trees and rocks removed.</summary>
        Clearing,

        /// <summary>An accommodation option (sauna, pool, ski room, ...).</summary>
        Option,

        /// <summary>A slope's preparation and markers, per whole metre of centre line.</summary>
        Slope,

        /// <summary>A mountain area's land and permit price (game-play-area-unlocks).</summary>
        Land,
    }

    /// <summary>One labelled part of a <see cref="Quote"/>.</summary>
    public readonly struct QuotePart : IEquatable<QuotePart>
    {
        public QuotePart(QuotePartKind kind, long taler)
        {
            Kind = kind;
            Taler = taler;
        }

        public QuotePartKind Kind { get; }

        public long Taler { get; }

        public bool Equals(QuotePart other) => Kind == other.Kind && Taler == other.Taler;

        public override bool Equals(object obj) => obj is QuotePart other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ Taler.GetHashCode();
    }

    /// <summary>
    /// The price of one build preview (build-costs spec): a total in whole Taler and the labelled parts it is made of,
    /// plus the trees and rocks it clears. A tool shows it; the session charges exactly its total on confirm.
    /// </summary>
    public sealed class Quote : IEquatable<Quote>
    {
        public static readonly Quote Free = new Quote(Array.Empty<QuotePart>(), 0, 0);

        public Quote(IReadOnlyList<QuotePart> parts, int trees, int rocks)
        {
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            Trees = trees;
            Rocks = rocks;
            long total = 0;
            foreach (var part in parts)
            {
                total += part.Taler;
            }

            TotalTaler = total;
        }

        public long TotalTaler { get; }

        public IReadOnlyList<QuotePart> Parts { get; }

        /// <summary>Trees the build removes (priced in the clearing part).</summary>
        public int Trees { get; }

        /// <summary>Boulders and rock outcrops the build removes (priced in the clearing part).</summary>
        public int Rocks { get; }

        /// <summary>The amount of one part, 0 when the quote has none of that kind.</summary>
        public long PartTaler(QuotePartKind kind)
        {
            long sum = 0;
            foreach (var part in Parts)
            {
                if (part.Kind == kind)
                {
                    sum += part.Taler;
                }
            }

            return sum;
        }

        public bool Equals(Quote other)
        {
            if (other is null || other.TotalTaler != TotalTaler || other.Parts.Count != Parts.Count || other.Trees != Trees || other.Rocks != Rocks)
            {
                return false;
            }

            for (var i = 0; i < Parts.Count; i++)
            {
                if (!Parts[i].Equals(other.Parts[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => obj is Quote other && Equals(other);

        public override int GetHashCode() => TotalTaler.GetHashCode();

        public override string ToString() => $"Tl {TotalTaler} ({string.Join(", ", Parts)})";
    }
}
