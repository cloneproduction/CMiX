// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewTransformTexture = CMiX.Studio.Avalonia.Views.TransformTexture;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters;

// The transform rows of the Transform filter.
public class TransformTextureViewTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly TransformTexture filter =
        (TransformTexture)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TransformTexture));

    public void Dispose() => windows.Dispose();

    private List<DragValueModulatable> ShowRows()
    {
        var view = new ViewTransformTexture { DataContext = filter };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 1600 });
        window.Show();
        window.Settle();
        return view.GetVisualDescendants().OfType<DragValueModulatable>().Where(row => row.IsEffectivelyVisible).ToList();
    }

    private static DragValue DragValueOf(DragValueModulatable row) => row.GetVisualDescendants().OfType<DragValue>().Single();

    private List<ModulatableValue<float>> ValuesInOrder() =>
        [filter.UniformScale, .. filter.Scale.Bindables, filter.Rotation, .. filter.Offset.Bindables];

    [AvaloniaFact]
    public void Show_TheTransform_HasTheRowsInTheirOrderWithTheirCaptions()
    {
        var rows = ShowRows();

        Assert.Equal(ValuesInOrder(), rows.Select(row => row.DataContext));
        Assert.Equal(["Uniform Scale", "Scale X", "Y", "Rotation", "Offset X", "Y"], rows.Select(row => DragValueOf(row).Caption));
    }

    [AvaloniaFact]
    public void Edit_EachRowOfTheTransform_ChangesItsValueOfTheFilter()
    {
        var dragValues = ShowRows().Select(DragValueOf).ToList();

        for (var i = 0; i < dragValues.Count; i++)
            dragValues[i].Value = 2 + i;

        Assert.Equal([2f, 3f, 4f, 5f, 6f, 7f], ValuesInOrder().Select(value => value.Value));
    }

    [AvaloniaFact]
    public void Show_TheTransform_GivesEachAssignButtonTheModulatorsOfTheFilter()
    {
        var buttons = ShowRows().Select(row => row.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single()).ToList();

        Assert.Equal(6, buttons.Count);
        Assert.All(buttons, button => Assert.Same(filter.ModulatorManager, button.ModulatorManager));
        Assert.All(buttons, button => Assert.True(button.IsVisible));
    }
}
