using System.Collections;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// game-visitor-park-evaluation task 5.1: in a new game, a lift, then a slope, a hotel and a restaurant each change
    /// the resort value and their factor row in the open Resort value panel.
    /// </summary>
    public sealed class ResortValueBuildPlayTests : HudFixture
    {
        private static ResortValuePanel Panel => GameUi.ResortValue;

        private static ResortValueService Value => GameUi.Game.ResortValue;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static int Row(ResortFactor factor)
        {
            var text = Panel.FactorText(factor);
            Assert.IsTrue(int.TryParse(text, out var score), factor + " shows a number: " + text);
            return score;
        }

        private IEnumerator StepAndSettle()
        {
            GameUi.Game.Advance(1.0);
            yield return Frames(3);
        }

        private static void AssertPanelShowsTheValue()
        {
            Assert.AreEqual(Mathf.RoundToInt(Value.Result.Value).ToString(), Panel.Score.text, "the open panel follows the value");
        }

        [UnityTest]
        public IEnumerator ALiftThenASlopeAHotelAndARestaurant_EachChangeTheValueAndTheirRow([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Assert.AreEqual(1, SaveFixture.BuildTowLifts(1), "one tow lift on the base map");
            yield return StepAndSettle();

            Click(GameUi.ResortMenu.Pill, touch);
            yield return Settle();
            Click(GameUi.ResortMenu.EntryButton(ResortValuePanel.EntryId), touch);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen, "the Resort value panel opened");

            // The lift alone: Lift service counts, but without slopes the Terrain essential caps the value at 15.
            Assert.Greater(Row(ResortFactor.LiftService), 0);
            Assert.AreEqual(0, Row(ResortFactor.Terrain));
            Assert.AreEqual(0, Row(ResortFactor.Accommodation));
            Assert.AreEqual(0, Row(ResortFactor.FoodAndDrink));
            Assert.LessOrEqual(Value.Result.Value, 15f);
            AssertPanelShowsTheValue();
            var value = Value.Result.Value;

            // A slope beside the lift.
            Assert.IsNotNull(SaveFixture.BuildSlopeBesideALift(), "a slope beside the lift");
            yield return StepAndSettle();
            Assert.Greater(Row(ResortFactor.Terrain), 0, "the slope counts as terrain");
            Assert.Greater(Value.Result.Value, value, "and raises the value");
            AssertPanelShowsTheValue();
            value = Value.Result.Value;

            // A hotel: its guests count as beds for Accommodation and in the peak demand.
            var demand = Value.Result.PeakDemand;
            GameUi.Game.AddHotel("hotel.small.regular", 20);
            yield return StepAndSettle();
            Assert.Greater(Row(ResortFactor.Accommodation), 0, "the hotel's beds count");
            Assert.AreEqual(demand + 40f, Value.Result.PeakDemand, 0.01f, "and raise D by 20 rooms × 2");
            Assert.AreNotEqual(value, Value.Result.Value, "the value changes");
            AssertPanelShowsTheValue();
            value = Value.Result.Value;

            // A restaurant: its places count as seats.
            GameUi.Game.AddVenue("venue.restaurant.regular");
            yield return StepAndSettle();
            Assert.Greater(Row(ResortFactor.FoodAndDrink), 0, "the restaurant's seats count");
            Assert.AreNotEqual(value, Value.Result.Value, "the value changes");
            AssertPanelShowsTheValue();
        }
    }
}
