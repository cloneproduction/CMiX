// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

// The values that a line shows, without its view.
public class EngineRowTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(6998, 7)]
    [InlineData(7002, 7)]
    [InlineData(120000, 120)]
    public void Seconds_OfATimerThatIsNotExact_AreWhole(int milliseconds, int seconds)
    {
        var row = EngineRows.Running("A");
        row.Age = TimeSpan.FromMilliseconds(milliseconds);
        row.LostFor = TimeSpan.FromMilliseconds(milliseconds);

        Assert.Equal(seconds, row.LateSeconds);
        Assert.Equal(seconds, row.LostSeconds);
    }

    [Fact]
    public void Vram_OfAReport_IsInGigabytesOf1024()
    {
        var row = EngineRows.Running("A", EngineRows.Report with { VramUsed = 3 * EngineRows.Gigabyte / 2 });

        Assert.Equal(1.5, row.VramGigabytes);
        Assert.Equal(24, row.VramTotalGigabytes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    public void Vram_WithNoTotal_IsMissing(long? total)
    {
        var row = EngineRows.Running("A", EngineRows.Report with { VramTotal = total });

        Assert.Null(row.VramGigabytes);
        Assert.Null(row.VramTotalGigabytes);
        Assert.False(row.IsVramHigh);
    }

    [Theory]
    [InlineData(89.9, false)]
    [InlineData(90, true)]
    [InlineData(100, true)]
    public void IsHigh_AtTheLimit_StartsAt90(double percent, bool isHigh)
    {
        var row = EngineRows.Running("A", EngineRows.LoadedReport(percent));

        Assert.Equal((isHigh, isHigh, isHigh), (row.IsGpuHigh, row.IsVramHigh, row.IsCpuHigh));
    }

    // The report of the last reading stays in the row when the readings stop.
    [Theory]
    [InlineData(EngineState.Unknown)]
    [InlineData(EngineState.OtherVersion)]
    [InlineData(EngineState.Lost)]
    public void Numbers_OfAnEngineThatDoesNotFollow_AreMissing(EngineState state)
    {
        var row = EngineRows.InState(state);

        Assert.NotNull(row.Report);
        Assert.Equal([null, null, null, null, null, null],
            new[] { row.GpuPercent, row.VramGigabytes, row.VramTotalGigabytes, row.CpuPercent, row.SlowestFrame, row.FramesPerSecond });
        Assert.False(row.IsGpuHigh || row.IsVramHigh || row.IsCpuHigh);
    }

    [Fact]
    public void FramesPerSecond_OfALateEngine_GivesItsPlaceToTheLateness()
    {
        var row = EngineRows.InState(EngineState.Late);

        Assert.Null(row.FramesPerSecond);
        Assert.Equal(20, row.SlowestFrame);
        Assert.Equal(73, row.GpuPercent);
    }

    [Theory]
    [InlineData(20, "20 ms")]
    [InlineData(4999, "4999 ms")]
    [InlineData(5000, "5 s")]
    [InlineData(55405, "55 s")]
    public void SlowestFrameText_FromTheLimit_IsInSeconds(double milliseconds, string text)
    {
        var row = EngineRows.Running("A", EngineRows.Report with { SlowestFrame = milliseconds });

        Assert.Equal(text, row.SlowestFrameText);
    }

    // Each value that follows from the state or the report tells its change.
    [Fact]
    public void PropertyChanged_AfterAStateAndAReport_TellsEachValue()
    {
        var row = EngineRows.Running("A");
        var values = typeof(EngineRow).GetProperties().ToDictionary(property => property.Name, property => property.GetValue(row));
        var told = new HashSet<string?>();
        row.PropertyChanged += (_, e) => told.Add(e.PropertyName);

        EngineRows.ShowLate(row, 7);
        EngineRows.ShowFrozen(row, 55);
        EngineRows.ShowLost(row, 13);
        row.State = EngineState.OtherVersion;
        row.State = EngineState.Unknown;
        row.State = EngineState.Running;
        row.Report = EngineRows.LongestReport;

        var changed = typeof(EngineRow).GetProperties().Where(property => !Equals(values[property.Name], property.GetValue(row))).Select(property => property.Name);
        Assert.Subset(told, changed.ToHashSet<string?>());
        Assert.Superset(
            new HashSet<string?> { nameof(EngineRow.IsLate), nameof(EngineRow.IsFrozen), nameof(EngineRow.SlowestFrameText), nameof(EngineRow.IsLost), nameof(EngineRow.IsUnknown), nameof(EngineRow.IsOtherVersion), nameof(EngineRow.IsUnsynced), nameof(EngineRow.LateSeconds), nameof(EngineRow.LostSeconds) },
            told);
    }
}
