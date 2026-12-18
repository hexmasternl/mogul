using System;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Time;
using NUnit.Framework;

namespace Mogul.Tests.Lighting
{
    /// <summary>The night-light rule (building-night-lights spec, game-play-building-night-lights task 1.1).</summary>
    public sealed class NightLightRulesTests
    {
        private static readonly NightLightClass[] LitClasses =
        {
            NightLightClass.Accommodation, NightLightClass.ValleyVenue, NightLightClass.ValleyDancing, NightLightClass.MountainVenue,
        };

        private static readonly uint[] Buildings = Enumerable.Range(1, 40).Select(i => NightLightRules.BuildingSeed(1, i)).ToArray();

        private static readonly float[] Windows = Enumerable.Range(1, 200).Select(i => (i * 317 % 65536) / 65536f).ToArray();

        private static float Sun(DateTime local, bool summerTime = false) => (float)SunPosition.At(local, summerTime).ElevationDeg;

        private static float Hours(DateTime local) => NightLightRules.HoursSinceNoon(local);

        private static float Level(NightLightClass c, uint building, float window, DateTime local, bool summerTime = false) =>
            NightLightRules.Level(c, building, window, Sun(local, summerTime), Hours(local));

        private static float LitShare(NightLightClass c, uint building, DateTime local) =>
            Windows.Count(w => Level(c, building, w, local) > 0.5f) / (float)Windows.Length;

        [Test]
        public void Midday_NoBuildingShowsALitWindow()
        {
            var noon = new DateTime(2026, 11, 1, 12, 0, 0);
            foreach (var c in LitClasses)
            {
                Assert.That(Buildings.All(b => Windows.All(w => Level(c, b, w, noon) == 0f)), c.ToString());
            }
        }

        [Test]
        public void MidwinterEvening_EveryLitBuildingShowsLitWindows()
        {
            var evening = new DateTime(2026, 12, 21, 17, 30, 0);
            Assert.That(Sun(evening), Is.LessThan(-5.5f), "the sun is below the whole switch-on band");
            foreach (var c in LitClasses)
            {
                Assert.That(Buildings.All(b => Windows.Any(w => Level(c, b, w, evening) > 0.99f)), c.ToString());
            }
        }

        [Test]
        public void SpringEvening_NoLitWindowWhileTheSunIsUp()
        {
            var evening = new DateTime(2027, 3, 28, 19, 30, 0);
            Assert.That(Sun(evening, summerTime: true), Is.GreaterThan(0f));
            foreach (var c in LitClasses)
            {
                Assert.That(Buildings.All(b => Windows.All(w => Level(c, b, w, evening, true) == 0f)), c.ToString());
            }
        }

        [Test]
        public void Morning_NoLitWindowOnceTheSunIsAboveTheHorizon()
        {
            var t = new DateTime(2026, 12, 1, 6, 0, 0);
            while (Sun(t) <= 0f)
            {
                t = t.AddMinutes(1);
            }

            foreach (var c in LitClasses)
            {
                Assert.That(Buildings.All(b => Windows.All(w => Level(c, b, w, t) == 0f)), c.ToString());
            }
        }

        [Test]
        public void EveningFacade_ApartmentHasLitAndUnlitWindows_About70Percent()
        {
            var evening = new DateTime(2026, 11, 1, 20, 0, 0);
            foreach (var b in Buildings)
            {
                var share = LitShare(NightLightClass.Accommodation, b, evening);
                Assert.That(share, Is.GreaterThan(0.5f).And.LessThan(0.8f), "lit and unlit windows on every facade");
            }

            Assert.That(Buildings.Average(b => LitShare(NightLightClass.Accommodation, b, evening)), Is.LessThanOrEqualTo(0.7f));
        }

        [Test]
        public void AfterMidnight_About20PercentOfAccommodationWindowsAreLit()
        {
            var night = new DateTime(2026, 11, 2, 1, 0, 0);
            var mean = Buildings.Average(b => LitShare(NightLightClass.Accommodation, b, night));
            Assert.That(mean, Is.EqualTo(0.2f).Within(0.05f));
            Assert.That(Buildings.All(b => LitShare(NightLightClass.Accommodation, b, night) < 0.3f));
        }

