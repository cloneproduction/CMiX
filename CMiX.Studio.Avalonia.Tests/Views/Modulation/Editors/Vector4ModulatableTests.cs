// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class Vector4ModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Caption_WithAName_NamesTheFourRows()
    {
        var filter = (ColorMatrix)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(ColorMatrix));
        var view = new Vector4Modulatable { Caption = "Gain", DataContext = filter.Scale };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 200 });
        window.Show();
        window.Settle();

        var rows = view.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

        Assert.Equal(["Gain X", "Y", "Z", "W"], rows.Select(row => row.Caption));
        Assert.Equal([null, "Gain Y", "Gain Z", "Gain W"], rows.Select(ControlTitle.GetText));
        Assert.Equal([filter.Scale.X, filter.Scale.Y, filter.Scale.Z, filter.Scale.W], rows.Select(row => row.DataContext));
    }
}
