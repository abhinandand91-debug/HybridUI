using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class InputPolicyTests : ResolverTestBase
    {
        [Test]
        public void BuiltIn_DialogBlocksBelow_ScreenDoesNot()
        {
            PresentationResolver resolver = Resolver();

            PresentationDecision dialog = AssertResolves(resolver, Dialog(UIBackendKind.UGUI), default);
            PresentationDecision screen = AssertResolves(resolver, Screen(UIBackendKind.UGUI), default);

            Assert.That(dialog.Input.Value.Ownership, Is.EqualTo(InputOwnership.BlockBelow));
            Assert.That(dialog.Input.Source, Is.EqualTo(PolicySource.BuiltInDefault));
            Assert.That(screen.Input.Value.Ownership, Is.EqualTo(InputOwnership.None));
        }

        [Test]
        public void DefinitionOverride_SetsOwnershipAndPriority()
        {
            UIDefinition definition = Dialog(UIBackendKind.UGUI);
            EditDefinition(definition, serialized =>
            {
                TestAssetScope.SetOptional(serialized.FindProperty("m_InputOwnership"), (int)InputOwnership.Exclusive);
                serialized.FindProperty("m_InputPriority").intValue = 7;
            });

            PresentationDecision decision = AssertResolves(Resolver(), definition, default);

            Assert.That(decision.Input.Value.Ownership, Is.EqualTo(InputOwnership.Exclusive));
            Assert.That(decision.Input.Value.Priority, Is.EqualTo(new InputPriority(7)));
            Assert.That(decision.Input.Source, Is.EqualTo(PolicySource.DefinitionOverride));
        }
    }
}
