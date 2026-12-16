using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class UIDefinitionIdTests
    {
        [TestCase("shop")]
        [TestCase("common.confirm")]
        [TestCase("level-2_select")]
        [TestCase("a1")]
        public void ValidFormats_AreAccepted(string value)
        {
            Assert.That(UIDefinitionId.IsValidFormat(value), Is.True);
            Assert.That(new UIDefinitionId(value).IsValid, Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Shop")]
        [TestCase("shop screen")]
        [TestCase("shop/screen")]
        [TestCase("HybridUI.Tests.ShopScreen")]
        public void InvalidFormats_AreRejected(string value)
        {
            Assert.That(UIDefinitionId.IsValidFormat(value), Is.False);
        }

        [Test]
        public void DefaultId_IsEmptyAndInvalid()
        {
            UIDefinitionId id = default;

            Assert.That(id.Value, Is.EqualTo(string.Empty));
            Assert.That(id.IsValid, Is.False);
        }

        [Test]
        public void Equality_IsOrdinalOnValue()
        {
            UIDefinitionId first = new UIDefinitionId("shop");
            UIDefinitionId same = new UIDefinitionId("shop");
            UIDefinitionId other = new UIDefinitionId("shop.v2");

            Assert.That(first == same, Is.True);
            Assert.That(first.GetHashCode(), Is.EqualTo(same.GetHashCode()));
            Assert.That(first != other, Is.True);
            Assert.That(first.Equals((object)same), Is.True);
        }
    }
}
