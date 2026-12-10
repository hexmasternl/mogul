using System;
using Mogul.Simulation.Views;

namespace Mogul.Simulation.Research
{
    /// <summary>
    /// What research tells the player (game-play-research-panel design §7): an Info notification per invention, with
    /// Show in build menu when it unlocks a buildable item, and one Warning when research pauses for lack of money,
    /// with Open Research.
    /// </summary>
    public sealed partial class ResearchSystem : INotificationFeed
    {
        /// <summary>The first id research notifications use (visitors start at 2,000,000).</summary>
        public const long FirstNotificationId = 3_000_000;

        public const string ShortOfMoneyTitle = "Research paused: not enough money";

        public const string ShowInBuildMenuLabel = "Show in build menu";

        public const string OpenResearchLabel = "Open Research";

        public event Action<Notification> Raised;

        /// <summary>The next notification id (saved, so ids stay unique after loading).</summary>
        public long NextNotificationId { get; set; } = FirstNotificationId;

        /// <summary>The game time stamped on notifications; the session sets it before each day change.</summary>
        public double NotificationTime { get; set; }

        public static string InventedTitle(ResearchProject project) => project.Name + " invented";

        public static string InventedMessage(ResearchProject project) =>
            project.Unlocks.Count > 0
                ? $"Research finished: {(project.UnlocksText.Length > 0 ? "the " + project.UnlocksText : project.Name)} can now be built. Find it in the build menu."
                : $"Research finished: {project.Name} is now in use.";

        public static string ShortOfMoneyMessage(long instalmentTaler) =>
            $"The research instalment of Tl {instalmentTaler.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-GB"))} could not be paid, so no research points were earned. Research resumes by itself on the first day the balance covers it.";

        private void RaiseInvented(ResearchProject project)
        {
            var hasItem = project.Unlocks.Count > 0;
            Raise(new Notification(NextNotificationId++, NotificationSeverity.Info, InventedTitle(project), InventedMessage(project),
                NotificationTime, null, hasItem ? ShowInBuildMenuLabel : null, hasItem ? NotificationActions.ShowInBuildMenu : null));
        }

        /// <summary>"New research available: A, B" (game-play-research-parallel-projects design §3).</summary>
        public static string NewResearchTitle(System.Collections.Generic.IReadOnlyList<ResearchProject> projects) =>
            "New research available: " + JoinNames(projects);

        public static string NewResearchMessage(System.Collections.Generic.IReadOnlyList<ResearchProject> projects) =>
            $"You can now research {JoinNames(projects)}. Switch {(projects.Count == 1 ? "it" : "them")} on in the Research panel.";

        private static string JoinNames(System.Collections.Generic.IReadOnlyList<ResearchProject> projects)
        {
            var names = new string[projects.Count];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = projects[i].Name;
            }

            return string.Join(", ", names);
        }

        private void RaiseNewResearch(System.Collections.Generic.IReadOnlyList<ResearchProject> projects) =>
            Raise(new Notification(NextNotificationId++, NotificationSeverity.Info, NewResearchTitle(projects), NewResearchMessage(projects),
                NotificationTime, null, OpenResearchLabel, NotificationActions.OpenResearch));

        private void RaiseShortOfMoney(long instalmentTaler) =>
            Raise(new Notification(NextNotificationId++, NotificationSeverity.Warning, ShortOfMoneyTitle, ShortOfMoneyMessage(instalmentTaler),
                NotificationTime, null, OpenResearchLabel, NotificationActions.OpenResearch));

        private void Raise(Notification notification) => Raised?.Invoke(notification);
    }
}
