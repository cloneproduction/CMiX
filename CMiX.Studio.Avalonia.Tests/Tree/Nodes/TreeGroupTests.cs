using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes;

public class TreeGroupTests
{
    [Fact]
    public void GroupsOf_AComposition_GivesNoFiltersGroup()
    {
        var composition = (Composition)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Composition));

        var groups = TreeGroup.GroupsOf(composition);

        Assert.DoesNotContain(groups, group => group is FiltersGroup);
        Assert.DoesNotContain(groups, group => ReferenceEquals(group.Manager, composition.TextureModifierManager));
    }
}
