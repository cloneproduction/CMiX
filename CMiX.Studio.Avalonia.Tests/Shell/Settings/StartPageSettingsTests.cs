// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class StartPageSettingsTests : IDisposable
{
    private const string Damaged = "{ not json";

    private static readonly DateTimeOffset firstTime = new(2027, 1, 1, 20, 30, 15, TimeSpan.FromHours(8));
    private static readonly DateTimeOffset secondTime = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);

    private readonly TempFolder temp = TempFolder.Create("startpagesettings");
    private readonly SettingsFile<StartPageSettings> file;

    public StartPageSettingsTests()
    {
        file = new SettingsFile<StartPageSettings>(temp.PathOf(StartPageSettings.FileName));
    }

    public void Dispose() => temp.Dispose();

    private static void AddTwoProjects(StartPageSettings settings)
    {
        settings.RecentProjects.Add(new RecentProjectSettings { Path = @"D:\Shows\First.cmix", OpenedAt = firstTime });
        settings.RecentProjects.Add(new RecentProjectSettings { Path = @"D:\Shows\Second.cmix", OpenedAt = secondTime });
    }

    [Fact]
    public void SaveCurrent_ThenLoad_KeepsTheProjectsAndTheirTimes()
    {
        file.Change(AddTwoProjects);

        file.SaveCurrent();
        var loaded = new SettingsFile<StartPageSettings>(file.FilePath).Load();

        Assert.Collection(loaded.RecentProjects,
            first =>
            {
                Assert.Equal(@"D:\Shows\First.cmix", first.Path);
                Assert.Equal(firstTime, first.OpenedAt);
            },
            second =>
            {
                Assert.Equal(@"D:\Shows\Second.cmix", second.Path);
                Assert.Equal(secondTime, second.OpenedAt);
            });
    }

    [Fact]
    public void SaveCurrent_AnUnknownKeyInTheFile_StaysAfterAChange()
    {
        temp.File(StartPageSettings.FileName, "{ \"KeyOfANewerStudio\": [\"D:/Shows/First.cmix\"] }");

        file.Change(settings => settings.ProjectsFolder = "D:/Shows");
        file.SaveCurrent();

        using var saved = JsonDocument.Parse(File.ReadAllText(file.FilePath));
        Assert.Equal("D:/Shows/First.cmix", saved.RootElement.GetProperty("KeyOfANewerStudio")[0].GetString());
        Assert.Equal("D:/Shows", saved.RootElement.GetProperty("ProjectsFolder").GetString());
    }

    // Connect in Preferences replaces all the studio settings and saves them.
    [Fact]
    public void Save_TheStudioSettings_LeavesTheRecentProjects()
    {
        file.Change(AddTwoProjects);
        file.SaveCurrent();
        var before = File.ReadAllText(file.FilePath);
        var studioFile = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));

        studioFile.Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.6" } });

        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(studioFile.FilePath).Load().Redis.Ip);
        Assert.Equal(before, File.ReadAllText(file.FilePath));
    }

    [AvaloniaFact]
    public void Attach_ADamagedFile_GivesAnEmptyListAWarningAndACopy()
    {
        temp.File(StartPageSettings.FileName, Damaged);
        var provider = TestServiceProviderFactory.Create(services => services.AddSingleton(_ => file));
        var save = provider.GetRequiredService<SettingsSave>();

        Assert.Empty(file.Current.RecentProjects);
        save.Attach();
        save.Detach();

        var entry = Assert.Single(provider.GetRequiredService<Log>().All);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.StartsWith(StartPageSettings.FileName + " cannot be read.", entry.Text);

        file.Change(AddTwoProjects);
        save.SaveAll();

        Assert.Equal(Damaged, File.ReadAllText(file.FilePath + SettingsFile<StartPageSettings>.UnreadSuffix));
        Assert.Equal(2, new SettingsFile<StartPageSettings>(file.FilePath).Load().RecentProjects.Count);
    }

    [Fact]
    public void FilePath_FromTheTestProvider_IsInTheTempFolderOfTheTest()
    {
        var provider = TestServiceProviderFactory.Create();

        var path = provider.GetRequiredService<SettingsFile<StartPageSettings>>().FilePath;

        Assert.Equal(provider.GetRequiredService<TempFolder>().PathOf(Path.Combine("user", StartPageSettings.FileName)), path);
    }
}
