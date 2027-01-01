// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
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
            .AddCMiXStudio(temp.PathOf(StudioSettings.FileName), temp.PathOf("shipped.json"), temp.PathOf(ShortcutMap.FileName),
                           temp.PathOf(StartPageSettings.FileName), temp.Path);
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        Assert.Null(Record.Exception(() => services.BuildServiceProvider(options)));
    }

    [AvaloniaFact]
    public void GetRequiredService_SettingsSave_HoldsEachRegisteredSettingsFile()
    {
        using var temp = TempFolder.PathOnly("studioservices");
        var services = new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf(StudioSettings.FileName), temp.PathOf("shipped.json"), temp.PathOf(ShortcutMap.FileName),
                           temp.PathOf(StartPageSettings.FileName), temp.Path);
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
    public void GetRequiredService_AutoSaveTwice_GivesOneObject()
    {
        var provider = TestServiceProviderFactory.Create();

        Assert.Same(provider.GetRequiredService<AutoSave>(), provider.GetRequiredService<AutoSave>());
    }
}
