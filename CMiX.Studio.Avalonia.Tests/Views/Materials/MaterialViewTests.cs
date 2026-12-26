// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Materials;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Materials;

public class MaterialViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaTheory]
    [InlineData(PipelineType.Metallic, "Metalness", "Roughness")]
    [InlineData(PipelineType.Specular, "Glossiness", "Specularity")]
    public void Show_APipeline_ShowsTheRowsOfTheMaterial(PipelineType pipeline, string first, string second)
    {
        var material = (CMiX.Core.Materials.Material)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Materials.Material));
        material.Pipeline.Value = pipeline;
        var view = new CMiX.Studio.Avalonia.Views.Material { DataContext = material };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // A row is in a stack of the view. A part of a control template is not a row.
        var captions = view.GetVisualDescendants().OfType<Control>()
            .Where(control => control is { IsEffectivelyVisible: true, Parent: StackPanel, TemplatedParent: null })
            .OfType<ICaptioned>()
            .Select(control => control.Caption);

        Assert.Equal(["Cull Mode", "Transparency", "Is Shadow Caster", "Pipeline", first, second], captions);
    }

    [AvaloniaTheory]
    [InlineData("Metalness")]
    [InlineData("Roughness")]
    [InlineData("Glossiness")]
    [InlineData("Specularity")]
    public void Show_AValueFromZeroToOne_ShowsASlider(string caption)
    {
        var material = (CMiX.Core.Materials.Material)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Materials.Material));
        var view = new CMiX.Studio.Avalonia.Views.Material { DataContext = material };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var slider = Assert.Single(view.GetVisualDescendants().OfType<SliderCMiX>(), row => row.Caption == caption);

        Assert.Equal(0, slider.Minimum);
        Assert.Equal(1, slider.Maximum);
    }
}
