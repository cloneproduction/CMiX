using System.Collections.ObjectModel;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Prefabs;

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

    private static IEnumerable<Type> ConcreteTypesOf(Type baseType) =>
        typeof(SpreadModifier).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && baseType.IsAssignableFrom(t));

    public static IEnumerable<object[]> SpreadModifierTypes() =>
        ConcreteTypesOf(typeof(SpreadModifier)).Select(t => new object[] { t });

    [Theory]
    [MemberData(nameof(SpreadModifierTypes))]
    public void Type_OfAModifierWithAMode_ImplementsIModeModifier(Type modifierType)
    {
        Assert.True(typeof(IModeModifier).IsAssignableFrom(modifierType),
            $"{modifierType.Name} must implement IModeModifier: the engine patch reads the mode through it.");
    }

    [Fact]
    public void SpreadModifierTypes_OfTheCoreAssembly_AreTheThreeModifiersWithAModeAndACount()
    {
        string[] expected = [nameof(CircularSpreadModifier), nameof(LinearModifier), nameof(RandomModifier)];

        Assert.Equal(expected, ConcreteTypesOf(typeof(SpreadModifier)).Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.Equal(expected, ConcreteTypesOf(typeof(IModeModifier)).Select(t => t.Name).Order(StringComparer.Ordinal));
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
