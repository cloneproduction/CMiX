// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Assets.Mesh;
using CMiX.Studio.Avalonia.Views.Rendering;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Every row of a resolution stops at 1. The Tessellation row has no limit of its own.
public class ResolutionRowTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly IServiceProvider provider = TestServiceProviderFactory.Create();

    public void Dispose() => windows.Dispose();

    private T Create<T>() => (T)provider.GetRequiredService<ControlFactory>().Create(typeof(T));

    // The view of a row and the value that the row edits.
    private (Control View, Integer2 Value) RowOf(string name)
    {
        switch (name)
        {
            case "Video In":
                var video = Create<VideoIn>();
                return (new CMiX.Studio.Avalonia.Views.VideoIn { DataContext = video }, video.Resolution);
            case "Texture":
                var texture = Create<TypeWriter>().TextureResolution;
                return (new TextureResolution { DataContext = texture }, texture.Resolution);
            case "Output":
                var outputs = provider.GetRequiredService<Project>().OutputMappingManager;
                outputs.SelectedItem = outputs.Items[0];
                return (new PanelOutputMappings { DataContext = outputs }, outputs.Items[0].Resolution);
            case "Tessellation":
                var mesh = Create<CMiX.Core.Mesh>();
                return (new SettingsMeshPlane { DataContext = mesh }, mesh.TessellationXY);
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, null);
        }
    }

    // The headless renderer cannot hit-test through a geometry clip, so the clips are removed.
    private (Window Window, List<DragValueInteger> Fields) Show(Control view)
    {
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        TestServiceProviderFactory.Pump();
        foreach (var visual in window.GetVisualDescendants().Where(visual => visual.Clip is not null))
            visual.Clip = null;
        TestServiceProviderFactory.Pump();
        return (window, view.GetVisualDescendants().OfType<EditorInteger2>().Single()
            .GetVisualDescendants().OfType<DragValueInteger>().ToList());
    }

    [AvaloniaTheory]
    [InlineData("Video In")]
    [InlineData("Texture")]
    [InlineData("Output")]
    public void Drag_AResolutionBelowOne_StopsAtOne(string name)
    {
        var (view, value) = RowOf(name);
        value.X.Value = 5;
        value.Y.Value = 5;
        var (window, fields) = Show(view);

        foreach (var field in fields)
        {
            var start = PointerInput.CenterOf(window, field);
            PointerInput.Drag(window, start, start - new Point(20, 0), start - new Point(60, 0));
        }

        Assert.Equal((1, 1), (value.X.Value, value.Y.Value));
    }

    [AvaloniaTheory]
    [InlineData("Video In")]
    [InlineData("Texture")]
    [InlineData("Output")]
    public void Show_AResolutionOfZero_KeepsItUntilAnEdit(string name)
    {
        var (view, value) = RowOf(name);
        value.X.Value = 0;
        value.Y.Value = 0;

        var (_, fields) = Show(view);
        Assert.Equal((0, 0), (value.X.Value, value.Y.Value));

        foreach (var field in fields)
            ((IValueText)field).PasteValueText("0");
        Assert.Equal((1, 1), (value.X.Value, value.Y.Value));
    }

    [AvaloniaFact]
    public void Paste_ATessellationBelowTheLowestValue_StopsAtTheDefaultOfDragValue()
    {
        var lowest = (int)new DragValue().Minimum;
        var (view, value) = RowOf("Tessellation");
        var (_, fields) = Show(view);

        foreach (var field in fields)
            ((IValueText)field).PasteValueText((lowest - 1).ToString());

        Assert.Equal((lowest, lowest), (value.X.Value, value.Y.Value));
    }
}