        [Test]
        public void MountainHutAfterTheSkiDay_IsDarkAt1930()
        {
            var hut = VenueCatalogue.All.Single(d => d.Id == "venue.restaurant.alpine-hut");
            Assert.That(hut.LightClass, Is.EqualTo(NightLightClass.MountainVenue));
            var t = new DateTime(2026, 12, 1, 19, 30, 0);
            Assert.That(Buildings.All(b => Windows.All(w => Level(hut.LightClass, b, w, t) == 0f)));
        }

        [Test]
        public void VillagePubLateEvening_LitAt2200_DarkAt2330()
        {
            var pub = VenueCatalogue.All.Single(d => d.Id == "venue.bar.village-pub");
            Assert.That(pub.LightClass, Is.EqualTo(NightLightClass.ValleyVenue));
            var lit = new DateTime(2026, 12, 1, 22, 0, 0);
            var dark = new DateTime(2026, 12, 1, 23, 30, 0);
            Assert.That(Buildings.All(b => Windows.All(w => Level(pub.LightClass, b, w, lit) == 1f)), "all windows lit while open");
            Assert.That(Buildings.All(b => Windows.All(w => Level(pub.LightClass, b, w, dark) == 0f)));
        }

        [Test]
        public void NightclubAfterMidnight_LitAt0100_DarkAt0330()
        {
            var club = VenueCatalogue.All.Single(d => d.Id == "venue.dancing.nightclub");
            Assert.That(club.LightClass, Is.EqualTo(NightLightClass.ValleyDancing));
            var lit = new DateTime(2026, 12, 2, 1, 0, 0);
            var dark = new DateTime(2026, 12, 2, 3, 30, 0);
            Assert.That(Buildings.All(b => Windows.All(w => Level(club.LightClass, b, w, lit) == 1f)));
            Assert.That(Buildings.All(b => Windows.All(w => Level(club.LightClass, b, w, dark) == 0f)));
        }

        [Test]
        public void Catalogues_GiveEveryDesignItsLightClass()
        {
            foreach (var d in VenueCatalogue.All)
            {
                var expected = d.PlacementClass == VenuePlacementClass.Mountain ? NightLightClass.MountainVenue
                    : d.Kind == VenueKind.Dancing ? NightLightClass.ValleyDancing : NightLightClass.ValleyVenue;
                Assert.That(d.LightClass, Is.EqualTo(expected), d.Id);
            }

            Mogul.Simulation.Accommodation.AccommodationDesign apartment = ApartmentCatalogue.All[0];
            Assert.That(apartment.LightClass, Is.EqualTo(NightLightClass.Accommodation));
        }

        [Test]
        public void DuskAcrossTheVillage_TenBuildingsSwitchOnAtDifferentElevations()
        {
            var tuning = NightLightTuning.Default;
            var elevations = Buildings.Take(10).Select(b => NightLightRules.BuildingSwitchElevation(b, tuning)).ToArray();
            Assert.That(elevations.All(e => e <= 0f && e >= -5f));
            Assert.That(elevations.Distinct().Count(), Is.EqualTo(10));
            Assert.That(elevations.Max() - elevations.Min(), Is.GreaterThan(2f));
        }

