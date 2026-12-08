using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The rental price warning (game-play-ski-rental-and-shop task 4.3).</summary>
    public sealed class RentalWarningTests
    {
        private static FixedVisitorWorld World()
        {
            var world = new FixedVisitorWorld();
            world.RetailList.Add(new VisitorRetail(1, RetailKind.Rental, new float2(10f, 10f), new float2(0f, 1f), 90, 0, "Ski rental"));
            world.RetailList.Add(new VisitorRetail(2, RetailKind.Rental, new float2(50f, 70f), new float2(0f, 1f), 45, 0, "Slope-side rental"));
            return world;
        }

        [Test]
        public void The25thRefusal_RaisesExactlyOneWarning_OnTheRentalWithMostRefusals()
        {
            var world = World();
            var warning = new RentalPriceWarning();
            var id = 0L;
            Notification raised = null;
            var count = 0;
            for (var i = 1; i <= 40; i++)
            {
                warning.Record(10, i % 3 == 0 ? 1 : 2, true);
                var n = warning.Check(world, 10, 60, 1000, () => ++id);
                if (n != null)
                {
                    count++;
                    raised = n;
                    Assert.AreEqual(25, i, "raised on the 25th refusal");
                }
            }

            Assert.AreEqual(1, count);
            Assert.AreEqual(NotificationSeverity.Warning, raised.Severity);
            Assert.AreEqual(new float2(50f, 70f), raised.WorldFocus, "Show me goes to the rental with most refusals");

            Assert.IsNotNull(warning.Check(world, 10, 55, 1100, () => ++id), "a price change re-arms the warning");
            Assert.IsNull(warning.Check(world, 11, 55, 1200, () => ++id));
            Assert.IsNotNull(warning.Check(world, 15, 55, 1300, () => ++id) ?? WithMore(warning, world, 15, ref id), "after 5 days it is armed again");
        }

        private static Notification WithMore(RentalPriceWarning warning, FixedVisitorWorld world, long day, ref long id)
        {
            for (var i = 0; i < 25; i++)
            {
                warning.Record(day, 1, true);
            }

            var next = ++id;
            return warning.Check(world, day, 55, 1400, () => next);
        }

        [Test]
        public void BelowThirtyFivePercent_NoWarning()
        {
            var world = World();
            var warning = new RentalPriceWarning();
            for (var i = 0; i < 100; i++)
            {
                warning.Record(10, 1, false);
            }

            for (var i = 0; i < 30; i++)
            {
                warning.Record(10, 1, true);
                Assert.IsNull(warning.Check(world, 10, 40, 0, () => 1), "30 of 130 is under 35 %");
            }
        }
    }
}
