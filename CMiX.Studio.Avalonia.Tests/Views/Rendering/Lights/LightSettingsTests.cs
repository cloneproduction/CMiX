// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Rendering.Lights;

public class LightSettingsTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly LightSettings settings;

    public LightSettingsTests()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        settings = ((LightEntity)factory.Create(typeof(LightEntity))).Settings;
    }

    public void Dispose() => windows.Dispose();

    private Control ViewOf(LightType type)
    {
        settings.Type.Value = type;
        var view = new CMiX.Studio.Avalonia.Views.LightSettings { DataContext = settings };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private static T Only<T>(Control view) where T : Control => view.GetVisualDescendants().OfType<T>().Single();

    private static DragValue RowOf(Control view, object value) =>
        view.GetVisualDescendants().OfType<DragValue>().Single(row => row.DataContext == value);

    private GenericValue<float> ValueOf(string property) =>
        (GenericValue<float>)typeof(LightSettings).GetProperty(property)!.GetValue(settings)!;

    [AvaloniaFact]
    public void Radius_OfAPointLight_IsVisible() =>
        Assert.True(RowOf(ViewOf(LightType.PointLight), settings.Radius).IsEffectivelyVisible);

    [AvaloniaFact]
    public void Radius_OfASpotLight_IsHidden() =>
        Assert.False(RowOf(ViewOf(LightType.SpotLight), settings.Radius).IsEffectivelyVisible);

    [AvaloniaFact]
    public void Angle_OfASpotLight_IsVisible() =>
        Assert.True(RowOf(ViewOf(LightType.SpotLight), settings.Angle).IsEffectivelyVisible);

    [AvaloniaFact]
    public void Angle_OfAPointLight_IsHidden() =>
        Assert.False(RowOf(ViewOf(LightType.PointLight), settings.Angle).IsEffectivelyVisible);

    [AvaloniaTheory]
    [InlineData(nameof(LightSettings.Intensity), LightType.AmbientLight)]
    [InlineData(nameof(LightSettings.Radius), LightType.PointLight)]
    [InlineData(nameof(LightSettings.Angle), LightType.SpotLight)]
    [InlineData(nameof(LightSettings.Softness), LightType.SpotLight)]
    public void Row_SetBelowZero_StopsAtZero(string property, LightType type)
    {
        var value = ValueOf(property);
        var row = RowOf(ViewOf(type), value);
        Assert.Equal(0, row.Minimum);
        Assert.NotEqual(0f, value.Value);

        ((IValueText)row).PasteValueText("-1");

        Assert.Equal(0f, value.Value);
    }

    [AvaloniaTheory]
    [InlineData(nameof(LightSettings.Intensity), LightType.AmbientLight)]
    [InlineData(nameof(LightSettings.Radius), LightType.PointLight)]
    [InlineData(nameof(LightSettings.Angle), LightType.SpotLight)]
    [InlineData(nameof(LightSettings.Softness), LightType.SpotLight)]
    public void Row_SetToAValue_WritesTheValueOfTheLight(string property, LightType type)
    {
        var row = RowOf(ViewOf(type), ValueOf(property));

        ((IValueText)row).PasteValueText("3");

        Assert.Equal(3f, ValueOf(property).Value);
    }

    [AvaloniaFact]
    public void Color_SetToRed_WritesTheColorOfTheLight()
    {
        var red = Color.Parse("#FFFF0000");

        Only<SelectorColor>(ViewOf(LightType.PointLight)).SelectedColor = red;

        Assert.Equal(red, Color.Parse(settings.Color.Value));
    }

    [AvaloniaFact]
    public void Type_SetToSpot_WritesTheTypeOfTheLight()
    {
        Only<ComboBoxCaptioned>(ViewOf(LightType.PointLight)).SelectedItem = LightType.SpotLight;

        Assert.Equal(LightType.SpotLight, settings.Type.Value);
    }

    [AvaloniaFact]
    public void ShowHelper_Checked_WritesTheHelperOfTheLight()
    {
        Only<ToggleButtonCaptioned>(ViewOf(LightType.PointLight)).IsChecked = true;

        Assert.True(settings.ShowHelper.Value);
    }

    [AvaloniaFact]
    public void ShowHelper_OfAnAmbientLight_IsHidden() =>
        Assert.False(Only<ToggleButtonCaptioned>(ViewOf(LightType.AmbientLight)).IsEffectivelyVisible);

    [AvaloniaFact]
    public void ShowHelper_OfADirectionalLight_IsVisible() =>
        Assert.True(Only<ToggleButtonCaptioned>(ViewOf(LightType.DirectionalLight)).IsEffectivelyVisible);

    [AvaloniaFact]
    public void ShowHelper_AfterTheTypeChangesToAmbient_Hides()
    {
        var toggle = Only<ToggleButtonCaptioned>(ViewOf(LightType.SpotLight));
        Assert.True(toggle.IsEffectivelyVisible);

        settings.Type.Value = LightType.AmbientLight;
        Dispatcher.UIThread.RunJobs();

        Assert.False(toggle.IsEffectivelyVisible);
    }

    // The rows that show are one gap apart, and the panel ends at its last row.
    [AvaloniaTheory]
    [InlineData(LightType.PointLight, 5)]
    [InlineData(LightType.SpotLight, 5)]
    [InlineData(LightType.AmbientLight, 3)]
    [InlineData(LightType.DirectionalLight, 4)]
    public void Show_ALightWithHiddenRows_LeavesNoGap(LightType type, int count)
    {
        var panel = Only<StackPanelSections>(ViewOf(type));
        var rows = panel.Children.Where(row => row.IsVisible).ToList();

        Assert.Equal(count, rows.Count);
        Assert.True(panel.Spacing > 0);
        foreach (var (above, below) in rows.Zip(rows.Skip(1)))
            Assert.Equal(panel.Spacing, below.Bounds.Y - above.Bounds.Bottom, 3);
        Assert.Equal(rows[^1].Bounds.Bottom, panel.DesiredSize.Height, 3);
    }
}
