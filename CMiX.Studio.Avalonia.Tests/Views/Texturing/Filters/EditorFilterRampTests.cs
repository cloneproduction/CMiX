// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Colors;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Edge = CMiX.Core.Texturing.Filters.Edge;
using GradientMap = CMiX.Core.Texturing.Filters.GradientMap;
using Threshold = CMiX.Core.Texturing.Filters.Threshold;
using ViewEdge = CMiX.Studio.Avalonia.Views.Edge;
using ViewGradientMap = CMiX.Studio.Avalonia.Views.GradientMap;
using ViewThreshold = CMiX.Studio.Avalonia.Views.Threshold;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters;

// EditorFilterRamp: the Ramp, Cycles and Phase rows of Edge, GradientMap and Threshold.
public class EditorFilterRampTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static T Create<T>() =>
        (T)(object)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(T));

    private EditorFilterRamp Show(Control view)
    {
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        window.Settle();
        return view.GetVisualDescendants().OfType<EditorFilterRamp>().Single();
    }

    private static void AssertRows(EditorFilterRamp part, object ramp, object cycles, object phase)
    {
        var editor = part.GetVisualDescendants().OfType<EditorRampValue>().Single();
        var rows = part.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

        Assert.Same(ramp, editor.Value);
        Assert.Equal("Ramp", editor.Caption);
        Assert.Equal([cycles, phase], rows.Select(row => row.DataContext));
        Assert.Equal(0, rows[0].Minimum);
    }

    [AvaloniaFact]
    public void Show_AnEdgeWithTheRampSectionOpen_BindsTheThreeRows()
    {
        var edge = Create<Edge>();
        edge.RampIsExpanded = true;

        var part = Show(new ViewEdge { DataContext = edge });

        AssertRows(part, edge.Ramp, edge.Cycles, edge.Phase);
    }

    [AvaloniaFact]
    public void Show_AThresholdWithTheRampSectionOpen_BindsTheThreeRows()
    {
        var threshold = Create<Threshold>();
        threshold.RampIsExpanded = true;

        var part = Show(new ViewThreshold { DataContext = threshold });

        AssertRows(part, threshold.Ramp, threshold.Cycles, threshold.Phase);
    }

    [AvaloniaFact]
    public void Show_AGradientMapWithTheRampSectionOpen_BindsTheThreeRows()
    {
        var gradientMap = Create<GradientMap>();
        gradientMap.RampIsExpanded = true;

        var part = Show(new ViewGradientMap { DataContext = gradientMap });

        AssertRows(part, gradientMap.Ramp, gradientMap.Cycles, gradientMap.Phase);
    }

    [AvaloniaFact]
    public void Show_AGradientMapWithTheRampSectionOpen_ShowsSoftenAfterThePart()
    {
        var gradientMap = Create<GradientMap>();
        gradientMap.RampIsExpanded = true;
        var view = new ViewGradientMap { DataContext = gradientMap };

        var part = Show(view);
        var soften = view.GetVisualDescendants().OfType<DragValueModulatable>().Single(row => row.DataContext == gradientMap.Soften);
        var bottomOfPart = part.TranslatePoint(new Point(0, part.Bounds.Height), view)!.Value.Y;
        var topOfSoften = soften.TranslatePoint(new Point(), view)!.Value.Y;

        Assert.Same(part.GetVisualParent(), soften.GetVisualParent());
        Assert.True(topOfSoften > bottomOfPart, $"Soften starts at {topOfSoften}, the part ends at {bottomOfPart}.");
    }
}