        [Test]
        public void OneWindowFading_RisesOverHalfADegree()
        {
            var b = Buildings[3];
            var w = Windows[7];
            var tuning = NightLightTuning.Default;
            var e = NightLightRules.WindowSwitchElevation(NightLightClass.ValleyVenue, b, w, tuning);
            const float evening = 8f;
            Assert.That(NightLightRules.Level(NightLightClass.ValleyVenue, b, w, e + 0.01f, evening), Is.EqualTo(0f));
            Assert.That(NightLightRules.Level(NightLightClass.ValleyVenue, b, w, e - 0.25f, evening), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(NightLightRules.Level(NightLightClass.ValleyVenue, b, w, e - 0.5f, evening), Is.EqualTo(1f));
        }

        [Test]
        public void SameInputs_GiveTheSameLevel_AndUntaggedOrNoneStayDark()
        {
            var t = new DateTime(2026, 11, 1, 20, 0, 0);
            Assert.That(Level(NightLightClass.Accommodation, 12345u, 0.25f, t), Is.EqualTo(Level(NightLightClass.Accommodation, 12345u, 0.25f, t)));
            Assert.That(Level(NightLightClass.ValleyVenue, 12345u, 0f, t), Is.EqualTo(0f), "untagged surface");
            Assert.That(Level(NightLightClass.None, 12345u, 0.25f, t), Is.EqualTo(0f), "class None");
            Assert.That(NightLightRules.BuildingSeed(1, 42), Is.EqualTo(NightLightRules.BuildingSeed(1, 42)));
            var packed = NightLightRules.Pack(NightLightClass.ValleyDancing, NightLightRules.BuildingSeed(2, 7));
            Assert.That(NightLightRules.ClassOf(packed), Is.EqualTo(NightLightClass.ValleyDancing));
            Assert.That(NightLightRules.SeedOf(packed), Is.EqualTo(NightLightRules.BuildingSeed(2, 7)));
        }

        [Test]
        public void NightFastForward_EveryWindowOnlyFadesOut_WithoutFlickerOrJumps()
        {
            // 21:00 until the sun is up (09:30 in midwinter) at 30 game-second steps (the fast-forward grid).
            var start = new DateTime(2026, 12, 21, 21, 0, 0);
            var steps = (int)(12.5 * 3600 / 30);
            var worstJump = 0f;
            foreach (var c in LitClasses)
            {
                foreach (var b in Buildings.Take(10))
                {
                    foreach (var w in Windows.Take(40))
                    {
                        var previous = Level(c, b, w, start);
                        for (var s = 1; s <= steps; s++)
                        {
                            var level = Level(c, b, w, start.AddSeconds(s * 30));
                            Assert.That(level, Is.LessThanOrEqualTo(previous + 1e-6f), $"{c} window {w} rose again at step {s}");
                            worstJump = Math.Max(worstJump, previous - level);
                            previous = level;
                        }

                        Assert.That(previous, Is.EqualTo(0f), $"{c}: dark once the sun is up");
                    }
                }
            }

            Assert.That(worstJump, Is.LessThanOrEqualTo(0.35f), "fades, never snaps off within one 30 s step");
            TestContext.WriteLine($"[NightLights] worst drop per 30 s step over the night: {worstJump:0.000}");
        }

        [Test]
        public void HoursSinceNoon_WrapsAfterMidnight()
        {
            Assert.That(NightLightRules.HoursSinceNoon(12.0), Is.EqualTo(0f));
            Assert.That(NightLightRules.HoursSinceNoon(23.0), Is.EqualTo(11f));
            Assert.That(NightLightRules.HoursSinceNoon(3.0), Is.EqualTo(15f));
        }

        // --- game-art-detail-night-look 2.3: interior cells -----------------------------------------------------

        [Test]
        public void InteriorCell_RoomsForAccommodationBusyCellsForVenues()
        {
            var rooms = Windows.Select(w => NightLightRules.InteriorCell(NightLightClass.Accommodation, w)).ToArray();
            Assert.That(rooms.All(c => c >= 0 && c < 4), "accommodation picks from row 0");
            Assert.That(rooms.Distinct().Count(), Is.EqualTo(4), "every room cell is used");
            foreach (var c in new[] { NightLightClass.ValleyVenue, NightLightClass.MountainVenue })
            {
                var busy = Windows.Select(w => NightLightRules.InteriorCell(c, w)).ToArray();
                Assert.That(busy.All(x => x >= 4 && x < NightLightRules.DanceFloorCell), $"{c}: busy cells, no dance floor");
                Assert.That(busy.Distinct().Count(), Is.EqualTo(3));
            }

            var dancing = Windows.Select(w => NightLightRules.InteriorCell(NightLightClass.ValleyDancing, w)).ToArray();
            Assert.That(dancing.All(x => x >= 4 && x <= NightLightRules.DanceFloorCell));
            Assert.That(dancing, Has.Member(NightLightRules.DanceFloorCell), "dancings may show the dance floor");
        }

        [Test]
        public void InteriorCell_IsTheSameForTheSameWindow()
        {
            foreach (var w in Windows)
            {
                Assert.That(NightLightRules.InteriorCell(NightLightClass.Accommodation, w),
                    Is.EqualTo(NightLightRules.InteriorCell(NightLightClass.Accommodation, w + 0f)));
            }

            // The seed is quantised to the 1/65536 grid it is written on, so the cell survives the FBX round trip.
            Assert.That(NightLightRules.InteriorCell(NightLightClass.Accommodation, 0.3711f),
                Is.EqualTo(NightLightRules.InteriorCell(NightLightClass.Accommodation, 0.3711f + 1e-6f)));
        }

        // --- game-art-detail-night-look 2.4: warmth and brightness ----------------------------------------------

        [Test]
        public void Warmth_StaysBetween2700And3500KelvinAndVariesPerWindow()
        {
            foreach (var lean in new[] { NightLightRules.LeanWarm, 0f, NightLightRules.LeanNeutral })
            {
                var k = Windows.Select(w => NightLightRules.WarmthKelvin(w, lean)).ToArray();
                Assert.That(k.All(x => x >= 2700f && x <= 3500f), $"lean {lean}");
                Assert.That(k.Max() - k.Min(), Is.GreaterThan(150f), $"lean {lean}: windows differ in warmth");
            }
        }

        [Test]
        public void Warmth_LuxuriousLeansWarmHostelsLeanNeutral()
        {
            var warm = Windows.Average(w => NightLightRules.WarmthKelvin(w, NightLightRules.LeanWarm));
            var plain = Windows.Average(w => NightLightRules.WarmthKelvin(w, 0f));
            var neutral = Windows.Average(w => NightLightRules.WarmthKelvin(w, NightLightRules.LeanNeutral));
            Assert.That(warm, Is.LessThan(plain - 100f));
            Assert.That(neutral, Is.GreaterThan(plain + 100f));
            TestContext.WriteLine($"[NightLights] mean warmth: warm {warm:0} K, default {plain:0} K, neutral {neutral:0} K");
        }

        [Test]
        public void Brightness_StaysBetween80And100PercentAndIsDeterministic()
        {
            var b = Windows.Select(NightLightRules.Brightness).ToArray();
            Assert.That(b.All(x => x >= 0.8f && x <= 1f));
            Assert.That(b.Max() - b.Min(), Is.GreaterThan(0.1f), "windows differ in brightness");
            Assert.That(Windows.Select(NightLightRules.Brightness), Is.EqualTo(b), "same seed, same brightness");
            Assert.That(Windows.Select(w => NightLightRules.WarmthT(w, 0f)), Is.EqualTo(Windows.Select(w => NightLightRules.WarmthT(w, 0f))));
        }

        [Test]
        public void NightCode_RoundTripsKindAndLean()
        {
            foreach (NightPartKind kind in Enum.GetValues(typeof(NightPartKind)))
            {
                foreach (var lean in new[] { -0.3f, 0f, 0.3f })
                {
                    var code = NightLightRules.NightCode(kind, lean);
                    var decoded = NightLightRules.Decode(0.5f, code, out var back);
                    Assert.That(decoded, Is.EqualTo(kind == NightPartKind.None ? NightPartKind.Window : kind), $"{kind} {lean}");
                    if (kind != NightPartKind.None)
                    {
                        Assert.That(back, Is.EqualTo(lean).Within(1e-4f));
                    }
                }
            }

            Assert.That(NightLightRules.Decode(0.25f, 0f, out _), Is.EqualTo(NightPartKind.Window), "an old export's glazing");
            Assert.That(NightLightRules.Decode(0f, 2.5f, out _), Is.EqualTo(NightPartKind.None), "no seed, never lit");
        }

        // --- game-art-detail-night-look 3.1-3.5: entrance lights, neon and light pools --------------------------

        private static float Part(NightPartKind kind, NightLightClass c, uint building, DateTime local) =>
            NightLightRules.PartLevel(kind, c, building, 0.4321f, Sun(local), Hours(local));

        [Test]
        public void Entrance_AccommodationStaysLitAllNightWhileOnlyAFifthOfTheWindowsAre()
        {
            var night = new DateTime(2026, 12, 2, 1, 0, 0);
            foreach (var b in Buildings)
            {
                Assert.That(Part(NightPartKind.Entrance, NightLightClass.Accommodation, b, night), Is.EqualTo(1f));
                Assert.That(Part(NightPartKind.Pool, NightLightClass.Accommodation, b, night), Is.EqualTo(1f), "the pool follows its lantern");
            }

            Assert.That(LitShare(NightLightClass.Accommodation, Buildings[0], night), Is.EqualTo(0.2f).Within(0.08f));
        }

        [Test]
        public void Entrance_AccommodationComesOnWithTheFirstWindow()
        {
            var day = new DateTime(2026, 12, 1, 0, 0, 0);
            foreach (var b in Buildings.Take(10))
            {
                for (var m = 15 * 60; m < 19 * 60; m++)
                {
                    var t = day.AddMinutes(m);
                    var firstWindow = Windows.Max(w => Level(NightLightClass.Accommodation, b, w, t));
                    var entrance = Part(NightPartKind.Entrance, NightLightClass.Accommodation, b, t);
                    Assert.That(entrance, Is.GreaterThanOrEqualTo(firstWindow - 1e-4f), $"{t:HH:mm}: the lantern is never later than the first window");
                    if (entrance > 0f)
                    {
                        Assert.That(entrance, Is.LessThanOrEqualTo(NightLightRules.Darkness(NightLightRules.BuildingSwitchElevation(b, NightLightTuning.Default)
                            + NightLightRules.WindowSpreadDeg, Sun(t), NightLightTuning.Default) + 1e-4f));
                    }
                }
            }
        }

        [Test]
        public void Entrance_VillagePubIsLitAt22AndDarkAt2330()
        {
            var pub = NightLightClass.ValleyVenue;
            foreach (var b in Buildings)
            {
                Assert.That(Part(NightPartKind.Entrance, pub, b, new DateTime(2026, 12, 1, 22, 0, 0)), Is.EqualTo(1f));
                Assert.That(Part(NightPartKind.Entrance, pub, b, new DateTime(2026, 12, 1, 23, 30, 0)), Is.EqualTo(0f));
                Assert.That(Part(NightPartKind.Pool, pub, b, new DateTime(2026, 12, 1, 23, 30, 0)), Is.EqualTo(0f));
            }
        }

        [Test]
        public void Neon_OnlyOnValleyDancingsWhileOpenAfterDark()
        {
            var night = new DateTime(2026, 12, 2, 1, 0, 0);
            var noon = new DateTime(2026, 12, 1, 12, 0, 0);
            foreach (var b in Buildings)
            {
                Assert.That(Part(NightPartKind.Neon, NightLightClass.ValleyDancing, b, night), Is.EqualTo(1f), "a nightclub at 01:00");
                Assert.That(Part(NightPartKind.Neon, NightLightClass.ValleyDancing, b, noon), Is.EqualTo(0f), "a nightclub at 12:00");
                Assert.That(Part(NightPartKind.Neon, NightLightClass.ValleyDancing, b, new DateTime(2026, 12, 2, 3, 31, 0)), Is.EqualTo(0f), "closed");
                foreach (var c in new[] { NightLightClass.Accommodation, NightLightClass.ValleyVenue, NightLightClass.MountainVenue, NightLightClass.None })
                {
                    Assert.That(Part(NightPartKind.Neon, c, b, night), Is.EqualTo(0f), c.ToString());
                }
            }
        }

        [Test]
        public void Pool_FallsOffFromTheCentreToNothingAtTheRim()
        {
            Assert.That(NightLightRules.PoolFalloff(0.5f, 0.5f), Is.EqualTo(1f));
            Assert.That(NightLightRules.PoolFalloff(1f, 0.5f), Is.EqualTo(0f));
            Assert.That(NightLightRules.PoolFalloff(0.5f, 0f), Is.EqualTo(0f));
            Assert.That(NightLightRules.PoolFalloff(0.75f, 0.5f), Is.EqualTo(0.5625f).Within(1e-5f));
            var previous = 1f;
            for (var u = 0.5f; u <= 1f; u += 0.05f)
            {
                var k = NightLightRules.PoolFalloff(u, 0.5f);
                Assert.That(k, Is.LessThanOrEqualTo(previous + 1e-6f), "monotonic towards the rim");
                previous = k;
            }
        }

        [Test]
        public void ClassNone_LightsNoPartAtAnyTime()
        {
            foreach (var hour in new[] { 12, 17, 20, 23 })
            {
                var t = new DateTime(2026, 12, 1, hour, 30, 0);
                foreach (NightPartKind kind in Enum.GetValues(typeof(NightPartKind)))
                {
                    Assert.That(Part(kind, NightLightClass.None, Buildings[0], t), Is.EqualTo(0f), $"{kind} at {hour}:30");
                }
            }

            var night = new DateTime(2026, 12, 2, 1, 0, 0);
            foreach (var c in LitClasses)
            {
                Assert.That(Part(NightPartKind.None, c, Buildings[0], night), Is.EqualTo(0f), $"{c}: kind None");
            }
        }

        [Test]
        public void Entrance_NothingLitAtNoon()
        {
            var noon = new DateTime(2026, 12, 1, 12, 0, 0);
            foreach (var c in LitClasses)
            {
                foreach (var kind in new[] { NightPartKind.Entrance, NightPartKind.Pool, NightPartKind.Neon })
                {
                    Assert.That(Buildings.All(b => Part(kind, c, b, noon) == 0f), $"{c} {kind}");
                }
            }
        }    }
}
