// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

public class TreeEntriesWatchTests
{
    private readonly Scene scene = CreateScene([1]);
    private readonly TreeViewSettings toggles = new();
    private readonly TreeRebuildQueue queue = new(() => { });
    private readonly TreeEntriesWatch watch;

    public TreeEntriesWatchTests()
    {
        watch = new TreeEntriesWatch(queue, new TreeSurfaces(new PanelTreeEntries()));
    }

    private void Start()
    {
        watch.Start(toggles);
        watch.WatchRows(scene.Tree.Roots);
    }

    private bool Posts(Action change)
    {
        queue.Run();
        change();
        return queue.IsPosted;
    }

    private void ToggleRow() => scene.LayerNode.IsExpanded = !scene.LayerNode.IsExpanded;

    private void ToggleHidden() => scene.Layer.Hidden.Value = !scene.Layer.Hidden.Value;

    [AvaloniaFact]
    public void HiddenChanged_ARowHides_PostsOnlyWithVisibleOnly()
    {
        Start();
        Assert.False(Posts(ToggleHidden));

        toggles.ShowsVisibleOnly = true;

        Assert.True(Posts(ToggleHidden));
    }

    [AvaloniaFact]
    public void WatchToggles_OtherToggles_LeavesTheTogglesBefore()
    {
        var other = new TreeViewSettings();
        Start();

        watch.WatchToggles(other);

        Assert.False(Posts(() => toggles.ShowsFilters = false));
        Assert.True(Posts(() => other.ShowsFilters = false));
    }

    [AvaloniaFact]
    public void Stop_AfterASecondStart_PostsNothing()
    {
        toggles.ShowsVisibleOnly = true;
        Start();
        watch.Stop();
        Start();
        Assert.True(Posts(ToggleRow));
        Assert.True(Posts(ToggleHidden));
        Assert.True(Posts(() => toggles.ShowsFilters = false));

        watch.Stop();

        Assert.False(Posts(ToggleRow));
        Assert.False(Posts(ToggleHidden));
        Assert.False(Posts(() => toggles.ShowsFilters = true));
    }
}
