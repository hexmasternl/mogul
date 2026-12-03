using System.Collections;
using System.IO;
using Mogul.Presentation.Terrain;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>Starts a new game from the main menu and gives the tests the HUD (game-player-hud).</summary>
    public abstract class HudFixture : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        protected static HudController Hud => GameUi != null ? GameUi.Hud : null;

        protected static VisualElement HudRoot => GameUi.Root;

        protected IEnumerator NewGame(bool mobile = false)
        {
            Boot(mobile);
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null, "Game scene with the HUD");
            yield return Frames(2); // first layout pass
        }

        /// <summary>Renders the panel into a texture of this size that is cleared every frame, for pictures.</summary>
        protected RenderTexture UseClearedScreenSize(int width, int height)
        {
            // Depth 24 brings a stencil buffer: `overflow: hidden` on rounded panels masks with it, and without one
            // every child of a panel is clipped away in the picture.
            var texture = new RenderTexture(width, height, 24);
            App.Ui.Panel.targetTexture = texture;
            App.Ui.Panel.clearColor = true;
            App.Ui.Panel.colorClearValue = new Color(0.55f, 0.62f, 0.68f, 1f); // a neutral stand-in for the world
            return texture;
        }

        /// <summary>Writes what the panel shows to Logs/&lt;name&gt;.png for a person to look at.</summary>
        protected static void Capture(RenderTexture texture, string name)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", name + ".png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.Destroy(image);
        }

        protected static void AssertNoOverlap(Rect a, Rect b, string what) =>
            Assert.IsFalse(a.Overlaps(b), $"{what}: {a} overlaps {b}");
    }
}
