using System.Collections;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The money pill flashes ember when money comes in, at most once a second (game-player-hud 3.2).</summary>
    public sealed class HudIncomeFlashTests : HudFixture
    {
        private FakeStatusSource _source;

        private IEnumerator NewGameWithFakeSource()
        {
            yield return NewGame();
            _source = new FakeStatusSource();
            Hud.UseStatus(_source);
            yield return new WaitForSecondsRealtime(1.1f); // past any flash the first read could start
        }

        private VisualElement Body => Hud.MoneyPill.Q(className: "hud-pill__body");

        [UnityTest]
        public IEnumerator Increase_FlashesEmber_AndEndsWithinASecond()
        {
            yield return NewGameWithFakeSource();
            var normal = Body.resolvedStyle.backgroundColor;
            var flashes = Hud.Money.Flashes;
            var start = Time.realtimeSinceStartup;
            _source.Current = _source.Current.WithBalance(1_000_120);

            while (!Hud.Money.IsFlashing && Time.realtimeSinceStartup - start < 1f)
            {
                yield return null;
            }

            Assert.IsTrue(Hud.Money.IsFlashing, "the flash starts");
            Assert.AreEqual(flashes + 1, Hud.Money.Flashes);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.AreNotEqual(normal, Body.resolvedStyle.backgroundColor, "the pill turns ember");

            while (Hud.Money.IsFlashing && Time.realtimeSinceStartup - start < 2f)
            {
                yield return null;
            }

            var flashed = Time.realtimeSinceStartup - start;
            Assert.IsFalse(Hud.Money.IsFlashing);
            Assert.Less(flashed, 1f, "the flash class goes within one second of the sale");
            yield return new WaitForSecondsRealtime(0.3f); // the 200 ms fade back
            Assert.AreEqual(normal, Body.resolvedStyle.backgroundColor, "back to the normal colour");
        }

        [UnityTest]
        public IEnumerator TwoIncreasesCloseTogether_FlashOnce()
        {
            yield return NewGameWithFakeSource();
            var flashes = Hud.Money.Flashes;
            _source.Current = _source.Current.WithBalance(1_000_100);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual("Tl 1,000,100", Hud.Money.Value.Text);
            _source.Current = _source.Current.WithBalance(1_000_200);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual("Tl 1,000,200", Hud.Money.Value.Text, "the figure still updates");
            Assert.AreEqual(flashes + 1, Hud.Money.Flashes, "one flash for both");
        }

        [UnityTest]
        public IEnumerator Decrease_DoesNotFlash()
        {
            yield return NewGameWithFakeSource();
            var flashes = Hud.Money.Flashes;
            _source.Current = _source.Current.WithBalance(900_000);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual("Tl 900,000", Hud.Money.Value.Text);
            Assert.AreEqual(flashes, Hud.Money.Flashes);
            Assert.IsFalse(Hud.Money.IsFlashing);
        }
    }
}
