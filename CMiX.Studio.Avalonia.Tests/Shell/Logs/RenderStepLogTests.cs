// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Logs;

// The Studio writes the render list to the Log after each batch of changes, when the Preferences toggle is on.
public class RenderStepLogTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (Log Log, InterfaceState Settings, Composition Group) Show()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var group = (Composition)viewModel.Project.CompositionManager.SelectedItem;
        group.LayerManager.Edits.AddItem(typeof(Layer));
        group.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        return (provider.GetRequiredService<Log>(), provider.GetRequiredService<InterfaceState>(), group);
    }

    [AvaloniaFact]
    public void Changed_ToggleOn_WritesOneEntry()
    {
        var (log, settings, group) = Show();
        settings.LogRenderList = true;
        var before = log.All.Count;

        group.LayerManager.Edits.MoveItem(0, 1);
        group.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();

        Assert.Equal(before + 1, log.All.Count);
        var entry = log.All[^1];
        Assert.Equal(LogLevel.Info, entry.Level);
        Assert.StartsWith("Output 1", entry.Text);
        Assert.True(entry.Text.Split(Environment.NewLine).Length > 2);

        group.LayerManager.Edits.MoveItem(0, 1);
        TestServiceProviderFactory.Pump();

        Assert.Equal(before + 2, log.All.Count);
    }

    [AvaloniaFact]
    public void Changed_ToggleOff_WritesNothing()
    {
        var (log, settings, group) = Show();
        settings.LogRenderList = true;
        settings.LogRenderList = false;
        var before = log.All.Count;

        group.LayerManager.Edits.MoveItem(0, 1);
        TestServiceProviderFactory.Pump();
        group.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();

        Assert.Equal(before, log.All.Count);
    }

    [AvaloniaFact]
    public void Changed_ToTheSameList_WritesNothing()
    {
        var (log, settings, group) = Show();
        settings.LogRenderList = true;
        var before = log.All.Count;

        group.LayerManager.Edits.MoveItem(0, 1);
        group.LayerManager.Edits.MoveItem(0, 1);
        TestServiceProviderFactory.Pump();
        group.LayerManager.Edits.MoveItem(0, 1);
        group.LayerManager.Edits.MoveItem(0, 1);
        TestServiceProviderFactory.Pump();

        Assert.Equal(before, log.All.Count);
    }
}
