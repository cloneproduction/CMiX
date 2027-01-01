// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CameraModel = CMiX.Core.Rendering.Cameras.Camera;
using CameraView = CMiX.Studio.Avalonia.Views.Camera;
using Composition = CMiX.Core.Compositing.Composition;
using CompositionView = CMiX.Studio.Avalonia.Views.Composition;
using FullscreenQuad = CMiX.Core.Entities.FullscreenQuad;
using FullscreenQuadView = CMiX.Studio.Avalonia.Views.FullscreenQuad;
using Gradient = CMiX.Core.Texturing.Sources.Gradient;
using GradientView = CMiX.Studio.Avalonia.Views.Gradient;
using Layer = CMiX.Core.Compositing.Layer;
using LightModel = CMiX.Core.Rendering.Lights.LightEntity;
using LightView = CMiX.Studio.Avalonia.Views.LightEntity;
using TextEntity = CMiX.Core.Entities.TextEntity;
using TextEntityView = CMiX.Studio.Avalonia.Views.TextEntity;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// The inspector shows the editor of the item that is selected in the project tree, and follows what happens to the item.
public class PanelInspectorSelectionTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_NothingSelected_ShowsOnlyTheHint()
    {
        var screen = PanelInspectorScreen.Show(windows);
        Assert.True(screen.Placeholder.IsEffectivelyVisible);
        Assert.False(screen.Header.IsVisible);
        Assert.False(screen.Scroller.IsVisible);
    }

    [AvaloniaFact]
    public void Select_AComposition_ShowsItsSettingsAndItsEditor()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.CompositionNode);

        Assert.False(screen.Placeholder.IsVisible);
        Assert.Same(screen.CompositionNode.Item, screen.Editor.Content);
        Assert.NotNull(screen.Find<CompositionView>());
        Assert.Same(screen.CompositionNode.Item, screen.Find<SettingsComposable>()!.DataContext);
        Assert.Equal("Composition", screen.HeaderIcon.IconKey);
        Assert.Equal(screen.CompositionNode.Header, screen.Title.Text);
    }

    private static Entity EntityOf(PanelInspectorScreen screen) => (Entity)screen.Layer.ModelEntityManager.ManagerData.Items[0];

    [AvaloniaFact]
    public void Select_AModifierEntry_ShowsTheEditorOfThatModifier()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).ModifierManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
        TestServiceProviderFactory.Pump();
        var node = screen.Rows<EntitiesGroup>()[0].Rows<ModifiersGroup>()[0];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        Assert.Equal("Modifier", screen.HeaderIcon.IconKey);
        Assert.Equal(node.Header, screen.Title.Text);
        var editor = screen.Editor.GetVisualDescendants().OfType<Control>().First(control => control.GetType().Name == "TranslateModifier");
        Assert.Same(node.Item, editor.DataContext);
    }

    [AvaloniaFact]
    public void Select_AModifierEntry_ShowsAndAddsTheModulatorsOfThatModifier()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).ModifierManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
        var modifier = (CMiX.Core.Modulation.IModulatable)EntityOf(screen).ModifierManager.ManagerData.Items[0];
        modifier.ModulatorManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modulators.LFOModulator));
        TestServiceProviderFactory.Pump();
        var node = screen.Rows<EntitiesGroup>()[0].Rows<ModifiersGroup>()[0];

        screen.Select(node);

        var list = screen.Editor.GetVisualDescendants().OfType<ListCardModifier>().Single(manager => manager.Caption == "Add Modulator");
        Assert.Same(modifier.ModulatorManager, list.DataContext);
        Assert.Equal(typeof(CMiX.Core.Modulation.Modulators.IModulator), ((PanelAddTypes)list.AddContent!).Interface);
        Assert.NotNull(screen.Editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.GetType().Name == "LFOModulator"));
    }

    [AvaloniaFact]
    public void Select_AFilterEntry_ShowsTheEditorOfThatFilter()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
        TestServiceProviderFactory.Pump();
        var node = screen.LayerNode.Rows<FiltersGroup>()[0];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        Assert.Equal("Filter", screen.HeaderIcon.IconKey);
        Assert.NotNull(screen.Editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.GetType().Name == "Blur"));
    }

    [AvaloniaFact]
    public void Select_TheMapRowOfADisplace_ShowsTheEditorOfThatTexture()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Displace));
        var displace = (CMiX.Core.Texturing.Filters.Displace)screen.Layer.TextureModifierManager.ManagerData.Items[0];
        displace.MapSelector.Edits.AddItem(typeof(CMiX.Core.Texturing.Sources.CheckerBoard));
        TestServiceProviderFactory.Pump();
        var node = Assert.Single(screen.LayerNode.Rows<FiltersGroup>()[0].Rows<TextureInputsGroup>());

        screen.Select(node);

        Assert.Same(displace.MapSelector.ManagerData.Items[0], screen.Editor.Content);
        Assert.Equal("Texture", screen.HeaderIcon.IconKey);
        Assert.NotNull(screen.Editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.GetType().Name == "CheckerBoard"));
    }

    private static PanelInspectorScreen ShowAKaleidoscope(TestWindows windows)
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Kaleidoscope));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.LayerNode.Rows<FiltersGroup>()[0]);
        return screen;
    }

    [AvaloniaFact]
    public void Select_AFilterEntry_ShowsItsSectionsAtDepthOne()
    {
        var screen = ShowAKaleidoscope(windows);

        var sections = screen.Editor.GetVisualDescendants().OfType<ExpanderIndented>().Where(section => section.FindAncestorOfType<ExpanderIndented>() is null).ToList();

        Assert.NotEmpty(sections);
        Assert.All(sections, section => Assert.Equal(1, PanelSectionBody.GetDepth(section)));
    }

    [AvaloniaFact]
    public void Select_AFilterEntry_AlignsItsRowsWithTheRowsOfItsSections()
    {
        var screen = ShowAKaleidoscope(windows);

        var folds = screen.Editor.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => section.Header as string == "Folds");
        folds.IsExpanded = true;
        TestServiceProviderFactory.Pump();
        var count = screen.Editor.GetVisualDescendants().OfType<DragValueModulatable>().First();
        var iterations = folds.GetVisualDescendants().OfType<DragValueModulatable>().First();
        var padding = (Thickness)Application.Current!.FindResource("PaddingSection")!;

        Assert.Equal(padding.Left, count.TranslatePoint(new Point(0, 0), screen.Scroller)!.Value.X, 3);
        Assert.Equal(padding.Left, iterations.TranslatePoint(new Point(0, 0), screen.Scroller)!.Value.X, 3);
    }

    [AvaloniaFact]
    public void Select_ATextureEntry_ShowsTheEditorOfThatTexture()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));
        TestServiceProviderFactory.Pump();
        var node = screen.Rows<EntitiesGroup>()[0].Rows<TexturesGroup>()[0];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        Assert.Equal("Texture", screen.HeaderIcon.IconKey);
        Assert.NotNull(screen.Editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.GetType().Name == "Image"));
    }

    private static TreeNode SelectAGradientInTheStack(PanelInspectorScreen screen)
    {
        ((Composition)screen.CompositionNode.Item!).LayerManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var node = screen.CompositionNode.Rows<LayersGroup>().Single(child => child.Item is Gradient);
        screen.Select(node);
        return node;
    }

    private static GradientView GradientViewOf(PanelInspectorScreen screen) => screen.Find<GradientView>()!;

    [AvaloniaFact]
    public void Select_ATextureInAStack_ShowsTheSettingsAboveItsView()
    {
        var screen = PanelInspectorScreen.Show(windows);

        var node = SelectAGradientInTheStack(screen);

        var settings = screen.Find<SettingsComposable>()!;
        Assert.True(settings.IsEffectivelyVisible);
        Assert.Same(node.Item, settings.DataContext);
        var box = settings.FindAncestorOfType<Border>()!;
        var view = GradientViewOf(screen);
        var boxBottom = box.TranslatePoint(new Point(0, box.Bounds.Height), screen.Editor)!.Value.Y;
        var viewTop = view.TranslatePoint(new Point(0, 0), screen.Editor)!.Value.Y;
        Assert.Equal(0, box.TranslatePoint(new Point(0, 0), screen.Editor)!.Value.Y, 3);
        Assert.True(boxBottom <= viewTop, $"The settings end at {boxBottom}, the view starts at {viewTop}.");
    }

    [AvaloniaFact]
    public void Select_ATextureInAStack_WritesTheAlphaOfTheBox()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var node = SelectAGradientInTheStack(screen);
        var alpha = screen.Find<SettingsComposable>()!.GetVisualDescendants().OfType<SliderCMiX>().Single(slider => slider.Caption == "Alpha");

        alpha.Value = 0.25;
        TestServiceProviderFactory.Pump();

        Assert.Equal(0.25f, ((Gradient)node.Item!).Compositing.Opacity.Value, 3);
    }

    [AvaloniaFact]
    public void Select_ATextureUnderAnEntity_ShowsNoSettings()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var node = screen.Rows<EntitiesGroup>()[0].Rows<TexturesGroup>().Single(child => child.Item is Gradient);

        screen.Select(node);

        var settings = screen.Find<SettingsComposable>();
        Assert.True(settings is null || !settings.IsEffectivelyVisible);
        Assert.True(GradientViewOf(screen).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Select_ATextureInAStackThenUnderAnEntity_HidesTheSettings()
    {
        var screen = PanelInspectorScreen.Show(windows);
        SelectAGradientInTheStack(screen);
        EntityOf(screen).Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var node = screen.Rows<EntitiesGroup>()[0].Rows<TexturesGroup>().Single(child => child.Item is Gradient);

        screen.Select(node);

        var settings = screen.Find<SettingsComposable>();
        Assert.True(settings is null || !settings.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Select_AModifierInTheInspectorList_SelectsItInTheTree()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).ModifierManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
        EntityOf(screen).ModifierManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modifiers.ScaleModifier));
        TestServiceProviderFactory.Pump();
        var modifiers = screen.Rows<EntitiesGroup>()[0].Rows<ModifiersGroup>();

        EntityOf(screen).ModifierManager.SelectAt(0);
        TestServiceProviderFactory.Pump();

        Assert.Same(modifiers[0], screen.Tree.Selection.SelectedNode);
    }

    [AvaloniaFact]
    public void Select_ALayer_ShowsItsSettingsAndEffects()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.LayerNode);

        Assert.Same(screen.Layer, screen.Editor.Content);
        Assert.Same(screen.Layer, screen.Find<SettingsComposable>()!.DataContext);
        Assert.NotNull(screen.Find<TabLayerPostFX>());
        Assert.Equal("LayerScene", screen.HeaderIcon.IconKey);
    }

    [AvaloniaTheory]
    [InlineData(0, typeof(PanelEntity))]
    [InlineData(1, typeof(FullscreenQuadView))]
    [InlineData(2, typeof(TextEntityView))]
    public void Select_AnEntity_ShowsTheEditorOfItsKind(int index, Type editor)
    {
        var screen = PanelInspectorScreen.Show(windows);
        var node = screen.Rows<EntitiesGroup>()[index];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        var view = screen.Editor.GetVisualDescendants().OfType<Control>().First(visual => visual.GetType() == editor);
        Assert.Same(node.Item, view.DataContext);
    }

    [AvaloniaFact]
    public void Select_ACameraOrALight_ShowsItsEditor()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.Rows<CamerasGroup>()[0]);
        Assert.NotNull(screen.Find<CameraView>());
        Assert.Equal("Camera", screen.HeaderIcon.IconKey);

        screen.Select(screen.Rows<LightsGroup>()[0]);
        Assert.NotNull(screen.Find<LightView>());
        Assert.Null(screen.Find<CameraView>());
    }

    [AvaloniaFact]
    public void Select_AnotherItemOrRename_UpdatesTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entity = screen.Rows<EntitiesGroup>()[0];

        screen.Select(screen.LayerNode);
        Assert.NotNull(screen.Find<TabLayerPostFX>());

        screen.Select(entity);
        Assert.Null(screen.Find<TabLayerPostFX>());
        Assert.NotNull(screen.Find<PanelEntity>());

        ((IPrefab)entity.Item!).Name.Value = "Floor";
        TestServiceProviderFactory.Pump();
        Assert.Equal("Floor", screen.Title.Text);
    }

    [AvaloniaFact]
    public void Remove_TheSelectedItem_ClosesTheEditor()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var camera = screen.Rows<CamerasGroup>()[0];
        screen.Select(camera);
        Assert.NotNull(screen.Find<CameraView>());

        screen.Layer.CameraManager.Edits.RemoveItem((IControl)camera.Item!);
        TestServiceProviderFactory.Pump();

        Assert.Null(screen.Find<CameraView>());
    }

    [AvaloniaFact]
    public void Select_AnItemInAList_SelectsItsEntryAndLeavesTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        // Selecting the first camera in its list moves the selection of the tree and not the inspector.
        screen.Layer.CameraManager.Edits.AddItem(typeof(CameraModel));
        TestServiceProviderFactory.Pump();
        var camera = screen.Rows<CamerasGroup>()[0];

        screen.Layer.CameraManager.SelectAt(0);
        TestServiceProviderFactory.Pump();

        Assert.Same(camera, screen.Tree.Selection.SelectedNode);
        Assert.Null(screen.Tree.Inspector.InspectedNode);
    }

    // Every panel of an editor is open when the item is new.
    [AvaloniaTheory]
    [InlineData("composition")]
    [InlineData("layer")]
    [InlineData("entity")]
    [InlineData("quad")]
    [InlineData("text")]
    [InlineData("camera")]
    [InlineData("light")]
    public void Show_AnEditor_OpensEveryPanel(string kind)
    {
        var screen = PanelInspectorScreen.Show(windows);
        var node = kind switch
        {
            "composition" => screen.CompositionNode,
            "layer" => screen.LayerNode,
            "entity" => screen.Rows<EntitiesGroup>()[0],
            "quad" => screen.Rows<EntitiesGroup>()[1],
            "text" => screen.Rows<EntitiesGroup>()[2],
            "camera" => screen.Rows<CamerasGroup>()[0],
            _ => screen.Rows<LightsGroup>()[0]
        };

        screen.Select(node);

        var expanders = screen.Editor.GetVisualDescendants().OfType<Expander>().ToList();
        Assert.NotEmpty(expanders);
        Assert.All(expanders, expander => Assert.True(expander.IsExpanded, "Closed panel: " + expander.Header));
    }

    [AvaloniaFact]
    public void Move_AnEntityToAnotherLayer_KeepsItInTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var composition = (Composition)screen.CompositionNode.Item!;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        var entity = screen.Rows<EntitiesGroup>()[0];
        var item = entity.Item;
        screen.Select(entity);
        var otherLayer = screen.CompositionNode.Children[1];

        screen.Tree.Drops.Drop(entity, otherLayer, DropPosition.Inside);
        TestServiceProviderFactory.Pump();

        Assert.Same(item, screen.Editor.Content);
        Assert.NotNull(screen.Find<PanelEntity>());
        Assert.Same(item, screen.Tree.Selection.SelectedNode!.Item);
    }

    [AvaloniaFact]
    public void Remove_TheCompositionOfTheSelectedLayer_ShowsTheHint()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Select(screen.LayerNode);
        Assert.NotNull(screen.Find<TabLayerPostFX>());

        screen.ViewModel.Project.CompositionManager.Edits.RemoveItem((IControl)screen.CompositionNode.Item!);
        TestServiceProviderFactory.Pump();

        Assert.Null(screen.Tree.Selection.SelectedNode);
        Assert.True(screen.Placeholder.IsEffectivelyVisible);
        Assert.False(screen.Header.IsVisible);
        Assert.False(screen.Scroller.IsVisible);
    }

    [AvaloniaFact]
    public void UndoAndRedo_OfARemoval_KeepTheInspectorWorking()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var camera = screen.Rows<CamerasGroup>()[0];
        screen.Select(camera);

        screen.Layer.CameraManager.Edits.RemoveItem((IControl)camera.Item!);
        TestServiceProviderFactory.Pump();
        Assert.Equal(screen.LayerNode.Header, screen.Title.Text);

        screen.UndoManager.Undo();
        TestServiceProviderFactory.Pump();
        screen.UndoManager.Redo();
        TestServiceProviderFactory.Pump();

        Assert.Equal(screen.LayerNode.Header, screen.Title.Text);
        Assert.Same(screen.Layer, screen.Editor.Content);
    }
}
