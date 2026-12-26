using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Xunit;

namespace CMiX.Core.Tests.Prefabs.Managers;

// The rule of which kinds of item an owner type can hold.
public class ListRulesTests
{
    [Theory]
    [InlineData(typeof(Layer), typeof(Entity), true)]
    [InlineData(typeof(Layer), typeof(Camera), true)]
    [InlineData(typeof(Entity), typeof(TranslateModifier), true)]
    [InlineData(typeof(Entity), typeof(ScaleModifier), true)]
    [InlineData(typeof(Layer), typeof(TranslateModifier), false)]
    [InlineData(typeof(Layer), typeof(AlphaModifier), true)]
    [InlineData(typeof(Composition), typeof(AlphaModifier), true)]
    [InlineData(typeof(Entity), typeof(AlphaModifier), false)]
    [InlineData(typeof(Layer), typeof(ComposableVisibilityModifier), true)]
    [InlineData(typeof(Composition), typeof(ComposableVisibilityModifier), true)]
    [InlineData(typeof(Entity), typeof(ComposableVisibilityModifier), false)]
    [InlineData(typeof(Layer), typeof(RenderRandomEntityModifier), true)]
    [InlineData(typeof(Composition), typeof(RenderRandomEntityModifier), false)]
    [InlineData(typeof(Entity), typeof(Image), true)]
    [InlineData(typeof(Layer), typeof(Image), false)]
    [InlineData(typeof(Layer), typeof(Blur), true)]
    [InlineData(typeof(Composition), typeof(Blur), true)]
    [InlineData(typeof(Entity), typeof(Blur), false)]
    [InlineData(typeof(Blur), typeof(LFOModulator), true)]
    [InlineData(typeof(Blur), typeof(RandomModulator), true)]
    [InlineData(typeof(Layer), typeof(LFOModulator), false)]
    public void CanHold_AnOwnerAndAnItemType_GivesTheRule(Type ownerType, Type itemType, bool expected)
    {
        Assert.Equal(expected, ListRules.CanHold(ownerType, itemType));
    }

    [Fact]
    public void CanHold_ANullType_IsFalse()
    {
        Assert.False(ListRules.CanHold(null, typeof(Entity)));
        Assert.False(ListRules.CanHold(typeof(Layer), null));
    }

    [Fact]
    public void CanHold_AFilterInTheRootStack_IsTrue()
    {
        Assert.True(ListRules.CanHold(typeof(Project), typeof(Blur)));
    }

    [Fact]
    public void CanHold_AGroupOnAnEntity_IsTrue()
    {
        Assert.True(ListRules.CanHold(typeof(Entity), typeof(Composition)));
    }

    [Fact]
    public void CanHold_ATextureInAGroup_IsTrue()
    {
        Assert.True(ListRules.CanHold(typeof(Composition), typeof(Image)));
    }

    [Fact]
    public void CanHold_AGroupInAGroup_IsTrue()
    {
        Assert.True(ListRules.CanHold(typeof(Composition), typeof(Composition)));
    }
}
