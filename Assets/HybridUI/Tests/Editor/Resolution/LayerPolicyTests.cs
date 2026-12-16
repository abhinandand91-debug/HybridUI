using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class LayerPolicyTests : ResolverTestBase
    {
        [Test]
        public void BuiltIn_ScreenAndDialogLayers_UseDeclaredOrder()
        {
            PresentationResolver resolver = Resolver();

            PresentationDecision screen = AssertResolves(resolver, Screen(UIBackendKind.UGUI), default);
            PresentationDecision dialog = AssertResolves(resolver, Dialog(UIBackendKind.UGUI), default);

            Assert.That(screen.Layer.Value, Is.EqualTo(new LayerId("screen")));
            Assert.That(screen.Layer.Source, Is.EqualTo(PolicySource.BuiltInDefault));
            Assert.That(screen.RenderOrder, Is.EqualTo(new RenderOrder(0)));
            Assert.That(dialog.Layer.Value, Is.EqualTo(new LayerId("dialog")));
            Assert.That(dialog.RenderOrder, Is.EqualTo(new RenderOrder(100)));
        }

        [Test]
        public void CategoryDefault_BeatsBuiltIn()
        {
            AddCategoryDefaults(UICategory.Screen, entry => entry.FindPropertyRelative("m_Layer").stringValue = "dialog");

            PresentationDecision decision = AssertResolves(Resolver(), Screen(UIBackendKind.UGUI), default);

            Assert.That(decision.Layer.Value, Is.EqualTo(new LayerId("dialog")));
            Assert.That(decision.Layer.Source, Is.EqualTo(PolicySource.CategoryDefault));
        }

        [Test]
        public void DefinitionOverride_BeatsCategoryDefault()
        {
            AddCategoryDefaults(UICategory.Screen, entry => entry.FindPropertyRelative("m_Layer").stringValue = "dialog");
            UIDefinition definition = Screen(UIBackendKind.UGUI);
            EditDefinition(definition, serialized => serialized.FindProperty("m_Layer").stringValue = "screen");

            PresentationDecision decision = AssertResolves(Resolver(), definition, default);

            Assert.That(decision.Layer.Value, Is.EqualTo(new LayerId("screen")));
            Assert.That(decision.Layer.Source, Is.EqualTo(PolicySource.DefinitionOverride));
        }

        [Test]
        public void RequestOverride_BeatsDefinitionOverride()
        {
            UIDefinition definition = Screen(UIBackendKind.UGUI);
            EditDefinition(definition, serialized => serialized.FindProperty("m_Layer").stringValue = "screen");
            ShowOptions options = new ShowOptions { Layer = new LayerId("dialog") };

            PresentationDecision decision = AssertResolves(Resolver(), definition, options);

            Assert.That(decision.Layer.Value, Is.EqualTo(new LayerId("dialog")));
            Assert.That(decision.Layer.Source, Is.EqualTo(PolicySource.RequestOverride));
        }

        [Test]
        public void UnknownRequestLayer_FailsAndIsNotReplaced()
        {
            ShowOptions options = new ShowOptions { Layer = new LayerId("overlay") };

            DecisionReport report = AssertFails(Resolver(), Screen(UIBackendKind.UGUI), options, DecisionFailureKind.UnknownLayer);

            Assert.That(report.TryGetPolicy(PolicyKind.Layer, out PolicyExplanation unused), Is.False);
            Assert.That(report.Failures[0].Message, Does.Contain("'overlay' (RequestOverride)"));
        }

        [Test]
        public void UnknownCategoryDefaultLayer_Fails()
        {
            AddCategoryDefaults(UICategory.Screen, entry => entry.FindPropertyRelative("m_Layer").stringValue = "missing");

            AssertFails(Resolver(), Screen(UIBackendKind.UGUI), default, DecisionFailureKind.UnknownLayer);
        }

        [Test]
        public void CategoryWithoutDefaultLayer_FailsWithNoLayer()
        {
            UIDefinition hud = m_Assets.Definition("test.hud", UICategory.Hud, UIBackendKind.UGUI);

            AssertFails(Resolver(), hud, default, DecisionFailureKind.NoLayer);
        }
    }
}
