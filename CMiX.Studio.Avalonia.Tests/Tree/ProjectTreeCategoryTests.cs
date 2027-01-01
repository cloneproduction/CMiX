using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// A node of the tree knows its kind, and how many composables are around it.
public class ProjectTreeCategoryTests
{
    private static ProjectTree CreateTree()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        var layer = (Layer)composition.LayerManager.ManagerData.Items[0];
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var entity = (Entity)layer.ModelEntityManager.ManagerData.Items[0];
        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        return TreeFixtures.CreateTree(provider);
    }

    private static TreeNode Child<T>(TreeNode node) where T : TreeGroup => node.Rows<T>()[0];

    [Fact]
    public void Build_EveryEntry_HasTheKindOfItsItems()
    {
        var composition = CreateTree().CompositionNodes()[0];
        var layer = composition.Children[0];
        var entity = Child<EntitiesGroup>(layer);
        var modifier = Child<ModifiersGroup>(entity);

        Assert.Equal(TreeCategory.Composition, composition.Category);
        Assert.Equal(TreeCategory.Layer, layer.Category);
        Assert.Equal(TreeCategory.Entity, entity.Category);
        Assert.Equal(TreeCategory.Filter, Child<FiltersGroup>(layer).Category);
        Assert.Equal(TreeCategory.Modifier, modifier.Category);
    }

    [Fact]
    public void KindDepth_AnEntry_CountsTheChangesOfKindDownToIt()
    {
        var composition = CreateTree().CompositionNodes()[0];
        var layer = composition.Children[0];
        var entity = Child<EntitiesGroup>(layer);
        var modifier = Child<ModifiersGroup>(entity);

        Assert.Equal(0, composition.KindDepth);
        Assert.Equal(1, layer.KindDepth);
        Assert.Equal(2, entity.KindDepth);
        Assert.Equal(3, modifier.KindDepth);
        Assert.Equal(2, Child<FiltersGroup>(layer).KindDepth);
    }

    [Fact]
    public void Add_ALayerLater_GivesItTheKindAndTheDepthOfALayer()
    {
        var tree = CreateTree();
        var composition = tree.CompositionNodes()[0];
        var source = (Composition)composition.Item!;

        source.LayerManager.Edits.AddItem(typeof(Layer));

        var added = composition.Rows<LayersGroup>().Last();
        Assert.Equal(TreeCategory.Layer, added.Category);
        Assert.Equal(1, added.KindDepth);
    }
}
