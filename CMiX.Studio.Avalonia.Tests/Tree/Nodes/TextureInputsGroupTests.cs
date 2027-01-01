// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes;

// The rows of the texture inputs: the textures that a filter reads, the mask of an entity and the maps of its mesh.
public class TextureInputsGroupTests
{
    // Group A with one scene and group B with one scene. The scene of A holds one entity.
    private static Scene CreateScene() =>
        TreeFixtures.CreateScene([1, 1], scene => scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity)));

    private static Entity EntityOf(Scene scene) => (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];

    private static TreeNode EntityNode(Scene scene) => scene.Rows<EntitiesGroup>(0)[0];

    // Adds the filter to the scene of A.
    private static T AddFilter<T>(Scene scene) where T : TextureFilterBase
    {
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(T));
        return scene.Layer.TextureModifierManager.ManagerData.Items.OfType<T>().Single();
    }

    private static TreeNode FilterNode(Scene scene) => scene.Rows<FiltersGroup>(0)[0];

    private static TreeAdd TextureEntry(Scene scene) =>
        scene.Tree.Adds.GetAddGroups(FilterNode(scene)).SelectMany(group => group.Leaves).Single(item => item.Id == TreeAddIds.ForType(typeof(CheckerBoard)));

    private static TreeNode[] InputRows(TreeNode node) => node.Rows<TextureInputsGroup>();

    private static IControl Added(PrefabManager list, Type type)
    {
        list.Edits.AddItem(type);
        return list.ManagerData.Items[^1];
    }

    [Fact]
    public void Add_AMapToADisplace_ShowsOneTextureRowUnderTheFilter()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);

        var map = Added(displace.MapSelector, typeof(CheckerBoard));

        var row = Assert.Single(FilterNode(scene).Children);
        Assert.Same(map, row.Item);
        Assert.Same(displace.MapSelector, row.Owner);
        Assert.Equal(TreeCategory.Texture, row.Category);
        Assert.Equal(TextureRoles.Map, row.Tooltip);
    }

    [Fact]
    public void Add_TheOtherThenTheMatchOfASiftHSV_ShowsTheMatchRowFirst()
    {
        var scene = CreateScene();
        var sift = AddFilter<SiftHSV>(scene);

        var other = Added(sift.OtherSelector, typeof(CheckerBoard));
        var match = Added(sift.MatchSelector, typeof(BubbleNoise));

        var rows = FilterNode(scene).Children;
        Assert.Equal([match, other], rows.Select(row => row.Item));
        Assert.Equal([TextureRoles.Match, TextureRoles.Other], rows.Select(row => row.Tooltip));
    }

    [Fact]
    public void Add_AMaskTextureToAnEntity_ShowsItAfterTheTexturesAndBeforeTheModifiers()
    {
        var scene = CreateScene();
        var entity = EntityOf(scene);

        var mask = Added(entity.Texture.MaskTexture.TextureManager, typeof(CheckerBoard));
        var modifier = Added(entity.ModifierManager, typeof(TranslateModifier));
        var texture = Added(entity.Texture.DiffuseTexture.TextureManager, typeof(BubbleNoise));

        Assert.Equal([texture, mask, modifier], EntityNode(scene).Children.Select(row => row.Item));
        Assert.Equal(TextureRoles.Mask, Assert.Single(InputRows(EntityNode(scene))).Tooltip);
    }

    [Fact]
    public void Add_TheMapsOfTheMeshOfAnEntity_ShowsTheExplodeMapThenTheDisplacementMap()
    {
        var scene = CreateScene();
        var mesh = EntityOf(scene).Mesh;

        var displacement = Added(mesh.DisplacementTextureManager, typeof(CheckerBoard));
        var explode = Added(mesh.ExplodeTriangleTextureManager, typeof(BubbleNoise));

        var rows = InputRows(EntityNode(scene));
        Assert.Equal([explode, displacement], rows.Select(row => row.Item));
        Assert.Equal([TextureRoles.ExplodeMap, TextureRoles.DisplacementMap], rows.Select(row => row.Tooltip));
    }

    [Fact]
    public void Tooltip_ARowOfAnotherList_IsNull()
    {
        var scene = CreateScene();
        Added(EntityOf(scene).Texture.DiffuseTexture.TextureManager, typeof(CheckerBoard));

        Assert.Null(EntityNode(scene).Tooltip);
        Assert.Null(Assert.Single(EntityNode(scene).Rows<TexturesGroup>()).Tooltip);
    }

    [Fact]
    public void Of_FiltersOff_HidesTheRowsUnderAFilter()
    {
        var scene = CreateScene();
        var map = Added(AddFilter<Displace>(scene).MapSelector, typeof(CheckerBoard));

        var shown = TreeSnapshot.Of(scene.Tree.Roots, TreeSearchFilter.Of(new TreeViewSettings { ShowsFilters = false })).AllEntries();
        var all = TreeSnapshot.Of(scene.Tree.Roots, TreeSearchFilter.Of(new TreeViewSettings())).AllEntries();

        Assert.DoesNotContain(shown, entry => ReferenceEquals(entry.Key.Model, map));
        Assert.Contains(all, entry => ReferenceEquals(entry.Key.Model, map));
    }

    [Fact]
    public void Remove_TheMapOfADisplaceTwice_KeepsTheOpenStateOfTheFilterRow()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);
        var filter = FilterNode(scene);

        var first = Added(displace.MapSelector, typeof(CheckerBoard));
        filter.IsExpanded = false;
        displace.MapSelector.Edits.RemoveItem(first);

        Assert.Empty(filter.Children);
        Assert.False(filter.IsExpanded);

        var second = Added(displace.MapSelector, typeof(CheckerBoard));
        Assert.Same(second, Assert.Single(filter.Children).Item);
        Assert.True(filter.IsExpanded);
        displace.MapSelector.Edits.RemoveItem(second);

        Assert.Empty(filter.Children);
        Assert.True(filter.IsExpanded);
    }

    [Fact]
    public void Of_AFilterWithAnInput_HasATriangleAndACountBadge()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);
        var filter = FilterNode(scene);
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        var placeBefore = TreeLayout.Of(TreeSnapshot.Of(scene.Tree.Roots), TreeSizes.Default).PlaceOf(TreeKeys.Of(filter));

        Added(displace.MapSelector, typeof(CheckerBoard));

        var place = TreeLayout.Of(TreeSnapshot.Of(scene.Tree.Roots), TreeSizes.Default).PlaceOf(TreeKeys.Of(filter));
        Assert.False(placeBefore!.CanToggle);
        Assert.True(place!.CanToggle);
        Assert.Equal([new KindCount(TreeCategory.Texture, 1)], filter.Badges.KindCounts);
    }

    [AvaloniaFact]
    public void GetAddGroups_AFilterWithAnEmptyInput_AddsTheTextureToTheInput()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);

        TextureEntry(scene).Execute!();

        Assert.IsType<CheckerBoard>(Assert.Single(displace.MapSelector.ManagerData.Items));
    }

    [AvaloniaFact]
    public void GetAddGroups_AFilterWithAFullInput_AddsTheTextureAboveTheScene()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);
        Added(displace.MapSelector, typeof(BubbleNoise));

        var entry = TextureEntry(scene);
        entry.Execute!();

        Assert.IsType<CheckerBoard>(scene.A.LayerManager.ManagerData.Items[0]);
        Assert.Single(displace.MapSelector.ManagerData.Items);
        Assert.Equal(new ListPlace(displace.MapSelector, 1), entry.Places.Other!.Place);
    }

    [Theory]
    [InlineData(DropPosition.Before)]
    [InlineData(DropPosition.After)]
    public void CanDrop_AGroupOnATextureInputRowOfAFilter_IsFalse(DropPosition position)
    {
        var scene = CreateScene();
        Added(AddFilter<Displace>(scene).MapSelector, typeof(CheckerBoard));
        var row = Assert.Single(FilterNode(scene).Children);

        Assert.False(scene.DropRules.CanDrop(scene.NodeB, row, position));
        Assert.Null(TreeDropRules.PlaceAt(scene.NodeB, row, position));
        Assert.False(scene.DropRules.CanDrop(scene.NodeB, FilterNode(scene), DropPosition.Inside));
    }

    [AvaloniaTheory]
    [InlineData(DropPosition.Before)]
    [InlineData(DropPosition.After)]
    public void CanDrop_ATextureOfAnotherListOnATextureInputRowOfAFilter_IsFalse(DropPosition position)
    {
        var scene = CreateScene();
        Added(AddFilter<Displace>(scene).MapSelector, typeof(CheckerBoard));
        Added(EntityOf(scene).Texture.DiffuseTexture.TextureManager, typeof(BubbleNoise));
        var row = Assert.Single(FilterNode(scene).Children);
        var texture = Assert.Single(EntityNode(scene).Rows<TexturesGroup>());

        Assert.False(scene.DropRules.CanDrop(texture, row, position));
        Assert.False(scene.DropRules.CanDrop(texture, FilterNode(scene), DropPosition.Inside));
        Assert.Equal("Cannot put Texture in Filter", scene.DropRules.BlockReason(texture, FilterNode(scene)));
    }

    [Fact]
    public void Drop_ATextureInputRowAfterTheNextRowOfItsList_MovesItInTheList()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);
        var first = Added(displace.MapSelector, typeof(CheckerBoard));
        var second = Added(displace.MapSelector, typeof(BubbleNoise));
        var rows = FilterNode(scene).Children;

        var outcome = scene.Drop(rows[0], rows[1], DropPosition.After);

        Assert.True(outcome.Moved);
        Assert.Equal([second, first], displace.MapSelector.ManagerData.Items);
        Assert.Equal([second, first], FilterNode(scene).Children.Select(row => row.Item));
    }

    [Fact]
    public void Drop_ATextureInputRowOfAFilterOnAnEntity_MovesItToTheTexturesOfTheEntity()
    {
        var scene = CreateScene();
        var displace = AddFilter<Displace>(scene);
        var map = Added(displace.MapSelector, typeof(CheckerBoard));
        var row = Assert.Single(FilterNode(scene).Children);

        var outcome = scene.Drop(row, EntityNode(scene), DropPosition.Inside);

        Assert.True(outcome.Moved);
        Assert.Empty(displace.MapSelector.ManagerData.Items);
        Assert.Equal([map], EntityOf(scene).Texture.DiffuseTexture.TextureManager.ManagerData.Items);
        Assert.Empty(FilterNode(scene).Children);
    }

    [Fact]
    public void Drop_AMaskRowBeforeAMeshMapRowOfItsEntity_MovesItToThatList()
    {
        var scene = CreateScene();
        var entity = EntityOf(scene);
        var mask = Added(entity.Texture.MaskTexture.TextureManager, typeof(CheckerBoard));
        var displacement = Added(entity.Mesh.DisplacementTextureManager, typeof(BubbleNoise));
        var rows = InputRows(EntityNode(scene));

        var outcome = scene.Drop(rows[0], rows[1], DropPosition.Before);

        Assert.True(outcome.Moved);
        Assert.Empty(entity.Texture.MaskTexture.TextureManager.ManagerData.Items);
        Assert.Equal([mask, displacement], entity.Mesh.DisplacementTextureManager.ManagerData.Items);
    }
}
