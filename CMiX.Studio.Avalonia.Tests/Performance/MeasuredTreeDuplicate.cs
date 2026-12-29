// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The measures of a duplicate of one item of the tree and of its undo. The copy shows in the tree and in the inspector. Every layer is closed
// before the duplicate, and the inspector shows the first composition. The measured time holds the layout, and no drawing of a frame.
internal sealed class MeasuredTreeDuplicate(MeasuredScreen screen)
{
    public IReadOnlyList<ActionMeasure> MeasuresOf(string name, PrefabManager list, IControl item, Action<IControl, IControl> assertIsCopy)
    {
        IReadOnlyList<IControl> before = [.. list.ManagerData.Items];
        return
        [
            new()
            {
                Project = screen.Project.Name,
                Name = $"Duplicate {name}",
                Prepare = _ => Ready(item),
                Act = _ => screen.Run(screen.Tree.DuplicateItemByKeyCommand),
                Check = _ =>
                {
                    var copy = Assert.Single(list.ManagerData.Items.Except(before));
                    Assert.Equal(before.ToList().IndexOf(item) + 1, list.ManagerData.Items.IndexOf(copy));
                    Assert.Equal(before, list.ManagerData.Items.Where(other => !ReferenceEquals(other, copy)));
                    assertIsCopy(item, copy);
                    Assert.Same(screen.NodeOf(copy), screen.Tree.SelectedNode);
                    Assert.Same(screen.NodeOf(copy), screen.Tree.InspectedNode);
                    screen.AssertShowsTheProject();
                },
            },
            new()
            {
                Project = screen.Project.Name,
                Name = $"Undo the duplicate of {name}",
                Prepare = _ => screen.Settle(),
                Act = _ => screen.Undo(),
                Check = _ =>
                {
                    Assert.Equal(before, list.ManagerData.Items);
                    screen.AssertShowsTheProject();
                },
            },
        ];
    }

    // The clear removes the copy of the call before from the redo history, so its end is not a part of the next duplicate.
    private void Ready(IControl item)
    {
        screen.Tree.Inspect(screen.NodeOf(screen.Compositions[0]));
        screen.CloseEveryLayer();
        new MeasuredTreeAdd(screen).Select(item);
        screen.UndoManager.Clear();
    }

    public static void AssertIsCopyOfLayer(IControl item, IControl copy)
    {
        var source = Assert.IsType<Layer>(item);
        var layer = Assert.IsType<Layer>(copy);
        Assert.NotEqual(source.ID, layer.ID);
        AssertIsCopyOfList(source.ModelEntityManager, layer.ModelEntityManager);
        AssertIsCopyOfList(source.TextureModifierManager, layer.TextureModifierManager);
    }

    public static void AssertIsCopyOfComposition(IControl item, IControl copy)
    {
        var source = MeasuredScreen.LayersOf(Assert.IsType<Composition>(item));
        var copies = MeasuredScreen.LayersOf(Assert.IsType<Composition>(copy));
        Assert.Equal(source.Count, copies.Count);
        for (var i = 0; i < source.Count; i++)
            AssertIsCopyOfLayer(source[i], copies[i]);
    }

    // The same types in the same order, and no shared item.
    private static void AssertIsCopyOfList(PrefabManager source, PrefabManager copy)
    {
        Assert.Equal(source.ManagerData.Items.Select(item => item.GetType()), copy.ManagerData.Items.Select(item => item.GetType()));
        Assert.Empty(source.ManagerData.Items.Select(item => item.ID).Intersect(copy.ManagerData.Items.Select(item => item.ID)));
    }
}
