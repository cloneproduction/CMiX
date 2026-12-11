using System.Collections.ObjectModel;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Prefabs
{
    // The VL patches use these members and these interfaces.
    public class ControlRepositoryVlMembersTests
    {
        private static (ControlFactory Factory, ControlRepository Repository, CollectionManager CollectionManager, IServiceProvider Provider) Create()
        {
            var provider = TestServiceProviderFactory.Create();
            return (provider.GetRequiredService<ControlFactory>(), provider.GetRequiredService<ControlRepository>(),
                    provider.GetRequiredService<CollectionManager>(), provider);
        }

        [Fact]
        public void Controls_OfTheRepository_IsAnObservableCollectionOfIControl()
        {
            var (_, repository, _, _) = Create();

            Assert.IsType<ObservableCollection<IControl>>(repository.Controls);
        }

        [Theory]
        [InlineData(typeof(ScaleModifier))]
        [InlineData(typeof(TranslateModifier))]
        [InlineData(typeof(RotationModifier))]
        [InlineData(typeof(ColorModifier))]
        [InlineData(typeof(TexCoordModifier))]
        [InlineData(typeof(TransformSRTModifier))]
        [InlineData(typeof(CircularSpreadModifier))]
        [InlineData(typeof(LinearModifier))]
        public void Type_OfASpreadableModifier_ImplementsISpreadableModifier(Type modifierType)
        {
            Assert.True(typeof(ISpreadableModifier).IsAssignableFrom(modifierType),
                $"{modifierType.Name} must implement ISpreadableModifier to stay eligible for VL-side Spread grouping, matching its old counterpart.");
        }

        [Theory]
        [InlineData(typeof(Layer))]
        [InlineData(typeof(Composition))]
        public void Type_OfALayerOrComposition_ImplementsIComposable(Type type)
        {
            Assert.True(typeof(IComposable).IsAssignableFrom(type),
                $"{type.Name} must implement IComposable so the VL side can use one set of nodes.");
        }

        [Fact]
        public void IComposable_AsAnITextureModifiable_IsAssignable()
        {
            Assert.True(typeof(ITextureModifiable).IsAssignableFrom(typeof(IComposable)),
                "IComposable must include ITextureModifiable so the VL side reads TextureModifierManager from one type.");
        }
    }
}
