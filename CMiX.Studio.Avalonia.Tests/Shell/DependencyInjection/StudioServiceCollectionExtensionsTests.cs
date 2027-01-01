// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Theme;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.DependencyInjection;

public class StudioServiceCollectionExtensionsTests
{
    [Fact]
    public void BuildServiceProvider_WithValidation_FindsEveryConstructorParameter()
    {
        using var temp = TempFolder.PathOnly("studioservices");
        var services = new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf("user"), temp.PathOf("program"), temp.PathOf("temp"));
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        Assert.Null(Record.Exception(() => services.BuildServiceProvider(options)));
    }

    [AvaloniaFact]
    public void GetRequiredService_SettingsSave_HoldsEachRegisteredSettingsFile()
    {
        using var temp = TempFolder.PathOnly("studioservices");
        var services = new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf("user"), temp.PathOf("program"), temp.PathOf("temp"));
        var fileTypes = services.Select(descriptor => descriptor.ServiceType)
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(SettingsFile<>))
            .ToList();
        using var provider = services.BuildServiceProvider();

        var files = provider.GetRequiredService<SettingsSave>().Files;

        Assert.NotEmpty(fileTypes);
        foreach (var type in fileTypes)
            Assert.Contains(files, file => ReferenceEquals(file, provider.GetRequiredService(type)));
    }

    [AvaloniaFact]
    public void AddCMiXStudio_TheUserFolder_HoldsEachSettingsFileWithItsName()
    {
        using var temp = TempFolder.PathOnly("studioservices");
        using var provider = CreateProvider(temp);

        var paths = provider.GetRequiredService<SettingsSave>().Files.Select(file => file.FilePath);

        string[] names = ["connection.json", "preferences.json", "studio-settings.json", "studio-shortcuts.json", "start-page.json"];
        Assert.Equal(names.Select(name => Path.Combine(temp.PathOf("user"), name)), paths);
    }

    [AvaloniaFact]
    public void AddCMiXStudio_TheUserFolder_HoldsThePresets()
    {
        using var temp = TempFolder.PathOnly("studioservices");
        using var provider = CreateProvider(temp);
        var mosaic = (Mosaic)provider.GetRequiredService<ControlFactory>().Create(typeof(Mosaic));

        provider.GetRequiredService<PresetFiles>().Write(mosaic.ToModel(), "Round");

        Assert.True(File.Exists(Path.Combine(temp.PathOf("user"), "Presets", nameof(MosaicModel), "Round.json")));
    }

    [Fact]
    public void AddCMiXStudio_TheProgramFolder_GivesTheShippedSettingsAndTheTheme()
    {
        using var temp = TempFolder.PathOnly("studioservices");
        temp.File(Path.Combine("program", "studio-settings.json"), "{ \"Redis\": { \"Ip\": \"10.0.0.5\" } }");
        using var provider = CreateProvider(temp);

        Assert.Equal("10.0.0.5", provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Load().Redis.Ip);
        Assert.Equal(Path.Combine(temp.PathOf("program"), "theme.json"), provider.GetRequiredService<ThemeSettingsFile>().FilePath);
    }

    [AvaloniaFact]
    public void GetRequiredService_AutoSaveTwice_GivesOneObject()
    {
        var provider = TestServiceProviderFactory.Create();

        Assert.Same(provider.GetRequiredService<AutoSave>(), provider.GetRequiredService<AutoSave>());
    }

    private static ServiceProvider CreateProvider(TempFolder temp) =>
        new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf("user"), temp.PathOf("program"), temp.PathOf("temp"))
            .BuildServiceProvider();
}
