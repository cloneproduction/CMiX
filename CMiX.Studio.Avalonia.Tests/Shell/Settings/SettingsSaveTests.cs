// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class SettingsSaveTests : IDisposable
{
    private const string Damaged = "{ not json";

    private readonly TempFolder temp = TempFolder.Create("settingssave");
    private readonly FakeTimeProvider time = new();
    private readonly Log log;
    private readonly SettingsFile<StudioSettings> file;

    public SettingsSaveTests()
    {
        log = new Log(time);
        file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
    }

    public void Dispose() => temp.Dispose();

    private SettingsSave Create(params ISettingsFile[] files) => new(files, log, time);

    private SettingsSave Attached(params ISettingsFile[] files)
    {
        var save = Create(files);
        save.Attach();
        return save;
    }

    private static void ChangeIp(SettingsFile<StudioSettings> target, string ip) => target.Change(settings => settings.Redis.Ip = ip);

    private static string SavedIp(SettingsFile<StudioSettings> target) =>
        new SettingsFile<StudioSettings>(target.FilePath).Load().Redis.Ip;

    private static string CopyOf(SettingsFile<StudioSettings> target) => target.FilePath + SettingsFile<StudioSettings>.UnreadSuffix;

    private static FileStream Lock(string path) => File.Open(path, FileMode.OpenOrCreate, FileAccess.Read, FileShare.None);

    // A lock on the temporary file stands for a disk that refuses the write.
    private static FileStream RefuseWrites(SettingsFile<StudioSettings> target) => Lock(target.FilePath + ".tmp");

    private void FireAfter(double seconds)
    {
        time.Now += (long)(seconds * time.TimestampFrequency);
        time.FireDueTimers();
    }

    private void Pass(double seconds)
    {
        FireAfter(seconds);
        Dispatcher.UIThread.RunJobs();
    }

    private void AssertOneEntry(LogLevel level, string start)
    {
        var entry = Assert.Single(log.All);
        Assert.Equal(level, entry.Level);
        Assert.Equal(1, entry.Count);
        Assert.StartsWith(start, entry.Text);
    }

    private void AssertOneFailure() => AssertOneEntry(LogLevel.Error, StudioSettings.FileName + " is not saved: ");

    private void AssertOneWarning() => AssertOneEntry(LogLevel.Warning, StudioSettings.FileName + " cannot be read.");

    [AvaloniaFact]
    public void Change_OneSecondLater_WritesTheFile()
    {
        Attached(file);

        ChangeIp(file, "10.0.0.6");
        Pass(0.9);
        Assert.False(File.Exists(file.FilePath));
        Pass(0.1);
        Assert.Equal("10.0.0.6", SavedIp(file));

        ChangeIp(file, "10.0.0.7");
        Pass(0.9);
        Assert.Equal("10.0.0.6", SavedIp(file));
        Pass(0.1);
        Assert.Equal("10.0.0.7", SavedIp(file));
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public void Change_ASecondChange_StartsTheSecondAgain()
    {
        Attached(file);

        ChangeIp(file, "10.0.0.6");
        Pass(0.9);
        ChangeIp(file, "10.0.0.7");
        Pass(0.9);
        Assert.False(File.Exists(file.FilePath));

        Pass(0.1);
        Assert.Equal("10.0.0.7", SavedIp(file));
    }

    [AvaloniaFact]
    public void Change_BeforeThePostOfTheOldTimer_StartsTheSecondAgain()
    {
        Attached(file);
        ChangeIp(file, "10.0.0.6");
        FireAfter(1);

        ChangeIp(file, "10.0.0.7");
        Dispatcher.UIThread.RunJobs();
        Assert.False(File.Exists(file.FilePath));

        Pass(1);
        Assert.Equal("10.0.0.7", SavedIp(file));
    }

    [AvaloniaFact]
    public void Change_LockedUnreadFile_LogsOneFailureAndTheNextChangeWritesAndKeepsACopy()
    {
        const string text = "{ \"Redis\": { \"Ip\": \"10.0.0.5\" } }";
        temp.File(StudioSettings.FileName, text);

        using (Lock(file.FilePath))
        {
            file.Load();
            Assert.True(file.IsUnread);
            Attached(file);
            AssertOneWarning();
            log.All.Clear();

            ChangeIp(file, "10.0.0.6");
            Pass(1);
            ChangeIp(file, "10.0.0.7");
            Pass(1);
            AssertOneFailure();
        }

        Assert.Equal(text, File.ReadAllText(file.FilePath));
        Assert.False(File.Exists(CopyOf(file)));

        ChangeIp(file, "10.0.0.8");
        Pass(1);

        Assert.Equal(text, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.8", SavedIp(file));
        AssertOneFailure();
    }

    [AvaloniaFact]
    public void Change_TheDiskRefusesTheWrite_KeepsTheValueAndTheNextChangeWrites()
    {
        Attached(file);

        using (RefuseWrites(file))
        {
            ChangeIp(file, "10.0.0.6");
            Pass(1);
            ChangeIp(file, "10.0.0.7");
            Pass(1);
            Assert.False(File.Exists(file.FilePath));
            Assert.Equal("10.0.0.7", file.Current.Redis.Ip);
            AssertOneFailure();
        }

        file.Change(settings => settings.Redis.Port = 6390);
        Pass(1);

        Assert.Equal("10.0.0.7", SavedIp(file));
        AssertOneFailure();
    }

    [AvaloniaFact]
    public void SaveAll_AfterTwoFailures_WritesAndLogsNoSecondLine()
    {
        var save = Attached(file);

        using (RefuseWrites(file))
        {
            ChangeIp(file, "10.0.0.6");
            save.SaveAll();
            save.SaveAll();
            Assert.False(File.Exists(file.FilePath));
            AssertOneFailure();
        }

        save.SaveAll();

        Assert.Equal("10.0.0.6", SavedIp(file));
        AssertOneFailure();
    }

    [AvaloniaFact]
    public void SaveAll_TheFirstFileFails_WritesTheSecond()
    {
        var second = new SettingsFile<StudioSettings>(temp.PathOf("second.json"));
        var save = Attached(file, second);

        using (RefuseWrites(file))
        {
            ChangeIp(file, "10.0.0.6");
            ChangeIp(second, "10.0.0.7");
            save.SaveAll();
            Assert.False(File.Exists(file.FilePath));
            Assert.Equal("10.0.0.7", SavedIp(second));

            ChangeIp(second, "10.0.0.8");
            save.SaveAll();
            Assert.Equal("10.0.0.8", SavedIp(second));
            AssertOneFailure();
        }

        save.SaveAll();
        Assert.Equal("10.0.0.6", SavedIp(file));
    }

    [AvaloniaFact]
    public void SaveAll_TwoFilesFailTwice_LogsOneLinePerFile()
    {
        var second = new SettingsFile<StudioSettings>(temp.PathOf("second.json"));
        var save = Attached(file, second);

        using (RefuseWrites(file))
        using (RefuseWrites(second))
        {
            ChangeIp(file, "10.0.0.6");
            ChangeIp(second, "10.0.0.7");
            save.SaveAll();
            save.SaveAll();
        }

        Assert.Equal(2, log.All.Count);
        Assert.All(log.All, entry => Assert.Equal(1, entry.Count));
        Assert.Single(log.All, entry => entry.Text.StartsWith(StudioSettings.FileName + " is not saved: "));
        Assert.Single(log.All, entry => entry.Text.StartsWith("second.json is not saved: "));
    }

    [AvaloniaFact]
    public void Detach_BeforeThePostOfTheTimer_WritesNothingUntilSaveAll()
    {
        var save = Attached(file);
        ChangeIp(file, "10.0.0.6");
        FireAfter(1);

        save.Detach();
        Dispatcher.UIThread.RunJobs();
        Assert.False(File.Exists(file.FilePath));

        ChangeIp(file, "10.0.0.7");
        Assert.Equal(0, time.TimerCount);
        Pass(1);
        Assert.False(File.Exists(file.FilePath));

        save.SaveAll();
        Assert.Equal("10.0.0.7", SavedIp(file));
    }

    [AvaloniaFact]
    public void Detach_ThenAttach_SavesAChangeAgain()
    {
        var save = Attached(file);
        save.Detach();

        save.Attach();
        ChangeIp(file, "10.0.0.6");
        Pass(1);

        Assert.Equal("10.0.0.6", SavedIp(file));
    }

    [AvaloniaFact]
    public void Attach_AWaitingChange_SavesItAndMakesNoTimer()
    {
        ChangeIp(file, "10.0.0.6");

        Attached(file);

        Assert.Equal("10.0.0.6", SavedIp(file));
        Assert.Equal(0, time.TimerCount);
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public void Attach_Twice_DoesNothingTheSecondTime()
    {
        temp.File(StudioSettings.FileName, Damaged);
        var save = Attached(file);
        file.Current.Redis.Ip = "10.0.0.6";

        save.Attach();

        Assert.Equal(Damaged, File.ReadAllText(file.FilePath));
        AssertOneWarning();

        save.Detach();
        ChangeIp(file, "10.0.0.7");
        Pass(1);
        Assert.Equal(Damaged, File.ReadAllText(file.FilePath));
    }

    [AvaloniaFact]
    public void Attach_AnUnreadFileThatNothingLoaded_Warns()
    {
        temp.File(StudioSettings.FileName, Damaged);
        Assert.False(file.IsUnread);

        Attached(file);

        AssertOneWarning();
        Assert.Equal(Damaged, File.ReadAllText(file.FilePath));
        Assert.False(File.Exists(CopyOf(file)));
    }

    [AvaloniaFact]
    public void Attach_AnUnreadFileWithAWaitingChange_SavesAndWarns()
    {
        temp.File(StudioSettings.FileName, Damaged);
        ChangeIp(file, "10.0.0.6");
        Assert.True(file.IsUnread);

        Attached(file);

        AssertOneWarning();
        Assert.Equal(Damaged, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.6", SavedIp(file));
    }
}
