using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

public class TextureLoopRulesTests
{
    private static ITextureSource TextureWith<TFilter>(ControlFactory factory, out TFilter filter) where TFilter : TextureFilterBase
    {
        var texture = (ITextureSource)factory.Create(typeof(Gradient));
        texture.TextureModifierManager.Edits.AddItem(typeof(TFilter));
        filter = (TFilter)texture.TextureModifierManager.ManagerData.Items[0];
        return texture;
    }

    [Fact]
    public void WouldLoop_TheOwnTexture_IsTrue()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var texture = TextureWith<Displace>(factory, out var filter);

        Assert.True(TextureLoopRules.WouldLoop(filter, texture));
    }

    [Fact]
    public void WouldLoop_ATextureThatDisplacesWithTheOwner_IsTrue()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var a = TextureWith<Displace>(factory, out var filterA);
        var b = TextureWith<Displace>(factory, out var filterB);

        filterA.MapSelector.Edits.AddExistingItem(b);

        Assert.True(TextureLoopRules.WouldLoop(filterB, a));
    }

    [Fact]
    public void WouldLoop_ATextureThatLoopsThroughAThirdOne_IsTrue()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var a = TextureWith<Displace>(factory, out var filterA);
        var b = TextureWith<Displace>(factory, out var filterB);
        var c = TextureWith<Displace>(factory, out var filterC);

        filterA.MapSelector.Edits.AddExistingItem(b);
        filterB.MapSelector.Edits.AddExistingItem(c);

        Assert.True(TextureLoopRules.WouldLoop(filterC, a));
    }

    [Fact]
    public void WouldLoop_AnUnrelatedTexture_IsFalse()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        TextureWith<Displace>(factory, out var filter);
        var other = (ITextureSource)factory.Create(typeof(Gradient));

        Assert.False(TextureLoopRules.WouldLoop(filter, other));
    }

    [Fact]
    public void AddExistingItem_TheOwnTextureOfASetAlpha_IsRefused()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var texture = TextureWith<SetAlpha>(factory, out var filter);

        filter.AlphaSelector.Edits.AddExistingItem(texture);

        Assert.Empty(filter.AlphaSelector.ManagerData.Items);
    }

    [Fact]
    public void AddExistingItem_ATextureThatReachesTheOwnerThroughASiftHSV_IsRefused()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var a = TextureWith<SiftHSV>(factory, out var sift);
        var b = TextureWith<Displace>(factory, out var displace);

        sift.OtherSelector.Edits.AddExistingItem(b);
        displace.MapSelector.Edits.AddExistingItem(a);

        Assert.Same(b, Assert.Single(sift.OtherSelector.ManagerData.Items));
        Assert.Empty(displace.MapSelector.ManagerData.Items);
    }
}
