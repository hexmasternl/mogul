namespace Mogul.UI.MainMenu
{
    /// <summary>Formats the game version for the main menu: "v0.3.1", or "v0.0.0-dev" when there is none.</summary>
    public static class VersionText
    {
        public const string DevelopmentVersion = "0.0.0-dev";

        public static string Format(string version)
        {
            var v = (version ?? string.Empty).Trim();
            if (v.Length > 0 && (v[0] == 'v' || v[0] == 'V'))
            {
                v = v.Substring(1);
            }

            return "v" + (v.Length == 0 ? DevelopmentVersion : v);
        }
    }
}
