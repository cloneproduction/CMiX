// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Rendering.Cameras;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Rendering.Cameras;

public class CameraSettingsTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly CameraSettings settings;

    public CameraSettingsTests()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        settings = ((Camera)factory.Create(typeof(Camera))).Settings;
    }

    public void Dispose() => windows.Dispose();

    private DragValue RowOf(object value)
    {
        var view = new CMiX.Studio.Avalonia.Views.CameraSettings { DataContext = settings };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view.GetVisualDescendants().OfType<DragValue>().Single(row => row.DataContext == value);
    }

    [AvaloniaTheory]
    [InlineData(nameof(CameraSettings.NearClip))]
    [InlineData(nameof(CameraSettings.FarClip))]
    [InlineData(nameof(CameraSettings.Distance))]
    [InlineData(nameof(CameraSettings.FOV))]
    [InlineData(nameof(CameraSettings.OrthographicSize))]
    public void Row_SetBelowZero_StopsAtZero(string property)
    {
        var value = (CMiX.Foundation.BaseControls.GenericValue<float>)typeof(CameraSettings).GetProperty(property)!.GetValue(settings)!;
        var row = RowOf(value);
        Assert.Equal(0, row.Minimum);
        Assert.NotEqual(0f, value.Value);

        ((IValueText)row).PasteValueText("-1");

        Assert.Equal(0f, value.Value);
    }

    [AvaloniaFact]
    public void Yaw_SetBelowZero_KeepsTheValue()
    {
        var row = RowOf(settings.Yaw);
        Assert.Equal(DragValue.MinimumProperty.GetDefaultValue(typeof(DragValue)), row.Minimum);

        ((IValueText)row).PasteValueText("-1");

        Assert.Equal(-1f, settings.Yaw.Value);
    }

    [AvaloniaFact]
    public void Show_TheTargetRow_StartsWithTheCaptionTargetX() =>
        Assert.Equal("Target X", RowOf(settings.Target.X).Caption);
}
