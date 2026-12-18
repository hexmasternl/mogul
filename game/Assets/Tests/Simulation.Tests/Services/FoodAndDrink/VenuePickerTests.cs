using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.UI.Build;
using Mogul.UI.Build.FoodAndDrink;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>
    /// The Food &amp; drink build option and picker (game-play-food-drink-catalogue-expansion task 3.2): the option follows
    /// Services at the shared size; the picker's three tabs show the buildable designs of their group (no legacy cards);
    /// cards carry size, seats, hours, rule and price; a locked card does not start placement; every control is a hit target.
    /// </summary>
    public sealed class VenuePickerTests
    {
        public const string PickerPath = "Assets/Mogul/UI/Build/FoodAndDrink/VenuePicker.uxml";
        private const string HudPath = "Assets/Mogul/UI/Game/GameHud.uxml";

        private static VenuePicker Picker(System.Func<string, string> locking = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath);
            Assert.IsNotNull(asset, PickerPath);
            return new VenuePicker(asset, null, locking);
        }

        [Test]
        public void FoodAndDrink_FollowsServices_InTheOrder_AndTheHud_WithTheSharedTileStyle()
        {
            var order = BuildMenuController.Order.ToList();
            Assert.AreEqual(order.IndexOf(BuildCategory.Services) + 1, order.IndexOf(BuildCategory.FoodAndDrink));
            var hud = File.ReadAllText(HudPath);
            var services = hud.IndexOf("name=\"build-tile-services\"", System.StringComparison.Ordinal);
            var food = hud.IndexOf("name=\"" + BuildMenuController.TileName(BuildCategory.FoodAndDrink) + "\"", System.StringComparison.Ordinal);
            Assert.Greater(services, 0);
            Assert.Greater(food, services, "the tile follows Services");
            var tile = Regex.Match(hud.Substring(food), "class=\"([^\"]*)\"").Groups[1].Value;
            Assert.AreEqual("mogul-button build-tile", tile, "the shared tile size and spacing");
            StringAssert.Contains("hud-icon--food-drink", hud.Substring(food, 400));
            StringAssert.Contains(".hud-icon--food-drink", File.ReadAllText("Assets/Mogul/UI/Hud/HudIcons.uss"));
            Assert.IsTrue(File.Exists("Assets/Mogul/Content/UI/Icons/food-drink.svg"));
        }

        [Test]
        public void Tabs_ShowTheBuildableDesignsOfTheirGroup_WithoutLegacyCards()
        {
            var picker = Picker();
            foreach (var group in VenuePicker.Tabs)
            {
                picker.ShowGroup(group);
                var expected = VenueCatalogue.InGroup(group).Select(d => d.Id).ToArray();
                CollectionAssert.AreEqual(expected, picker.BuildCards.Select(c => c.Data.Key).ToArray(), group.ToString());
                Assert.IsTrue(picker.TabOf(group).ClassListContains("venue-picker__tab--selected"));
            }

            Assert.IsNull(picker.CardOf(VenueCatalogue.LegacyApresSkiDancingId));
            var all = VenuePicker.Tabs.SelectMany(VenueCatalogue.InGroup).Count();
            Assert.AreEqual(VenueCatalogue.Buildable.Count(), all, "every buildable design is on a tab");
        }

        [Test]
        public void MountainTab_ShowsFiveCards_WithTheSlopesideRuleText()
        {
            var picker = Picker();
            picker.ShowGroup(VenueBuildGroup.Mountain);
            Assert.AreEqual(5, picker.BuildCards.Count);
            foreach (var id in new[] { VenueCatalogue.PartyAlmId, VenueCatalogue.SnowLoungeId })
            {
                var card = picker.CardOf(id);
                Assert.AreEqual(VenuePicker.SlopesideRuleText, card.FactLabel("rule").text, id);
                Assert.AreEqual("Next to a slope that runs to the valley", card.FactLabel("rule").text);
                Assert.AreEqual(VenuePicker.SlopesideHoursText, card.FactLabel("hours").text);
            }
        }

        [Test]
        public void PizzeriaCard_ShowsSizeSeatsHoursRuleAndPrice()
        {
            var picker = Picker();
            var design = VenueCatalogue.Get(VenueCatalogue.PizzeriaId);
            var card = picker.CardOf(VenueCatalogue.PizzeriaId);
            Assert.AreEqual(design.Name, card.Header.text);
            Assert.AreEqual(design.Id, card.Data.ThumbnailId);
            StringAssert.EndsWith($"· {design.Capacity} seats", card.FactLabel("size").text);
            Assert.AreEqual("Open 16:30–21:00", card.FactLabel("hours").text);
            Assert.AreEqual("Valley only", card.FactLabel("rule").text);
            Assert.IsTrue(card.Data.Price.HasValue);
            Assert.Greater(card.Data.Price.Value.Taler, 0L);
        }

        [Test]
        public void LockedCard_ShowsTheResearchLock_AndDoesNotStartPlacement()
        {
            var picker = Picker(id => id == VenueCatalogue.PizzeriaId ? "Village dining" : null);
            var chosen = 0;
            picker.Chosen += _ => chosen++;
            Assert.IsTrue(picker.IsLocked(VenueCatalogue.PizzeriaId));
            Assert.IsFalse(picker.Choose(VenueCatalogue.PizzeriaId));
            Assert.AreEqual(0, chosen, "a locked card does nothing");

            Assert.IsTrue(picker.Choose(VenueCatalogue.Get("venue.restaurant.regular").Id));
            Assert.AreEqual(1, chosen);
        }

        [Test]
        public void NewGame_StartVenueCardsAreFree_AndThePizzeriaNeedsVillageDining()
        {
            // game-play-starter-food-and-drink task 2.2: the picker asks a new game's research, as VenueBuildTool does.
            var research = new Mogul.Simulation.Research.ResearchSystem();
            var picker = Picker(id => research.LockingProject(id)?.Name);
            var chosen = new System.Collections.Generic.List<string>();
            picker.Chosen += chosen.Add;
            foreach (var id in new[] { "venue.restaurant.regular", "venue.restaurant.burger-shack", VenueCatalogue.VillagePubId, "venue.bar.schnapps-huette" })
            {
                picker.ShowGroup(VenueCatalogue.Get(id).BuildGroup);
                var card = picker.CardOf(id);
                Assert.IsNotNull(card, id);
                Assert.IsFalse(picker.IsLocked(id), id);
                Assert.IsNull(card.Root.Q(className: "build-card__lock"), id + " shows no lock icon");
                Assert.IsTrue(picker.Choose(id), id + " starts placement");
            }

            CollectionAssert.AreEqual(new[] { "venue.restaurant.regular", "venue.restaurant.burger-shack", VenueCatalogue.VillagePubId, "venue.bar.schnapps-huette" }, chosen);

            picker.ShowGroup(VenueCatalogue.Get(VenueCatalogue.PizzeriaId).BuildGroup);
            var pizzeria = picker.CardOf(VenueCatalogue.PizzeriaId);
            Assert.IsTrue(picker.IsLocked(VenueCatalogue.PizzeriaId));
            Assert.IsNotNull(pizzeria.Root.Q(className: "build-card__lock"));
            Assert.AreEqual("Requires research: Village dining", pizzeria.Root.Q<Label>(className: "build-card__state-caption").text);
            Assert.IsFalse(picker.Choose(VenueCatalogue.PizzeriaId));
            Assert.AreEqual(4, chosen.Count, "the Pizzeria does not start placement");
        }

        [Test]
        public void EveryControl_IsAtLeast44ReferencePixels()
        {
            var picker = Picker();
            foreach (var button in picker.Root.Query<Button>().ToList())
            {
                Assert.IsTrue(button.ClassListContains("build-card") || button.ClassListContains("venue-picker__tab")
                              || button.ClassListContains("service-picker__cancel"), button.name);
            }

            Assert.GreaterOrEqual(BuildCard.Width, 44f);
            Assert.GreaterOrEqual(BuildCard.Height, 44f);
            var uss = File.ReadAllText("Assets/Mogul/UI/Build/Build.uss");
            var tab = Regex.Match(uss, @"\.venue-picker__tab\s*\{([^}]*)\}").Groups[1].Value;
            Assert.GreaterOrEqual(int.Parse(Regex.Match(tab, @"min-width:\s*(\d+)px").Groups[1].Value), 44, "tab width");
            Assert.GreaterOrEqual(int.Parse(Regex.Match(tab, @"min-height:\s*(\d+)px").Groups[1].Value), 44, "tab height");
            var cancel = Regex.Match(uss, @"\.service-picker__cancel\s*\{([^}]*)\}").Groups[1].Value;
            StringAssert.Contains("min-height: var(--size-hit-target)", cancel);
            Assert.GreaterOrEqual(int.Parse(Regex.Match(cancel, @"min-width:\s*(\d+)px").Groups[1].Value), 44);
        }
    }
}
