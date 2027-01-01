// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Linq;
using System.Text.Json;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

// The ids of the last added types in state.json: newest first, Kept in the file, Shown in a popup.
public class RecentAddsStateTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("recentadds");

    public void Dispose() => temp.Dispose();

    [Fact]
    public void Remember_AnIdTwice_KeepsItOnceAtTheTop()
    {
        var file = FileOf("{}");
        var state = new RecentAddsState(file);

        state.Remember("a");
        state.Remember("b");
        state.Remember("a");

        Assert.Equal(["a", "b"], file.Current.RecentAdds);
    }

    [Fact]
    public void Remember_MoreThanKept_DropsTheOldest()
    {
        var file = FileOf("{}");
        var state = new RecentAddsState(file);

        for (var index = 0; index <= RecentAddsState.Kept; index++)
            state.Remember("id" + index);

        var ids = file.Current.RecentAdds!;
        Assert.Equal(RecentAddsState.Kept, ids.Count);
        Assert.Equal("id" + RecentAddsState.Kept, ids[0]);
        Assert.DoesNotContain("id0", ids);
    }

    [Fact]
    public void IdsAmong_IdsThePopupCannotTake_SkipsThem()
    {
        var state = StateOf("{}");
        state.Remember("filter");
        state.Remember("modulator");
        state.Remember("source");

        Assert.Equal(new[] { "source", "filter" }.Take(RecentAddsState.Shown), state.IdsAmong(new HashSet<string> { "filter", "source" }));
    }

    [Fact]
    public void IdsAmong_MoreThanShown_GivesShown()
    {
        var file = FileOf("{}");
        var state = new RecentAddsState(file);
        var available = new HashSet<string>();
        for (var index = 0; index < RecentAddsState.Shown + 3; index++)
        {
            state.Remember("id" + index);
            available.Add("id" + index);
        }

        var ids = state.IdsAmong(available);

        Assert.Equal(file.Current.RecentAdds!.Take(RecentAddsState.Shown), ids);
    }

    [Fact]
    public void Load_AFileWithoutRecentAdds_GivesAnEmptyHistory()
    {
        var state = StateOf("{ \"EngineListCount\": 12 }");

        Assert.Empty(state.IdsAmong(new HashSet<string> { "a" }));
    }

    [Fact]
    public void SaveCurrent_AfterRemember_WritesTheKeyRecentAdds()
    {
        var file = FileOf("{ \"EngineListCount\": 12 }");
        var state = new RecentAddsState(file);

        state.Remember("b");
        state.Remember("a");
        file.SaveCurrent();

        using var saved = JsonDocument.Parse(File.ReadAllText(file.FilePath));
        var ids = saved.RootElement.GetProperty("RecentAdds");
        Assert.Equal(["a", "b"], ids.EnumerateArray().Select(id => id.GetString()));
    }

    [Fact]
    public void Remember_AnId_RaisesChangedOfTheFile()
    {
        var file = FileOf("{ \"RecentAdds\": null }");
        var state = new RecentAddsState(file);
        var raised = 0;
        file.Changed += (_, _) => raised++;

        state.Remember("a");
        Assert.Equal(1, raised);
        state.Remember("b");
        Assert.Equal(2, raised);
        Assert.Equal(["b", "a"], file.Current.RecentAdds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Remember_WithAChangeOfTheEngineCount_KeepsBothChanges(bool isIdFirst)
    {
        var file = FileOf("{}");
        var state = new RecentAddsState(file);
        var look = new InterfaceState(new SettingsFile<PreferencesSettings>(temp.PathOf(PreferencesSettings.FileName)), file);
        look.Load();

        if (isIdFirst)
        {
            state.Remember("a");
            file.SaveCurrent();
            look.EngineListCount = 12;
        }
        else
        {
            look.EngineListCount = 12;
            file.SaveCurrent();
            state.Remember("a");
        }

        file.SaveCurrent();

        var saved = new SettingsFile<StateSettings>(file.FilePath).Load();
        Assert.Equal(["a"], saved.RecentAdds);
        Assert.Equal(12, saved.EngineListCount);
    }

    private RecentAddsState StateOf(string json) => new(FileOf(json));

    private SettingsFile<StateSettings> FileOf(string json) => new(temp.File(StateSettings.FileName, json));
}
