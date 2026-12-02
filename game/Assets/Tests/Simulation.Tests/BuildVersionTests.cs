using NUnit.Framework;

namespace Mogul.Tests
{
    public sealed class BuildVersionTests
    {
        [TestCase(null, "0.0.0-dev")]
        [TestCase("", "0.0.0-dev")]
        [TestCase("1.2.3", "1.2.3")]
        [TestCase("v0.4.0", "0.4.0")]
        [TestCase("v0.4.0\n", "0.4.0")]
        [TestCase("release-candidate", "0.0.0-dev")]
        public void VersionFromTag(string tag, string expected) =>
            Assert.AreEqual(expected, Mogul.Editor.Build.ParseTag(tag));
    }
}
