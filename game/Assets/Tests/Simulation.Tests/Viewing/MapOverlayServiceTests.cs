using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Viewing;
using NUnit.Framework;

namespace Mogul.Tests.Viewing
{
    /// <summary>The overlay registry and the one-at-a-time rule (game-ui-map-overlays 1.1, design §1).</summary>
    public sealed class MapOverlayServiceTests
    {
        /// <summary>An overlay that records its calls.</summary>
        public sealed class FakeOverlay : IMapOverlay
        {
            public FakeOverlay(string id, List<string> log)
            {
                Id = id;
                Log = log;
            }

            public string Id { get; }
            public string Title => Id;
            public string IconClass => "hud-icon--info";
            public bool IsAvailable { get; set; } = true;
            public IReadOnlyList<OverlayBand> Legend => OverlayLegends.Steepness;
            public List<string> Log { get; }
            public bool On { get; private set; }
            public int Refreshes { get; private set; }

            public void Activate()
            {
                On = true;
                Log.Add("+" + Id);
            }

            public void Deactivate()
            {
                On = false;
                Log.Add("-" + Id);
            }

            public void Refresh(float realDeltaTime) => Refreshes++;
        }

        private List<string> _log;
        private MapOverlayService _service;
        private FakeOverlay _a;
        private FakeOverlay _b;
        private FakeOverlay _c;

        [SetUp]
        public void SetUp()
        {
            _log = new List<string>();
            _service = new MapOverlayService();
            _a = new FakeOverlay("a", _log);
            _b = new FakeOverlay("b", _log);
            _c = new FakeOverlay("c", _log);
            _service.Register(_a);
            _service.Register(_b);
            _service.Register(_c);
        }

        [Test]
        public void TurningBOn_WhileAIsOn_DeactivatesAFirst()
        {
            Assert.IsTrue(_service.SetActive("a"));
            _log.Clear();
            var changes = 0;
            _service.ActiveChanged += () => changes++;
            Assert.IsTrue(_service.SetActive("b"));
            CollectionAssert.AreEqual(new[] { "-a", "+b" }, _log);
            Assert.AreSame(_b, _service.Active);
            Assert.IsFalse(_a.On);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void SettingTheActiveIdAgain_TurnsItOff()
        {
            _service.SetActive("a");
            _service.SetActive("a");
            Assert.IsNull(_service.Active);
            Assert.IsFalse(_a.On);
            _service.SetActive("b");
            _service.SetActive(null);
            Assert.IsNull(_service.Active);
        }

        [Test]
        public void AnOverrideOverA_RestoresAOnPop()
        {
            _service.SetActive("a");
            Assert.IsTrue(_service.PushOverride("b"));
            Assert.AreSame(_b, _service.Active, "the override shows as active");
            Assert.IsTrue(_service.IsOverriding);
            _service.PopOverride();
            Assert.AreSame(_a, _service.Active);
            Assert.IsFalse(_service.IsOverriding);
        }

        [Test]
        public void AnOverrideWithNothingOn_LeavesNothingOnAfterPop()
        {
            _service.PushOverride("b");
            _service.PopOverride();
            Assert.IsNull(_service.Active);
        }

        [Test]
        public void AnOverride_WhereThePlayerThenPicksC_LeavesCOnAfterPop()
        {
            _service.SetActive("a");
            _service.PushOverride("b");
            _service.SetActive("c");
            Assert.IsFalse(_service.IsOverriding, "the player's choice ends the override");
            _service.PopOverride();
            Assert.AreSame(_c, _service.Active);
        }

        [Test]
        public void AnUnavailableOverlay_CannotBeActivated()
        {
            _b.IsAvailable = false;
            Assert.IsFalse(_service.SetActive("b"));
            Assert.IsFalse(_service.PushOverride("b"));
            Assert.IsNull(_service.Active);
            Assert.IsFalse(_service.SetActive("nope"));
        }

        [Test]
        public void AnOverlayThatStopsBeingAvailable_IsTurnedOffOnTheNextTick_AndTheActiveOneIsRefreshed()
        {
            _service.SetActive("a");
            _service.Tick(0.1f);
            Assert.AreEqual(1, _a.Refreshes);
            _a.IsAvailable = false;
            _service.Tick(0.1f);
            Assert.IsNull(_service.Active);
            Assert.IsFalse(_a.On);
        }

        [Test]
        public void BuiltInOverlays_KeepTheirButtonOrder_AndOthersFollowThem()
        {
            var service = new MapOverlayService();
            foreach (var id in new[] { "avalanche", MapOverlayIds.LockedAreas, MapOverlayIds.QueueTimes, MapOverlayIds.Steepness, MapOverlayIds.GuestDensity, MapOverlayIds.SnowDepth })
            {
                service.Register(new FakeOverlay(id, _log));
            }

            CollectionAssert.AreEqual(MapOverlayIds.BuiltIn.Concat(new[] { "avalanche" }), service.Overlays.Select(o => o.Id));
        }

        [Test]
        public void ReplacingTheActiveOverlay_TurnsItOffFirst_AndUnregisterRemovesIt()
        {
            _service.SetActive("a");
            _service.Register(new FakeOverlay("a", _log));
            Assert.IsNull(_service.Active);
            Assert.AreEqual(3, _service.Overlays.Count);
            _service.SetActive("b");
            Assert.IsTrue(_service.Unregister("b"));
            Assert.IsNull(_service.Active);
            Assert.AreEqual(2, _service.Overlays.Count);
        }

        [Test]
        public void Reset_TurnsTheCurrentOverlayOff_AndTheNextSceneGetsAFreshService()
        {
            MapOverlayService.Reset();
            var first = MapOverlayService.Current;
            var overlay = new FakeOverlay("a", _log);
            first.Register(overlay);
            first.SetActive("a");
            MapOverlayService.Reset();
            Assert.IsFalse(overlay.On, "never saved: the overlay goes off with the scene");
            Assert.IsFalse(MapOverlayService.HasCurrent);
            Assert.AreNotSame(first, MapOverlayService.Current);
            MapOverlayService.Reset();
        }

        [Test]
        public void TheOverlayTokenColours_MatchTheUssTokens_DayAndNight()
        {
            var uss = File.ReadAllText(Path.Combine(ProjectPaths.MogulAssets, "UI", "Tokens", "mogul-tokens.uss"));
            var night = uss.IndexOf(".theme-night", System.StringComparison.Ordinal);
            foreach (var pair in OverlayTokens.Values)
            {
                Assert.AreEqual(pair.Value.Day, Token(uss.Substring(0, night), pair.Key), pair.Key + " (Day)");
                Assert.AreEqual(pair.Value.Night, Token(uss.Substring(night), pair.Key), pair.Key + " (Night)");
            }
        }

        private static uint Token(string uss, string name)
        {
            var match = Regex.Match(uss, "--color-" + Regex.Escape(name) + @":\s*#([0-9a-fA-F]{6})");
            Assert.IsTrue(match.Success, "token " + name);
            return System.Convert.ToUInt32(match.Groups[1].Value, 16);
        }
    }
}
