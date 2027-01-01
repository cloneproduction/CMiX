// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The cursor during a search when the project changes: it stays on its entry, else it goes to the nearest match.
public class ProjectTreeSearchEditTests
{
    private static TreeNode NodeOf(Scene scene, object item) => scene.All().Single(node => ReferenceEquals(node.Item, item));

    private static PrefabManager FiltersOf(Scene scene, int layer) => scene.LayerOfA(layer).TextureModifierManager;

    private static IControl[] ItemsOf(Scene scene, int layer) => FiltersOf(scene, layer).ManagerData.Items.ToArray();

    // One composition with one layer for each list of filters.
    private static Scene WithFilters(params Type[][] filters) => CreateScene([filters.Length], scene =>
    {
        for (var layer = 0; layer < filters.Length; layer++)
            foreach (var filter in filters[layer])
                FiltersOf(scene, layer).Edits.AddItem(filter);
    });

    private static void RemoveAtCursor(Scene scene) => scene.Tree.ItemCommands.RemoveItemByKeyCommand.Execute(null);

    [AvaloniaFact]
    public void RemoveItem_TwiceOnTheSelectedMatch_RemovesTwoFiltersOfTheSameLayer()
    {
        var scene = WithFilters([typeof(Echo)], [typeof(Echo), typeof(Blur), typeof(Echo), typeof(Echo)]);
        var first = ItemsOf(scene, 0);
        var second = ItemsOf(scene, 1);
        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Selection.SelectByClick(NodeOf(scene, second[2]));

        RemoveAtCursor(scene);
        Assert.True(scene.Tree.Selection.CursorNode!.Search.IsSearchMatch);
        RemoveAtCursor(scene);

        Assert.Equal(first, ItemsOf(scene, 0));
        Assert.Equal(2, ItemsOf(scene, 1).Length);
        Assert.Contains(second[1], ItemsOf(scene, 1));
    }

    // Enter in the search field moves the cursor and not the selection.
    [AvaloniaFact]
    public void RemoveItem_TwiceWithTheSelectionInAnotherLayer_RemovesTwoFiltersOfTheSameLayer()
    {
        var scene = WithFilters([typeof(Echo)], [typeof(Echo), typeof(Echo), typeof(Echo)]);
        var first = ItemsOf(scene, 0);
        var second = ItemsOf(scene, 1);
        scene.Tree.Selection.SelectByClick(NodeOf(scene, first[0]));
        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Selection.CursorNode = NodeOf(scene, second[0]);

        RemoveAtCursor(scene);
        RemoveAtCursor(scene);

        Assert.Equal(first, ItemsOf(scene, 0));
        Assert.Equal([second[2]], ItemsOf(scene, 1));
    }

    [AvaloniaFact]
    public void RemoveItem_TheLastMatchOfALayer_MovesTheCursorToTheNearestMatch()
    {
        var scene = WithFilters([typeof(Echo)], [typeof(Echo)], [typeof(Blur)], [typeof(Echo)]);
        var nearest = NodeOf(scene, ItemsOf(scene, 1)[0]);
        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Selection.SelectByClick(NodeOf(scene, ItemsOf(scene, 3)[0]));

        RemoveAtCursor(scene);

        Assert.Same(nearest, scene.Tree.Selection.CursorNode);
    }

    [AvaloniaFact]
    public void RemoveItem_InAnotherLayer_KeepsTheCursor()
    {
        var scene = WithFilters([typeof(Echo), typeof(Echo)], [typeof(Echo)]);
        var cursor = NodeOf(scene, ItemsOf(scene, 1)[0]);
        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Selection.SelectByClick(cursor);

        FiltersOf(scene, 0).Edits.RemoveItem(ItemsOf(scene, 0)[0]);

        Assert.Same(cursor, scene.Tree.Selection.CursorNode);
    }

    [AvaloniaFact]
    public void Rename_AnotherEntryThatThenMatches_KeepsTheCursor()
    {
        var scene = WithFilters([typeof(Blur)], [typeof(Echo)]);
        var cursor = NodeOf(scene, ItemsOf(scene, 1)[0]);
        scene.Tree.Search.SearchText = "Echo";
        Assert.Same(cursor, scene.Tree.Selection.CursorNode);

        ((IPrefab)ItemsOf(scene, 0)[0]).Name.Value = "Echo too";

        Assert.Equal(2, scene.Tree.Search.SearchMatchCount);
        Assert.Same(cursor, scene.Tree.Selection.CursorNode);
    }
}
