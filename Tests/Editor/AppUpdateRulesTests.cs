using NUnit.Framework;

namespace MyUnityPackage.AppUpdate.Tests
{
    public class AppUpdateRulesTests
    {
        private static readonly UpdatePolicy NoPolicy = default;

        [TestCase("1.4.0", "1.4.0", 0)]
        [TestCase("1.4", "1.4.0", 0)]
        [TestCase("1.4.0", "1.4", 0)]
        [TestCase("1.3.2", "1.3.3", -1)]
        [TestCase("1.3.9", "1.4.0", -1)]
        [TestCase("1.9.0", "2.0.0", -1)]
        [TestCase("1.10", "1.9", 1)]
        [TestCase("2.0.0", "1.99.99", 1)]
        [TestCase("1.4.0-beta", "1.4.0", 0)]
        [TestCase("1.4.0+123", "1.4.0", 0)]
        public void TryCompare_ValidVersions_ReturnsOrdering(string a, string b, int expected)
        {
            Assert.IsTrue(AppUpdateRules.TryCompare(a, b, out int result));
            Assert.AreEqual(expected, result);
        }

        [TestCase(null, "1.0.0")]
        [TestCase("", "1.0.0")]
        [TestCase("1.0.0", "abc")]
        [TestCase("1..0", "1.0.0")]
        [TestCase("1.0.x", "1.0.0")]
        [TestCase("-1.0.0", "1.0.0")]
        public void TryCompare_InvalidVersion_ReturnsFalse(string a, string b)
        {
            Assert.IsFalse(AppUpdateRules.TryCompare(a, b, out _));
        }

        [Test]
        public void Evaluate_NoPolicyNoStoreUpdate_IsNone()
        {
            Assert.AreEqual(UpdateRequirement.None, AppUpdateRules.Evaluate("1.0.0", NoPolicy, false, false));
        }

        [Test]
        public void Evaluate_StoreUpdate_IsOptional()
        {
            Assert.AreEqual(UpdateRequirement.Optional, AppUpdateRules.Evaluate("1.0.0", NoPolicy, true, false));
        }

        [Test]
        public void Evaluate_StoreUpdateWithTreatAllAsRequired_IsRequired()
        {
            Assert.AreEqual(UpdateRequirement.Required, AppUpdateRules.Evaluate("1.0.0", NoPolicy, true, true));
        }

        [Test]
        public void Evaluate_NoUpdateWithTreatAllAsRequired_IsNone()
        {
            Assert.AreEqual(UpdateRequirement.None, AppUpdateRules.Evaluate("1.0.0", NoPolicy, false, true));
        }

        [Test]
        public void Evaluate_BelowMinimum_IsRequired()
        {
            var policy = new UpdatePolicy("1.2.0", "1.4.0");
            Assert.AreEqual(UpdateRequirement.Required, AppUpdateRules.Evaluate("1.1.9", policy, false, false));
        }

        [Test]
        public void Evaluate_AtMinimumBelowLatest_IsOptional()
        {
            var policy = new UpdatePolicy("1.2.0", "1.4.0");
            Assert.AreEqual(UpdateRequirement.Optional, AppUpdateRules.Evaluate("1.2.0", policy, false, false));
        }

        [Test]
        public void Evaluate_BelowLatestWithTreatAllAsRequired_IsRequired()
        {
            var policy = new UpdatePolicy("", "1.4.0");
            Assert.AreEqual(UpdateRequirement.Required, AppUpdateRules.Evaluate("1.3.0", policy, false, true));
        }

        [Test]
        public void Evaluate_AtLatest_IsNone()
        {
            var policy = new UpdatePolicy("1.2.0", "1.4.0");
            Assert.AreEqual(UpdateRequirement.None, AppUpdateRules.Evaluate("1.4.0", policy, false, false));
        }

        [Test]
        public void Evaluate_AboveLatest_IsNone()
        {
            var policy = new UpdatePolicy("1.2.0", "1.4.0");
            Assert.AreEqual(UpdateRequirement.None, AppUpdateRules.Evaluate("1.5.0", policy, false, false));
        }

        [Test]
        public void Evaluate_UnparsablePolicy_IsIgnored()
        {
            var policy = new UpdatePolicy("not-a-version", "also bad");
            Assert.AreEqual(UpdateRequirement.None, AppUpdateRules.Evaluate("1.0.0", policy, false, false));
        }

        [Test]
        public void Evaluate_MinimumWinsOverOptionalStoreUpdate()
        {
            var policy = new UpdatePolicy("2.0.0", "");
            Assert.AreEqual(UpdateRequirement.Required, AppUpdateRules.Evaluate("1.9.0", policy, true, false));
        }

        [TestCase(UpdateRequirement.Required, true, true)]
        [TestCase(UpdateRequirement.Required, false, true)]
        [TestCase(UpdateRequirement.Optional, true, false)]
        [TestCase(UpdateRequirement.Optional, false, true)]
        [TestCase(UpdateRequirement.None, false, false)]
        public void IsSettledWithoutStore_RequiredAlwaysWins(UpdateRequirement requirement, bool blockIfCheckFails, bool expected)
        {
            Assert.AreEqual(expected, AppUpdateRules.IsSettledWithoutStore(requirement, blockIfCheckFails));
        }
    }
}
