using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// The camera view as one line of text (navigation design §12), for Copy view in the read-out and Paste start view
    /// in the settings: <c>view focus=2048.00,700.00 heading=0.00 pitch=42.10 distance=350.00</c>. Invariant culture.
    /// </summary>
    public static class CameraViewText
    {
        public const string Prefix = "view";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string Format(CameraView view) => string.Format(Invariant,
            "view focus={0:F2},{1:F2} heading={2:F2} pitch={3:F2} distance={4:F2}",
            view.Focus.x, view.Focus.y, view.Heading, view.Pitch, view.Distance);

        /// <summary>Parses a line; on failure <paramref name="error"/> says what is wrong and the view is default.</summary>
        public static bool TryParse(string text, out CameraView view, out string error)
        {
            view = default;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "The text is empty.";
                return false;
            }

            var parts = text.Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts[0] != Prefix)
            {
                error = $"The text does not start with \"{Prefix}\".";
                return false;
            }

            var values = new Dictionary<string, string>();
            for (var i = 1; i < parts.Length; i++)
            {
                var at = parts[i].IndexOf('=');
                if (at <= 0)
                {
                    error = $"\"{parts[i]}\" is not key=value.";
                    return false;
                }

                var key = parts[i].Substring(0, at);
                if (values.ContainsKey(key))
                {
                    error = $"\"{key}\" is given twice.";
                    return false;
                }

                values[key] = parts[i].Substring(at + 1);
            }

            foreach (var key in values.Keys)
            {
                if (key != "focus" && key != "heading" && key != "pitch" && key != "distance")
                {
                    error = $"Unknown key \"{key}\".";
                    return false;
                }
            }

            if (!values.TryGetValue("focus", out var focusText))
            {
                error = "focus is missing.";
                return false;
            }

            var xz = focusText.Split(',');
            if (xz.Length != 2 || !Number(xz[0], out var x) || !Number(xz[1], out var z))
            {
                error = "focus must be x,z.";
                return false;
            }

            if (!Field(values, "heading", out var heading, out error) || !Field(values, "pitch", out var pitch, out error)
                || !Field(values, "distance", out var distance, out error))
            {
                return false;
            }

            if (distance <= 0f)
            {
                error = "distance must be above 0.";
                return false;
            }

            view = new CameraView(new float2(x, z), heading, pitch, distance);
            return true;
        }

        private static bool Field(Dictionary<string, string> values, string key, out float value, out string error)
        {
            error = null;
            value = 0f;
            if (!values.TryGetValue(key, out var text))
            {
                error = key + " is missing.";
                return false;
            }

            if (!Number(text, out value))
            {
                error = $"{key} is not a number: \"{text}\".";
                return false;
            }

            return true;
        }

        private static bool Number(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, Invariant, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
