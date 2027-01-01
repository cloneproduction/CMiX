// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Core.Tests;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Credentials;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public class SettingsFileTests
{
    [Fact]
    public void Save_ThenLoad_KeepsTheRedisAndTheInterfaceParts()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var settings = new StudioSettings
        {
            Redis = new RedisSettings { Ip = "10.0.0.5", Port = 6390, CredentialName = "cmix-redis" },
            Interface = new InterfaceSettings { ShowKeyHints = false }
        };

        file.Save(settings);
        var loaded = file.Load();

        Assert.Equal("10.0.0.5", loaded.Redis.Ip);
        Assert.Equal(6390, loaded.Redis.Port);
        Assert.Equal("cmix-redis", loaded.Redis.CredentialName);
        Assert.False(loaded.Interface.ShowKeyHints);
    }

    [Fact]
    public void Load_FileWithoutAutoSave_GivesTheDefaults()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        File.WriteAllText(file.FilePath, "{ \"Redis\": { \"Ip\": \"10.0.0.5\" } }");

        var loaded = file.Load();

        Assert.Equal("10.0.0.5", loaded.Redis.Ip);
        Assert.True(loaded.AutoSave.IsEnabled);
        Assert.Equal(2, loaded.AutoSave.Minutes);
        Assert.Equal("", loaded.AutoSave.Folder);
    }

    [Fact]
    public void Save_ThenLoad_KeepsTheAutoSavePart()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var settings = new StudioSettings
        {
            AutoSave = new AutoSaveSettings { IsEnabled = false, Minutes = 5, Folder = @"D:\CMiX Recovery" }
        };

        file.Save(settings);
        var loaded = file.Load();

        Assert.False(loaded.AutoSave.IsEnabled);
        Assert.Equal(5, loaded.AutoSave.Minutes);
        Assert.Equal(@"D:\CMiX Recovery", loaded.AutoSave.Folder);
    }

    [Fact]
    public void Load_MissingFile_ToSyncOptionsGivesAllFallbacks()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));

        var options = file.Load().ToSyncOptions();

        Assert.Equal("127.0.0.1", options.Ip);
        Assert.Equal(6379, options.Port);
        Assert.Equal(0, options.Database);
        Assert.Equal("default", options.User);
        Assert.Equal("", options.Password);
        Assert.Equal("cmix:default", options.KeyPrefix);
        Assert.Equal("Studio", options.PeerName);
        Assert.Equal("studio", options.Role);
    }

    [Fact]
    public void Load_FileWithEmptyFieldsAndZeroPort_ToSyncOptionsGivesAllFallbacks()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        File.WriteAllText(file.FilePath, "{ \"Redis\": { \"Ip\": \"\", \"Port\": 0, \"Database\": 0, \"User\": \"\", \"Password\": \"\", \"KeyPrefix\": \"\", \"PeerName\": \"\" } }");

        var options = file.Load().ToSyncOptions();

        Assert.Equal("127.0.0.1", options.Ip);
        Assert.Equal(6379, options.Port);
        Assert.Equal(0, options.Database);
        Assert.Equal("default", options.User);
        Assert.Equal("", options.Password);
        Assert.Equal("cmix:default", options.KeyPrefix);
        Assert.Equal("Studio", options.PeerName);
        Assert.Equal("studio", options.Role);
    }

    [Fact]
    public void SaveThenLoad_FullFile_RoundTrips()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var settings = new StudioSettings
        {
            Redis = new RedisSettings
            {
                Ip = "10.0.0.5",
                Port = 6400,
                Database = 2,
                User = "studio-user",
                Password = "secret",
                KeyPrefix = "cmix:studio",
                PeerName = "MyStudio",
                UseCredentialManager = true,
                CredentialName = "MyRedis"
            }
        };
        file.Save(settings);

        var loaded = file.Load();

        Assert.Equal(settings.Redis.Ip, loaded.Redis.Ip);
        Assert.Equal(settings.Redis.Port, loaded.Redis.Port);
        Assert.Equal(settings.Redis.Database, loaded.Redis.Database);
        Assert.Equal(settings.Redis.User, loaded.Redis.User);
        Assert.Equal(settings.Redis.Password, loaded.Redis.Password);
        Assert.Equal(settings.Redis.KeyPrefix, loaded.Redis.KeyPrefix);
        Assert.Equal(settings.Redis.PeerName, loaded.Redis.PeerName);
        Assert.True(loaded.Redis.UseCredentialManager);
        Assert.Equal("MyRedis", loaded.Redis.CredentialName);
    }

    [Fact]
    public void Load_BrokenFile_GivesDefaults()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        File.WriteAllText(file.FilePath, "{ not json");

        var options = file.Load().ToSyncOptions();

        Assert.Equal("127.0.0.1", options.Ip);
        Assert.Equal(6379, options.Port);
        Assert.Equal("default", options.User);
        Assert.Equal("cmix:default", options.KeyPrefix);
        Assert.Equal("Studio", options.PeerName);
        Assert.Equal("studio", options.Role);
    }

    [Fact]
    public void Load_FileWithoutCredentialFields_GivesFalseAndEmptyName()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        File.WriteAllText(file.FilePath, "{ \"Redis\": { \"Ip\": \"10.0.0.5\", \"Port\": 6400, \"Database\": 2, \"User\": \"u\", \"Password\": \"p\", \"KeyPrefix\": \"k\", \"PeerName\": \"n\" } }");

        var loaded = file.Load();

        Assert.False(loaded.Redis.UseCredentialManager);
        Assert.Equal("", loaded.Redis.CredentialName);
    }

    [Fact]
    public void Current_BeforeAnyLoad_ReadsTheDisk()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        File.WriteAllText(file.FilePath, "{ \"Redis\": { \"Ip\": \"10.0.0.5\" }, \"Interface\": { \"ShowKeyHints\": false } }");

        var current = file.Current;

        Assert.Equal("10.0.0.5", current.Redis.Ip);
        Assert.False(current.Interface.ShowKeyHints);
    }

    [Fact]
    public void SaveCurrent_FirstSettingsWithNoChange_WritesThem()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(Path.Combine(temp.Path, "CMiX", StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        var saves = 0;
        file.Saved += (_, _) => saves++;

        Assert.Equal("10.0.0.5", file.Load().Redis.Ip);
        Assert.False(file.IsUnread);
        Assert.False(File.Exists(file.FilePath));

        file.SaveCurrent();
        file.SaveCurrent();

        Assert.Equal(1, saves);
        Assert.Equal("10.0.0.5", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void Load_FirstSettingsChangedAfterTheSave_KeepsTheSettingsOfTheUser()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var path = temp.PathOf(StudioSettings.FileName);
        new SettingsFile<StudioSettings>(path, () => SettingsWith("10.0.0.5")).SaveCurrent();

        var loaded = new SettingsFile<StudioSettings>(path, () => SettingsWith("10.0.0.6")).Load();

        Assert.Equal("10.0.0.5", loaded.Redis.Ip);
    }

    // A file with the name of the folder stands for a folder that refuses the write.
    [Fact]
    public void SaveCurrent_TheWriteOfTheFirstSettingsFails_KeepsThemAndTriesAgain()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var blocker = temp.File("CMiX");
        var file = new SettingsFile<StudioSettings>(Path.Combine(blocker, StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        file.Load();

        Assert.ThrowsAny<IOException>(file.SaveCurrent);
        Assert.ThrowsAny<IOException>(file.SaveCurrent);
        Assert.Equal("10.0.0.5", file.Current.Redis.Ip);

        File.Delete(blocker);
        file.SaveCurrent();

        Assert.Equal("10.0.0.5", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void SaveCurrent_NullFirstSettings_WritesNothing()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => null);

        Assert.Equal("127.0.0.1", file.Load().ToSyncOptions().Ip);
        file.SaveCurrent();
        file.SaveCurrent();

        Assert.False(File.Exists(file.FilePath));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    public void Load_AFileThatCannotBeRead_NeverAsksForTheFirstSettings(string text)
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var asked = 0;
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, text), () =>
        {
            asked++;
            return SettingsWith("10.0.0.5");
        });

        Assert.Equal("127.0.0.1", file.Load().ToSyncOptions().Ip);
        Assert.Equal("127.0.0.1", file.Load().ToSyncOptions().Ip);

        Assert.True(file.IsUnread);
        Assert.Equal(0, asked);
    }

    [Fact]
    public void Load_LockedFile_NeverAsksForTheFirstSettings()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var asked = 0;
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{}"), () =>
        {
            asked++;
            return SettingsWith("10.0.0.5");
        });

        using (File.Open(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            file.Load();
            file.Load();
        }

        Assert.True(file.IsUnread);
        Assert.Equal(0, asked);
    }

    [Fact]
    public void Load_MissingFileTwice_GivesAnObjectOfItsOwnToEachCall()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        file.Load().Redis.Ip = "10.0.0.6";

        Assert.Equal("10.0.0.5", file.Load().Redis.Ip);
    }

    [Fact]
    public void Save_Called_MakesTheSettingsCurrent()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var settings = new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.5" } };

        file.Save(settings);

        Assert.Same(settings, file.Current);
    }

    [Fact]
    public void SaveCurrent_AfterAChangeOfCurrent_WritesTheDisk()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        file.Current.Interface.ShowKeyHints = false;

        file.SaveCurrent();

        Assert.False(new SettingsFile<StudioSettings>(file.FilePath).Load().Interface.ShowKeyHints);
    }

    // A lock on the temporary file stands for a write that fails.
    [Fact]
    public void Save_WriteFails_KeepsTheOldFileAndTheNextSaveCurrentWrites()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        file.Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.5" } });

        using (File.Open(file.FilePath + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
        {
            var changed = new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.6" } };
            Assert.Throws<IOException>(() => file.Save(changed));
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.Equal("10.0.0.5", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
        }

        file.SaveCurrent();

        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
        Assert.False(File.Exists(file.FilePath + ".tmp"));
    }

    [Theory]
    [InlineData("{ \"Redis\": { \"Ip\": \"10.0.0.5\" ")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("\0\0\0\0")]
    [InlineData("[1, 2]")]
    [InlineData("{ \"Redis\": \"10.0.0.5\" }")]
    public void SaveCurrent_TheFileCannotBeRead_KeepsOneCopyOfIt(string text)
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, text));
        var copy = file.FilePath + SettingsFile<StudioSettings>.UnreadSuffix;
        var bytes = File.ReadAllBytes(file.FilePath);

        Assert.Equal("127.0.0.1", file.Load().ToSyncOptions().Ip);
        Assert.True(file.IsUnread);
        Assert.Equal(bytes, File.ReadAllBytes(file.FilePath));
        Assert.False(File.Exists(copy));

        file.Current.Redis.Ip = "10.0.0.6";
        file.SaveCurrent();
        Assert.False(file.IsUnread);
        Assert.Equal(bytes, File.ReadAllBytes(copy));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);

        file.Current.Redis.Ip = "10.0.0.7";
        file.SaveCurrent();
        Assert.Equal(bytes, File.ReadAllBytes(copy));
        Assert.Equal("10.0.0.7", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void SaveCurrent_MissingFile_MakesNoCopy()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        file.Load();
        Assert.False(file.IsUnread);

        file.Current.Redis.Ip = "10.0.0.6";
        file.SaveCurrent();
        file.Current.Redis.Ip = "10.0.0.7";
        file.SaveCurrent();

        Assert.Equal("10.0.0.7", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
        Assert.False(File.Exists(file.FilePath + SettingsFile<StudioSettings>.UnreadSuffix));
    }

    [Fact]
    public void SaveCurrent_TheFileAppearsAndNothingChanged_KeepsTheFile()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        file.Load();
        File.WriteAllText(file.FilePath, AppearedText);

        file.SaveCurrent();
        file.SaveCurrent();

        Assert.Equal(AppearedText, File.ReadAllText(file.FilePath));
        Assert.False(File.Exists(CopyOf(file)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveCurrent_TheFileAppearsAndTheUserChanged_KeepsOneCopyOfIt(bool hasFirstSettings)
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => hasFirstSettings ? SettingsWith("10.0.0.5") : null);
        file.Load();
        File.WriteAllText(file.FilePath, AppearedText);

        file.Current.Redis.Ip = "10.0.0.6";
        file.SaveCurrent();
        Assert.Equal(AppearedText, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);

        file.Current.Redis.Ip = "10.0.0.7";
        file.SaveCurrent();
        Assert.Equal(AppearedText, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.7", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void Save_TheFileAppears_KeepsOneCopyOfIt()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        file.Load();
        File.WriteAllText(file.FilePath, AppearedText);

        file.Save(SettingsWith("10.0.0.6"));
        Assert.Equal(AppearedText, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);

        file.Save(SettingsWith("10.0.0.7"));
        Assert.Equal(AppearedText, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.7", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    // The first write fails before the file appears, the second one after.
    [Fact]
    public void SaveCurrent_TheFileAppearsAndTheWriteFails_KeepsACopyAtTheNextSave()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        file.Load();
        file.Current.Redis.Ip = "10.0.0.6";

        using (File.Open(file.FilePath + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Assert.Throws<IOException>(file.SaveCurrent);
            File.WriteAllText(file.FilePath, AppearedText);
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.Equal(AppearedText, File.ReadAllText(file.FilePath));
        }

        file.SaveCurrent();

        Assert.Equal(AppearedText, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void SaveCurrent_TheFileAppearsAndTheCopyFails_WritesNothingUntilTheCopyWorks()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName), () => SettingsWith("10.0.0.5"));
        file.Load();
        File.WriteAllText(file.FilePath, AppearedText);
        File.WriteAllText(CopyOf(file), "older");
        file.Current.Redis.Ip = "10.0.0.6";

        using (File.Open(CopyOf(file), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.Equal(AppearedText, File.ReadAllText(file.FilePath));
        }

        file.SaveCurrent();

        Assert.Equal(AppearedText, File.ReadAllText(CopyOf(file)));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    // Its own thread ends the lock: a busy thread pool could end it too late.
    [Fact]
    public void Load_FileLockedForAMoment_ReadsTheFile()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{ \"Redis\": { \"Ip\": \"10.0.0.5\" } }"));
        file.Load();
        var fileLock = File.Open(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
        var release = new Thread(() =>
        {
            Thread.Sleep(30);
            fileLock.Dispose();
        }) { Priority = ThreadPriority.Highest };

        release.Start();
        var loaded = file.Load();
        release.Join();

        Assert.Equal("10.0.0.5", loaded.Redis.Ip);
        Assert.False(file.IsUnread);
        Assert.Equal("10.0.0.5", file.Load().Redis.Ip);
    }

    [Fact]
    public void SaveCurrent_LockedFile_FailsUntilTheLockEndsAndThenKeepsACopy()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        const string text = "{ \"Redis\": { \"Ip\": \"10.0.0.5\" } }";
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, text));
        var copy = file.FilePath + SettingsFile<StudioSettings>.UnreadSuffix;

        using (File.Open(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Equal("127.0.0.1", file.Load().ToSyncOptions().Ip);
            Assert.True(file.IsUnread);
            file.Current.Redis.Ip = "10.0.0.6";
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.True(file.IsUnread);
        }

        Assert.Equal(text, File.ReadAllText(file.FilePath));
        Assert.False(File.Exists(copy));

        file.SaveCurrent();

        Assert.Equal(text, File.ReadAllText(copy));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void Save_ADamagedFileThatNothingRead_KeepsOneCopyOfIt()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{ not json"));
        var copy = file.FilePath + SettingsFile<StudioSettings>.UnreadSuffix;
        var bytes = File.ReadAllBytes(file.FilePath);

        file.Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.6" } });
        Assert.Equal(bytes, File.ReadAllBytes(copy));
        Assert.Equal("10.0.0.6", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);

        file.Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.7" } });
        Assert.Equal(bytes, File.ReadAllBytes(copy));
        Assert.Equal("10.0.0.7", new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);
    }

    [Fact]
    public void Change_Called_ChangesCurrentAndThenRaisesChanged()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var seen = new List<string>();
        file.Changed += (_, _) => seen.Add(file.Current.Redis.Ip);

        file.Change(settings => settings.Redis.Ip = "10.0.0.6");
        file.Change(settings => settings.Redis.Ip = "10.0.0.7");

        Assert.Equal(["10.0.0.6", "10.0.0.7"], seen);
        Assert.False(File.Exists(file.FilePath));
    }

    [Fact]
    public void Saved_AfterAWriteThatWorks_IsRaisedWithTheNewFileOnTheDisk()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var seen = new List<string>();
        file.Saved += (_, _) => seen.Add(new SettingsFile<StudioSettings>(file.FilePath).Load().Redis.Ip);

        file.Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.6" } });
        file.Current.Redis.Ip = "10.0.0.7";
        file.SaveCurrent();

        Assert.Equal(["10.0.0.6", "10.0.0.7"], seen);
    }

    [Fact]
    public void Saved_AWriteThatFailsOrNothingToWrite_IsNotRaised()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        var raised = 0;
        file.Saved += (_, _) => raised++;

        file.SaveCurrent();
        Assert.Equal(0, raised);

        using (File.Open(file.FilePath + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Assert.Throws<IOException>(() => file.Save(new StudioSettings()));
            Assert.Throws<IOException>(file.SaveCurrent);
        }

        Assert.Equal(0, raised);

        file.SaveCurrent();
        file.SaveCurrent();
        Assert.Equal(1, raised);
    }

    // The settings are the defaults, so only the failed write tells SaveCurrent to write again.
    [Fact]
    public void Save_TheCopyFails_WritesNothingAndTheNextSaveCurrentTriesAgain()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{ not json"));
        var copy = temp.File(StudioSettings.FileName + SettingsFile<StudioSettings>.UnreadSuffix, "older");
        file.Load();

        using (File.Open(copy, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Throws<IOException>(() => file.Save(new StudioSettings()));
            Assert.Throws<IOException>(file.SaveCurrent);
            Assert.Equal("{ not json", File.ReadAllText(file.FilePath));
            Assert.True(file.IsUnread);
        }

        file.SaveCurrent();

        Assert.Equal("{ not json", File.ReadAllText(copy));
        Assert.False(file.IsUnread);
        var saved = new SettingsFile<StudioSettings>(file.FilePath);
        saved.Load();
        Assert.False(saved.IsUnread);
    }

    [Fact]
    public void SaveCurrent_WithoutAChange_WritesNoFile()
    {
        using var temp = TempFolder.Create("studiosettingsfile");
        var file = new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName));
        _ = file.Current;

        file.SaveCurrent();

        Assert.False(File.Exists(file.FilePath));
    }

    [Fact]
    public void FilePath_FromTheTestProvider_IsNotTheFileOfTheStudio()
    {
        var provider = TestServiceProviderFactory.Create();

        var file = provider.GetRequiredService<SettingsFile<StudioSettings>>();

        Assert.DoesNotContain(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), file.FilePath);
        Assert.StartsWith(Path.GetTempPath(), file.FilePath);
    }

    [Fact]
    public void GetService_TheTestProvider_GivesTheFakeCredentialStore()
    {
        var provider = TestServiceProviderFactory.Create();

        var store = provider.GetRequiredService<ICredentialStore>();

        Assert.IsType<FakeCredentialStore>(store);
    }

    private const string AppearedText = "{ \"Redis\": { \"Ip\": \"10.0.0.9\" } }";

    private static string CopyOf(SettingsFile<StudioSettings> file) => file.FilePath + SettingsFile<StudioSettings>.UnreadSuffix;

    private static StudioSettings SettingsWith(string ip) => new() { Redis = new RedisSettings { Ip = ip } };
}
