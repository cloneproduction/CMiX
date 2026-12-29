// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Shell.Networking;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

public class TrafficHistoryTests
{
    private readonly TrafficHistory history = new();

    [Fact]
    public void AddSecond_WithACountThatGrows_GivesTheEditsOfEachSecond()
    {
        history.AddSecond(5);
        history.AddSecond(5);
        history.AddSecond(16);

        Assert.Equal([5, 0, 11], history.Values);
        Assert.Equal(11, history.PerSecond);
    }

    [Fact]
    public void AddSecond_MoreThanAMinute_KeepsTheNewestSixty()
    {
        long sent = 0;
        for (var second = 1; second <= 62; second++)
            history.AddSecond(sent += second);

        Assert.Equal(Enumerable.Range(3, 60).Select(second => (double)second), history.Values);
    }

    // A graph draws only a new list.
    [Fact]
    public void AddSecond_WithNoEdit_GivesANewList()
    {
        for (var second = 0; second < 61; second++)
            history.AddSecond(0);
        var values = history.Values;

        history.AddSecond(0);

        Assert.NotSame(values, history.Values);
        Assert.Equal(60, values.Count);
    }

    [Fact]
    public void AddSecond_WithACountThatWentDown_GivesZeroForThatSecond()
    {
        for (var round = 1; round <= 2; round++)
        {
            history.Restart(0);
            history.AddSecond(100);
            history.AddSecond(3);
            history.AddSecond(10);

            Assert.Equal([100, 0, 7], history.Values);
        }
    }

    [Fact]
    public void Restart_WithACount_ForgetsTheSecondsAndCountsFromThere()
    {
        for (var round = 1; round <= 2; round++)
        {
            history.AddSecond(1000);

            history.Restart(500);
            Assert.Empty(history.Values);
            Assert.Equal(0, history.PerSecond);

            history.AddSecond(502);
            Assert.Equal([2], history.Values);
        }
    }
}
