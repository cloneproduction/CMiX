// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using CMiX.UI.Panels;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using AmbientOcclusion = CMiX.Core.Rendering.AmbientOcclusion;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Rendering;

public class AmbientOcclusionTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly AmbientOcclusion ambientOcclusion;

    public AmbientOcclusionTests()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        ambientOcclusion = ((Layer)factory.Create(typeof(Layer))).AmbientOcclusion;
    }

    public void Dispose() => windows.Dispose();

    private Control Show()
    {
        var view = new CMiX.Studio.Avalonia.Views.AmbientOcclusion { DataContext = ambientOcclusion };
        windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private DragValue RowOf(object value) =>
        Show().GetVisualDescendants().OfType<DragValue>().Single(row => row.DataContext == value);

    [AvaloniaFact]
    public void Rows_OfTheCard_AreInTheOrderOfThePlan()
    {
        var view = Show();

        var captions = view.GetVisualDescendants().OfType<DragValue>()
            .OrderBy(row => row.TranslatePoint(default, view)!.Value.Y)
            .Select(row => row.Caption);

        Assert.Equal(["Intensity", "Projection Scale", "Sample Count", "Bias", "Radius", "Blur Count", "Radius", "Edge Sharpness"], captions);
    }

    [AvaloniaFact]
    public void ProjectionScale_ChangedInTheRow_WritesTheValue()
    {
        ((IValueText)RowOf(ambientOcclusion.ProjectionScale)).PasteValueText("2");

        Assert.Equal(2f, ambientOcclusion.ProjectionScale.Value);
    }

    [AvaloniaTheory]
    [InlineData(nameof(AmbientOcclusion.Intensity))]
    [InlineData(nameof(AmbientOcclusion.Samples))]
    [InlineData(nameof(AmbientOcclusion.SampleRadius))]
    [InlineData(nameof(AmbientOcclusion.BlurCount))]
    [InlineData(nameof(AmbientOcclusion.BlurRadius))]
    [InlineData(nameof(AmbientOcclusion.EdgeSharpness))]
    public void Row_SetBelowZero_StopsAtZero(string property)
    {
        var value = typeof(AmbientOcclusion).GetProperty(property)!.GetValue(ambientOcclusion)!;
        var row = RowOf(value);
        Assert.Equal(0, row.Minimum);
        Assert.NotEqual(0, NumberOf(value));

        ((IValueText)row).PasteValueText("-1");

        Assert.Equal(0, NumberOf(value));
    }

    private static double NumberOf(object value)
    {
        if (value is GenericValue<int> integer)
            return integer.Value;

        return ((GenericValue<float>)value).Value;
    }

    [AvaloniaTheory]
    [InlineData(nameof(AmbientOcclusion.SampleBias))]
    [InlineData(nameof(AmbientOcclusion.ProjectionScale))]
    public void Row_WithNoMinimumSetBelowZero_KeepsTheValue(string property)
    {
        var value = (GenericValue<float>)typeof(AmbientOcclusion).GetProperty(property)!.GetValue(ambientOcclusion)!;
        var row = RowOf(value);
        Assert.Equal(DragValue.MinimumProperty.GetDefaultValue(typeof(DragValue)), row.Minimum);

        ((IValueText)row).PasteValueText("-1");

        Assert.Equal(-1f, value.Value);
    }

    [AvaloniaTheory]
    [InlineData(nameof(AmbientOcclusion.SampleBias), "Sample Bias")]
    [InlineData(nameof(AmbientOcclusion.SampleRadius), "Sample Radius")]
    [InlineData(nameof(AmbientOcclusion.BlurRadius), "Blur Radius")]
    public void Title_OfAFieldWithAShortCaption_IsTheFullName(string property, string title)
    {
        var value = typeof(AmbientOcclusion).GetProperty(property)!.GetValue(ambientOcclusion)!;

        Assert.Equal(title, ControlTitle.Of(RowOf(value)));
    }

    [AvaloniaFact]
    public void IsExpanded_CloseAndOpenTheSection_WritesTheStateToTheAmbientOcclusion()
    {
        var section = Show().GetVisualDescendants().OfType<ExpanderIndented>().Single();
        Assert.True(section.IsExpanded);

        section.IsExpanded = false;
        Assert.False(ambientOcclusion.IsExpanded);

        section.IsExpanded = true;
        Assert.True(ambientOcclusion.IsExpanded);
    }
}
