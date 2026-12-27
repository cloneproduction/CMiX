// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TransformSRTModifier = CMiX.Core.Modulation.Modifiers.TransformSRTModifier;
using ViewTransformSRTModifier = CMiX.Studio.Avalonia.Views.TransformSRTModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Transform;

// The ten value rows on the Transform SRT card.
public class TransformSRTModifierTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_ATransformSRTCard_BindsTheTenRowsInOrder()
    {
        var modifier = (TransformSRTModifier)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(TransformSRTModifier));
        var view = new ViewTransformSRTModifier { DataContext = modifier };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();

        var rows = view.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

        Assert.Equal(
            [
                "Uniform Scale",
                "Scale X", "Scale Y", "Scale Z",
                "Position X", "Position Y", "Position Z",
                "Rotation X", "Rotation Y", "Rotation Z",
            ],
            rows.Select(ControlTitle.Of));
        Assert.Equal(
            ["Uniform Scale", "Scale X", "Y", "Z", "Position X", "Y", "Z", "Rotation X", "Y", "Z"],
            rows.Select(row => row.Caption));

        object[] values =
        [
            modifier.UniformScale,
            modifier.Scale.X, modifier.Scale.Y, modifier.Scale.Z,
            modifier.Position.X, modifier.Position.Y, modifier.Position.Z,
            modifier.Rotation.X, modifier.Rotation.Y, modifier.Rotation.Z,
        ];
        Assert.All(values, (value, index) => Assert.Same(value, rows[index].DataContext));
    }
}
