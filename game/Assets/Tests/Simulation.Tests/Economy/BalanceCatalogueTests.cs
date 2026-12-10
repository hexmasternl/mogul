using System.Text.RegularExpressions;
using Mogul.Simulation.Economy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests.Economy
{
    /// <summary>The shipped balance loads from Resources and logs a broken file (game-economy-balance-parameters tasks 1.3, 2.2).</summary>
    public sealed class BalanceCatalogueTests
    {
        [Test]
        public void Shipped_Loads()
        {
            var b = BalanceCatalogue.Shipped;
            Assert.IsNotNull(b);
            Assert.Greater(b.Start.BalanceTaler, 0);
            Assert.Greater(b.Lifts.Count, 0);
            Assert.AreSame(b, BalanceCatalogue.Shipped, "loaded once");
        }

        [Test]
        public void BrokenFile_LogsOneErrorListingItsProblems()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            ((Newtonsoft.Json.Linq.JObject)doc["lifts"]).Remove("lift.gondola.10");
            doc["terrain"]["perTreeTaler"] = 0;
            LogAssert.Expect(LogType.Error, new Regex(@"The balance file has problems:(.|\n)*lift\.gondola\.10(.|\n)*terrain\.perTreeTaler"));
            var b = BalanceCatalogue.FromText(doc.ToString());
            Assert.IsNotNull(b);
        }
    }
}
