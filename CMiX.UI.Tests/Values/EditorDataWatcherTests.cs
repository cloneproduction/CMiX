// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values;

public class EditorDataWatcherTests
{
    private int _calls;

    [Fact]
    public void Watch_TheSameDataTwice_CallsTheHandlerOnce()
    {
        var steps = new StepsEdit();
        var watcher = new EditorDataWatcher(Count);

        watcher.Watch(steps);
        watcher.Watch(steps);
        steps.SetValue(0, 0.5f);

        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Watch_OtherData_FollowsOnlyTheOtherData()
    {
        var first = new StepsEdit();
        var second = new StepsEdit();
        var watcher = new EditorDataWatcher(Count);

        watcher.Watch(first);
        watcher.Watch(second);
        first.SetValue(0, 0.5f);
        Assert.Equal(0, _calls);

        second.SetValue(0, 0.5f);
        Assert.Equal(1, _calls);
    }

    [Fact]
    public void Watch_Null_RemovesTheHandler()
    {
        var steps = new StepsEdit();
        var watcher = new EditorDataWatcher(Count);

        watcher.Watch(steps);
        watcher.Watch(null);
        steps.SetValue(0, 0.5f);

        Assert.Equal(0, _calls);
    }

    private void Count(object? sender, EventArgs e) => _calls++;
}
