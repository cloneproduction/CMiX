// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using CMiX.UI.Positioning;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using GridModifier = CMiX.Core.Modulation.Modifiers.GridModifier;
using ViewGridModifier = CMiX.Studio.Avalonia.Views.GridModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Spread;

public class GridModifierViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_AGridCard_HasThreeJoinedWholeNumberRowsForCount()
    {
        var modifier = (GridModifier)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(GridModifier));
        var view = new ViewGridModifier { DataContext = modifier };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 400 });
        window.Show();
        window.Settle();

        var rows = view.GetVisualDescendants().OfType<DragValueIntegerModulatable>().ToList();
        var dragValues = rows.Select(row => row.GetVisualDescendants().OfType<DragValueInteger>().Single()).ToList();

        Assert.Equal([modifier.Count.X, modifier.Count.Y, modifier.Count.Z], rows.Select(row => row.DataContext));
        Assert.Equal(["Count X", "Y", "Z"], dragValues.Select(dragValue => dragValue.Caption));
        Assert.Equal(["Count X", "Count Y", "Count Z"], dragValues.Select(ControlTitle.Of));
        Assert.All(dragValues, dragValue => Assert.Equal(1.0, dragValue.Minimum));
        Assert.Equal(
            [ControlPosition.Top, ControlPosition.Middle, ControlPosition.Bottom],
            dragValues.Select(PositionedControl.GetPosition));
    }
}
