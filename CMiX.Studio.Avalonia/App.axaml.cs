// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CMiX.Core.DependencyInjection;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.UI;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        StudioIcons.Register();
        AvaloniaXamlLoader.Load(this);
        // A value editor hands its value; the value opens its own drag.
        ValueDragSource.BeginDragHandler = BeginDragOf;
        GlobalInput.Install();
        // Registered last so explicit templates declared in views win over the reflection locator.
        DataTemplates.Add(new Views.ViewModelToViewTemplate());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddCMiXCore();
            serviceCollection.AddCMiXStudio(StudioSettings.DefaultPath, StudioSettings.ShippedPath, ShortcutMap.DefaultPath,
                                            StartPageSettings.DefaultPath, Path.GetTempPath());

            IServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            serviceProvider.GetRequiredService<CrashSave>().Install();
            desktop.MainWindow = serviceProvider.GetRequiredService<StudioStartup>().Start(Resources);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static CMiX.UI.Values.IValueDrag? BeginDragOf(object? value)
    {
        if (value is not IDraggable draggable)
            return null;

        return new ValueDragOfEditor(draggable.BeginDrag());
    }
}
