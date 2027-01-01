// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Entries;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Entries;

public class TreeNodeWatchTests
{
    [AvaloniaFact]
    public void Changed_AMarkOfTheSearch_IsRaisedOneTimeForEachMark()
    {
        var scene = CreateScene([1]);
        var changes = CountChanges(scene, out _);

        scene.LayerNode.Search.ShowSearchLook(scene.LayerNode.Header);
        scene.LayerNode.Search.HasSearchMatchBelow = true;

        Assert.Equal(2, changes());
    }

    [AvaloniaFact]
    public void Unwatch_AMarkOfTheSearch_RaisesNoChange()
    {
        var scene = CreateScene([1]);
        var changes = CountChanges(scene, out var watch);

        watch.Unwatch();
        scene.LayerNode.Search.ShowSearchLook(scene.LayerNode.Header);
        scene.LayerNode.Search.HasSearchMatchBelow = true;

        Assert.Equal(0, changes());
    }

    [Fact]
    public void HiddenChanged_AnEyeAndASolo_IsRaisedUntilUnwatch()
    {
        var scene = CreateScene([2]);
        var changes = 0;
        var watch = new TreeNodeWatch();
        watch.HiddenChanged += (_, _) => changes++;
        watch.Watch(scene.Tree.Roots);

        scene.LayerOfA(0).Hidden.Value = true;
        Assert.Equal(1, changes);

        scene.LayerOfA(0).Solo.Value = true;
        Assert.Equal(2, changes);

        watch.Unwatch();
        scene.LayerOfA(0).Hidden.Value = false;
        scene.LayerOfA(0).Solo.Value = false;
        Assert.Equal(2, changes);
    }

    private static Func<int> CountChanges(Scene scene, out TreeNodeWatch watch)
    {
        var changes = 0;
        watch = new TreeNodeWatch();
        watch.Changed += (_, _) => changes++;
        watch.Watch(scene.Tree.Roots);
        return () => changes;
    }
}
