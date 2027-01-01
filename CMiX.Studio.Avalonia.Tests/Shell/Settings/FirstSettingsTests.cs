// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Settings;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings;

public sealed class FirstSettingsTests : IDisposable
{
    private const string Shipped = "{ \"Redis\": { \"Ip\": \"10.0.0.5\" }, \"Interface\": { \"Language\": \"tr\" } }";

    private readonly TempFolder temp = TempFolder.Create("firstsettings");

    public void Dispose() => temp.Dispose();

    private FirstSettings Create() => new(temp.PathOf("user"), temp.PathOf("program"));

    private void Ship(string text) => temp.File(Path.Combine("program", StudioSettings.FileName), text);

    [Fact]
    public void Studio_ShippedFile_GivesItsSettings()
    {
        Ship(Shipped);

        var settings = Create().Studio();

        Assert.Equal("10.0.0.5", settings?.Redis.Ip);
        Assert.Equal("tr", settings?.Interface.Language);
    }

    [Fact]
    public void Studio_CalledTwice_GivesAnObjectOfItsOwnToEachCall()
    {
        Ship(Shipped);
        var first = Create();
        first.Studio()!.Redis.Ip = "10.0.0.6";

        Assert.Equal("10.0.0.5", first.Studio()?.Redis.Ip);
    }

    [Fact]
    public void Studio_NoShippedFile_GivesNull() => Assert.Null(Create().Studio());

    [Fact]
    public void Studio_DamagedShippedFile_GivesNull()
    {
        Ship("{ not json");

        Assert.Null(Create().Studio());
    }

    [AvaloniaFact]
    public void Attach_ShippedFileAndNoFileOfTheUser_WritesItsSettingsIntoTheUserFolder()
    {
        Ship(Shipped);
        using var provider = new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf("user"), temp.PathOf("program"), temp.PathOf("temp"))
            .BuildServiceProvider();
        var file = provider.GetRequiredService<SettingsFile<StudioSettings>>();
        var save = provider.GetRequiredService<SettingsSave>();
        Assert.Equal("10.0.0.5", file.Current.Redis.Ip);

        save.Attach();
        save.Detach();

        var saved = new SettingsFile<StudioSettings>(Path.Combine(temp.PathOf("user"), StudioSettings.FileName)).Load();
        Assert.Equal("10.0.0.5", saved.Redis.Ip);
        Assert.Equal("tr", saved.Interface.Language);
    }
}
