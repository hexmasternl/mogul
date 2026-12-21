using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The scenario outcome in the Game scene (game-play-new-game-setup 4.4): when the session says the scenario was won
    /// or lost (the game already paused), the outcome panel opens; Keep playing clears the deadline, Try again starts the
    /// same scenario anew under a slug-unique version of the resort name, Main menu saves and leaves. A lost save raises
    /// the same event when it loads, so it opens on the lose screen.
    /// </summary>
    public sealed partial class GameSceneController
    {
        private GameSession _scenarioGame;

        /// <summary>The win/lose screen.</summary>
        public ScenarioOutcomePanel ScenarioOutcome { get; private set; }

        private void SetUpScenarioOutcome()
        {
            ScenarioOutcome = new ScenarioOutcomePanel(_document.rootVisualElement);
            ScenarioOutcome.KeepPlaying += KeepPlayingScenario;
            ScenarioOutcome.TryAgain += TryScenarioAgain;
            ScenarioOutcome.MainMenu += ReturnToMainMenu;
        }

        private void UseScenarioOutcome(GameSession game)
        {
            if (_scenarioGame != null)
            {
                _scenarioGame.ScenarioEnded -= OnScenarioEnded;
            }

            _scenarioGame = game;
            ScenarioOutcome?.Close();
            if (game != null)
            {
                game.ScenarioEnded += OnScenarioEnded;
            }
        }

        private void OnScenarioEnded(ScenarioSystem scenario)
        {
            Milestones?.Close();
            ScenarioOutcome?.Show(scenario, _game != null ? _game.Calendar.LocalDateTime : System.DateTime.MinValue);
        }

        /// <summary>Keep playing: the panel closes, the game stays paused with no deadline, the Goals panel shows the scenario won.</summary>
        private void KeepPlayingScenario()
        {
            _game?.Scenario?.KeepPlaying();
            ScenarioOutcome.Close();
        }

        /// <summary>Try again: a new game of the same scenario from its start state, named "Alpenrose 2" (the first free slug).</summary>
        private void TryScenarioAgain()
        {
            var entry = _game?.ScenarioEntry;
            if (entry == null || _leaving)
            {
                return;
            }

            var taken = new HashSet<string>(_app?.SaveCatalog?.Slugs ?? Enumerable.Empty<string>()) { _game.Resort.Slug };
            Mogul.Simulation.Terrain.MapChoice.Pending = entry.MapId;
            GameSetupChoice.Pending = entry.NewSetup();
            GameSetupChoice.PendingResortName = RetryName(_game.Resort.Name, taken);
            _leaving = true;
            _app.Navigator.LoadGame();
        }

        /// <summary>"Alpenrose" → "Alpenrose 2" (or 3, …): the first suffix whose slug is not taken.</summary>
        public static string RetryName(string name, ICollection<string> takenSlugs)
        {
            var baseName = ResortName.Normalise(name);
            for (var n = 2; n < 1000; n++)
            {
                var candidate = baseName + " " + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (ResortName.Validate(candidate) == ResortNameIssue.Ok && !takenSlugs.Contains(ResortSlug.From(candidate)))
                {
                    return candidate;
                }
            }

            return baseName;
        }
    }
}
