using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

public class DisplaceTests
{
    private static (ITextureSource Texture, Displace Filter) TextureWithDisplace(ControlFactory factory)
    {
        var texture = (ITextureSource)factory.Create(typeof(Gradient));
        texture.TextureModifierManager.Edits.AddItem(typeof(Displace));
        return (texture, (Displace)texture.TextureModifierManager.ManagerData.Items[0]);
    }

    [Fact]
    public void AddExistingItem_TheOwnTexture_IsRefused()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var (texture, filter) = TextureWithDisplace(factory);

        filter.MapSelector.Edits.AddExistingItem(texture);

        Assert.Empty(filter.MapSelector.ManagerData.Items);
    }

    [Fact]
    public void SelectedItem_TheOwnTexture_IsRefused()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var (texture, filter) = TextureWithDisplace(factory);

        filter.MapSelector.SelectedItem = texture;

        Assert.Empty(filter.MapSelector.ManagerData.Items);
        Assert.Null(filter.MapSelector.SelectedItem);
    }

    [Fact]
    public void AddExistingItem_ATextureThatDisplacesWithTheOwner_IsRefused()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var (a, filterA) = TextureWithDisplace(factory);
        var (b, filterB) = TextureWithDisplace(factory);

        filterA.MapSelector.Edits.AddExistingItem(b);
        filterB.MapSelector.Edits.AddExistingItem(a);

        Assert.Same(b, Assert.Single(filterA.MapSelector.ManagerData.Items));
        Assert.Empty(filterB.MapSelector.ManagerData.Items);
    }

    [Fact]
    public void AddExistingItem_ATextureThatLoopsThroughAThirdOne_IsRefused()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var (a, filterA) = TextureWithDisplace(factory);
        var (b, filterB) = TextureWithDisplace(factory);
        var (c, filterC) = TextureWithDisplace(factory);

        filterA.MapSelector.Edits.AddExistingItem(b);
        filterB.MapSelector.Edits.AddExistingItem(c);
        filterC.MapSelector.Edits.AddExistingItem(a);

        Assert.Empty(filterC.MapSelector.ManagerData.Items);
    }

    [Fact]
    public void AddExistingItem_AnUnrelatedTexture_IsAccepted()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var (_, filter) = TextureWithDisplace(factory);
        var other = (ITextureSource)factory.Create(typeof(Gradient));

        filter.MapSelector.Edits.AddExistingItem(other);

        Assert.Same(other, filter.MapSelector.SelectedItem);
    }
}
