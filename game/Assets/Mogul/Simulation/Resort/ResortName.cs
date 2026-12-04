using System.Globalization;
using System.Text;

namespace Mogul.Simulation.Resort
{
    /// <summary>Why a resort name cannot be used.</summary>
    public enum ResortNameIssue
    {
        Ok,
        Empty,
        TooLong,
    }

    /// <summary>
    /// The resort name rules (resort-identity spec, design §2): trimmed, whitespace runs collapsed, control
    /// characters removed, and 1 to <see cref="MaxLength"/> user-perceived characters long.
    /// </summary>
    public static class ResortName
    {
        public const int MaxLength = 40;

        public const string Default = "New Resort";

        public static string Normalise(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(name.Length);
            var pendingSpace = false;
            foreach (var c in name)
            {
                if (char.IsWhiteSpace(c))
                {
                    pendingSpace = builder.Length > 0;
                    continue;
                }

                if (char.IsControl(c))
                {
                    continue;
                }

                if (pendingSpace)
                {
                    builder.Append(' ');
                    pendingSpace = false;
                }

                builder.Append(c);
            }

            return builder.ToString();
        }

        /// <summary>User-perceived characters (text elements), so an accented letter or an emoji counts as one.</summary>
        public static int Length(string name) => string.IsNullOrEmpty(name) ? 0 : new StringInfo(name).LengthInTextElements;

        /// <summary>Validates a name after normalising it.</summary>
        public static ResortNameIssue Validate(string name)
        {
            var normalised = Normalise(name);
            var length = Length(normalised);
            if (length == 0)
            {
                return ResortNameIssue.Empty;
            }

            return length > MaxLength ? ResortNameIssue.TooLong : ResortNameIssue.Ok;
        }
    }
}
