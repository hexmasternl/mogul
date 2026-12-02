using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.UI.Shell
{
    /// <summary>The one place that changes scenes.</summary>
    public sealed class SceneNavigator
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Game";

        public string ActiveScene => SceneManager.GetActiveScene().name;

        public AsyncOperation LoadMainMenu() => SceneManager.LoadSceneAsync(MainMenuScene, LoadSceneMode.Single);

        public AsyncOperation LoadGame() => SceneManager.LoadSceneAsync(GameScene, LoadSceneMode.Single);
    }
}
