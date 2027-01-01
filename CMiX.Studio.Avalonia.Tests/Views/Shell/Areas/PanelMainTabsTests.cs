// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using CameraView = CMiX.Studio.Avalonia.Views.Camera;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using LightEntityView = CMiX.Studio.Avalonia.Views.LightEntity;
using MainWindow = CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow;
using TextureView = CMiX.Studio.Avalonia.Views.Texture;
using TransformSRTView = CMiX.Studio.Avalonia.Views.TransformSRT;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// The four tabs of the lists of the project: Entities, Textures, Cameras and Lights. Each shows the detail of its selected item the same way.
public class PanelMainTabsTests : IDisposable
{
    public static TheoryData<string> Tabs => ["Geometry", "Texture", "Camera", "MeshLight"];

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The space between a part and the content of the tab, on the left and on the right.
    private sealed record Edges(double Left, double Right);

    private static PrefabManager ManagerOf(Main viewModel, string iconKey)
    {
        if (iconKey == "Geometry")
            return viewModel.EntityManager;
        if (iconKey == "Texture")
            return viewModel.TextureManager;
        if (iconKey == "Camera")
            return viewModel.CameraManager;
        return viewModel.LightManager;
    }

    private static Type KindOf(string iconKey)
    {
        if (iconKey == "Geometry")
            return typeof(Entity);
        if (iconKey == "Texture")
            return typeof(Gradient);
        if (iconKey == "Camera")
            return typeof(Camera);
        return typeof(LightEntity);
    }

    private static Type ViewOf(string iconKey)
    {
        if (iconKey == "Geometry")
            return typeof(PanelEntity);
        if (iconKey == "Texture")
            return typeof(TextureView);
        if (iconKey == "Camera")
            return typeof(CameraView);
        return typeof(LightEntityView);
    }

    // Shows the tab with one new item, which is the selected item. Returns the view of the detail.
    private static Control ShowDetail(MainWindow window, Main viewModel, string iconKey)
    {
        TestServiceProviderFactory.SelectMainTab(window, iconKey);
        ManagerOf(viewModel, iconKey).Edits.AddItem(KindOf(iconKey));
        TestServiceProviderFactory.Pump();
        window.UpdateLayout();

        var view = ViewOf(iconKey);
        return TestServiceProviderFactory.MainTabControl(window).GetVisualDescendants().OfType<Control>()
            .Single(control => control.GetType() == view && control.IsEffectivelyVisible);
    }

    private static Edges EdgesOf(MainWindow window, Control part)
    {
        var content = TestServiceProviderFactory.MainTabControl(window).GetVisualDescendants().OfType<ContentPresenter>()
            .First(presenter => presenter.Name == "PART_SelectedContentHost");
        var left = part.TranslatePoint(new Point(0, 0), content)!.Value.X;
        return new Edges(Math.Round(left, 2), Math.Round(content.Bounds.Width - left - part.Bounds.Width, 2));
    }

    // A section of the view that is in no other section.
    private static ExpanderIndented Section(Control view, string header) =>
        view.GetVisualDescendants().OfType<ExpanderIndented>()
            .Single(section => Equals(section.Header, header) && section.FindAncestorOfType<ExpanderIndented>() is null);

    [AvaloniaTheory]
    [MemberData(nameof(Tabs))]
    public void Select_AnItemOfATab_ShowsItsDetailInTheBodyOfTheList(string iconKey)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var detail = ShowDetail(window, viewModel, iconKey);

        var body = detail.FindAncestorOfType<PanelSectionBody>();
        Assert.NotNull(body);
        Assert.NotNull(body.FindAncestorOfType<ListBoxRepository>());
        Assert.NotNull(ManagerOf(viewModel, iconKey).SelectedItem);
        Assert.Same(ManagerOf(viewModel, iconKey).SelectedItem, detail.DataContext);
        Assert.True(detail.Bounds.Height > 0, "The detail has no height.");
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tabs))]
    public void Select_AnItemOfATab_InsetsItsDetailAsTheCamerasTab(string iconKey)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var ofTheCamera = EdgesOf(window, ShowDetail(window, viewModel, "Camera"));

        var ofTheTab = EdgesOf(window, ShowDetail(window, viewModel, iconKey));

        Assert.Equal(ofTheCamera, ofTheTab);
    }

    [AvaloniaFact]
    public void Select_AnEntity_ShowsTheSectionsOfPanelEntityAtTheEdgesOfTheSectionOfACamera()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var ofTheCamera = EdgesOf(window, Section(ShowDetail(window, viewModel, "Camera"), "Settings"));

        var detail = ShowDetail(window, viewModel, "Geometry");

        foreach (var header in new[] { "Transform", "Material", "Geometry" })
        {
            var section = Section(detail, header);
            Assert.Equal(ofTheCamera, EdgesOf(window, section));
            Assert.True(section.IsEffectivelyVisible, $"The section {header} does not show.");
            Assert.True(section.Bounds.Height > 0, $"The section {header} has no height.");
        }
    }

    [AvaloniaFact]
    public void Expand_ASectionOfAnEntity_ShowsItsContentInsideTheSection()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var detail = ShowDetail(window, viewModel, "Geometry");
        var section = Section(detail, "Transform");

        section.IsExpanded = true;
        TestServiceProviderFactory.Pump();
        window.UpdateLayout();

        var content = section.GetVisualDescendants().OfType<TransformSRTView>().Single();
        var ofTheSection = EdgesOf(window, section);
        var ofTheContent = EdgesOf(window, content);
        Assert.True(content.Bounds.Height > 0, "The content of the section has no height.");
        Assert.True(ofTheContent.Left >= ofTheSection.Left, "The content starts before its section.");
        Assert.True(ofTheContent.Right >= ofTheSection.Right, "The content ends after its section.");
    }
}
