using System.Collections;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Terrain.Generation;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// game-art-detail-nature tasks 6.3 and 6.5: the small cover is drawn with the trees, tints with its host when the
    /// clearing highlight shows the host, and hides when its host is cleared. Every build (slope, building, lift,
    /// flatten) and a loaded save clear cover through <see cref="BaseMapLoader.RemoveTrees"/> and
    /// <see cref="BaseMapLoader.RemoveRocks"/>, so this guards them all.
    /// </summary>
    public sealed class SmallCoverPlayTests : MogulUiFixture
    {
        private const float HostMatch = 0.25f;

        private static BaseMapLoader Loader => UnityEngine.Object.FindAnyObjectByType<BaseMapLoader>();

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            yield return LeaveToEmptyScene();
        }

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && CameraRig.Current != null, "Game scene with the camera rig");
            yield return Frames(3);
        }

        private static int HostIndex(System.Collections.Generic.IReadOnlyList<float2> hosts, float2 position)
        {
            for (var i = 0; i < hosts.Count; i++)
            {
                if (math.distance(hosts[i], position) <= HostMatch)
                {
                    return i;
                }
            }

            return -1;
        }

        [UnityTest]
        public IEnumerator SmallCover_TintsWithItsHost_AndHidesWhenTheHostIsCleared([Values(false, true)] bool rockHost)
        {
            yield return NewGame();
            var loader = Loader;
            var trees = loader.Trees;
            Assert.Greater(trees.SmallCoverCount, 0, "the base map's small cover is drawn");
            Assert.AreEqual(0, trees.HiddenSmallCover, "nothing is cleared in a new game");

            var items = loader.Map.LoadSmallCover();
            var cover = loader.Map.BuildCover();
            var hosts = rockHost ? cover.Rocks.Select(r => r.Position).ToList() : cover.Trees.Select(t => t.Position).ToList();

            var item = -1;
            var host = -1;
            for (var i = 0; i < items.Count && host < 0; i++)
            {
                if (items[i].HostIsRock != rockHost)
                {
                    continue;
                }

                host = HostIndex(hosts, items[i].Host);
                item = i;
            }

            Assert.GreaterOrEqual(host, 0, "a small-cover item stands next to a cover " + (rockHost ? "rock" : "tree"));
            Assert.IsFalse(trees.IsSmallCoverHidden(item));

            var one = new[] { host };
            loader.HighlightCover(rockHost ? null : one, rockHost ? one : null);
            yield return null;
            Assert.GreaterOrEqual(trees.HighlightedSmallCover, 1, "the clearing highlight tints the host's small cover");

            loader.HighlightCover(null, null);
            Assert.AreEqual(0, trees.HighlightedSmallCover);

            var removed = rockHost ? loader.RemoveRocks(one) : loader.RemoveTrees(one);
            yield return null;
            Assert.AreEqual(1, removed);
            Assert.IsTrue(trees.IsSmallCoverHidden(item), "small cover next to a removed host is hidden");
            Assert.Greater(trees.HiddenSmallCover, 0);
            Assert.LessOrEqual(trees.VisibleSmallCover, trees.SmallCoverCount - trees.HiddenSmallCover);
        }
    }
}
