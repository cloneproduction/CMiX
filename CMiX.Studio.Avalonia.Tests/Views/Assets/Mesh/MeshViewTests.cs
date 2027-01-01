// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Panels;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets.Mesh;

// Mesh view: the Type box shows the icon and the name of the mesh type, in the box and in the list.
// A shader source of a texture of the mesh shows its presets.
public class MeshViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private CMiX.Studio.Avalonia.Views.Mesh ShowMeshOf(MeshType type)
    {
        var mesh = CreateMesh();
        mesh.MeshTypeSelector.Value = type;
        var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = mesh };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private static IEnumerable<string> VisibleCaptions<T>(Control view) where T : UserControlCaptioned =>
        view.GetVisualDescendants().OfType<T>().Where(editor => editor.IsEffectivelyVisible).Select(editor => editor.Caption);

    [AvaloniaFact]
    public void Show_ABox_ItsVectorRowsHaveTheCaptionsOfTheirLabels()
    {
        var view = ShowMeshOf(MeshType.Box);

        Assert.Equal(["Scale", "Offset"], VisibleCaptions<EditorVector3>(view));
    }

    [AvaloniaFact]
    public void Show_TheGeometryFx_ItsStrengthRowDoesNotRepeatTheSection()
    {
        var section = ShowExpanderOf(CreateMesh(), "Geometry FX");

        var captions = section.GetVisualDescendants().OfType<CMiX.UI.Controls.Number.DragValue>().Select(row => row.Caption).ToList();

        Assert.Contains("Strength", captions);
        Assert.DoesNotContain("Explode Strength", captions);
    }

    private (ExpanderIndented GeometryFx, ExpanderIndented Displacement) ShowSections(bool geometryFxIsOpen)
    {
        var mesh = CreateMesh();
        mesh.GeometryFXIsExpanded = geometryFxIsOpen;
        var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = mesh };
        windows.Add(new Window { Content = view, Width = 500, Height = 1200 }).Show();
        Dispatcher.UIThread.RunJobs();
        var sections = view.GetVisualDescendants().OfType<ExpanderIndented>().ToList();
        return (sections.Single(section => section.Header is "Geometry FX"), sections.Single(section => section.Header is "Displacement"));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Show_TheDisplacementUnderTheGeometryFx_IsSpacingItemBelowIt(bool geometryFxIsOpen)
    {
        var (geometryFx, displacement) = ShowSections(geometryFxIsOpen);

        Assert.Equal((double)geometryFx.FindResource("SpacingItem")!, displacement.Bounds.Top - geometryFx.Bounds.Bottom, 1);
    }

    [AvaloniaFact]
    public void Show_TheGeometryFxWithNoTexture_HasOnlyItsPaddingBelowTheLastRow()
    {
        var (geometryFx, _) = ShowSections(true);
        var lastRow = ((StackPanelSections)geometryFx.Content!).Children.Last(row => row.IsVisible && row.Bounds.Height > 0);
        var bottom = lastRow.TranslatePoint(new Point(0, lastRow.Bounds.Height), geometryFx)!.Value.Y;

        Assert.Equal(geometryFx.Padding.Bottom, geometryFx.Bounds.Height - bottom, 1);
    }

    [AvaloniaFact]
    public void Show_APlane_ItsVectorRowsKeepTheirCaptions()
    {
        var view = ShowMeshOf(MeshType.Plane);

        Assert.Equal(["Scale"], VisibleCaptions<EditorVector2>(view));
        Assert.Equal(["Offset"], VisibleCaptions<EditorVector3>(view));
        Assert.Equal(["Tessellation"], VisibleCaptions<EditorInteger2>(view));
    }

    [AvaloniaFact]
    public void Show_Type_ShowsTheIconAndTheNameInTheBoxAndInTheList()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (CMiX.Core.Mesh)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Mesh));
        var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var type = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(c => c.Caption == "Type");
        var combo = type.GetVisualDescendants().OfType<ComboBox>().Single();
        var shown = combo.GetVisualDescendants().OfType<ContentIconName>().Single();
        Assert.Equal(Icons.KeyOfValue(source.MeshTypeSelector.Value), shown.IconKey);
        Assert.Equal(source.MeshTypeSelector.Value.ToString(), shown.Text);

        combo.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();

        var popup = combo.GetVisualDescendants().OfType<Popup>().Single(part => part.Name == "PART_Popup");
        var entries = popup.Child!.GetVisualDescendants().OfType<ContentIconName>().ToList();
        Assert.Equal(Enum.GetValues<MeshType>().Select(value => Icons.KeyOfValue(value)), entries.Select(entry => entry.IconKey));
        Assert.Equal(["Plane", "Box", "Sphere", "Torus", "Cone", "Cylinder", "From File", "Text"], entries.Select(entry => entry.Text));
        combo.IsDropDownOpen = false;
    }

    [AvaloniaFact]
    public void Show_AShaderSourceInTheGeometryFxAndTheDisplacement_FindsItsListForThePresetSelector()
    {
        var provider = TestServiceProviderFactory.Create();
        var source = (CMiX.Core.Mesh)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Mesh));
        source.ExplodeTriangleTextureManager.Edits.AddItem(typeof(BubbleNoise));
        source.DisplacementTextureManager.Edits.AddItem(typeof(BubbleNoise));
        var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 3000 });
        CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext.SetContext(window, provider.GetRequiredService<CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext>());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        foreach (var expander in view.GetVisualDescendants().OfType<ExpanderIndented>().ToList())
            expander.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();

        var selectors = view.GetVisualDescendants().OfType<SelectorPreset>().ToList();

        Assert.Equal(2, selectors.Count);
        Assert.All(selectors, selector => Assert.True(selector.IsVisible));
        Assert.All(selectors, selector => Assert.NotNull(selector.ShaderPreset));
    }

    [AvaloniaFact]
    public void Show_TheTwoTextureSelectors_TheirAddButtonsSayAddMap()
    {
        var provider = TestServiceProviderFactory.Create();
        var source = (CMiX.Core.Mesh)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Mesh));
        var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 3000 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        foreach (var expander in view.GetVisualDescendants().OfType<ExpanderIndented>().ToList())
            expander.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();

        var buttons = view.GetVisualDescendants().OfType<SelectorTexture>()
            .Select(selector => selector.GetVisualDescendants().OfType<ToggleButtonPopup>().Single())
            .ToList();

        Assert.Equal(["Add Map", "Add Map"], buttons.Select(button => button.Content));
    }

    private static CMiX.Core.Mesh CreateMesh() =>
        (CMiX.Core.Mesh)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>()
            .Create(typeof(CMiX.Core.Mesh));

    private ExpanderIndented ShowExpanderOf(CMiX.Core.Mesh mesh, string header)
    {
        var view = new CMiX.Studio.Avalonia.Views.Mesh { DataContext = mesh };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return view.GetVisualDescendants().OfType<ExpanderIndented>().Single(e => Equals(e.Header, header));
    }

    [AvaloniaFact]
    public void IsExpanded_CloseAndOpenTheGeometryFxSection_WritesTheStateToTheMesh()
    {
        var mesh = CreateMesh();
        var section = ShowExpanderOf(mesh, "Geometry FX");

        section.IsExpanded = false;
        Assert.False(mesh.GeometryFXIsExpanded);
        Assert.True(mesh.DisplacementIsExpanded);

        section.IsExpanded = true;
        Assert.True(mesh.GeometryFXIsExpanded);
    }

    [AvaloniaFact]
    public void IsExpanded_CloseAndOpenTheDisplacementSection_WritesTheStateToTheMesh()
    {
        var mesh = CreateMesh();
        var section = ShowExpanderOf(mesh, "Displacement");

        section.IsExpanded = false;
        Assert.False(mesh.DisplacementIsExpanded);
        Assert.True(mesh.GeometryFXIsExpanded);

        section.IsExpanded = true;
        Assert.True(mesh.DisplacementIsExpanded);
    }
}
