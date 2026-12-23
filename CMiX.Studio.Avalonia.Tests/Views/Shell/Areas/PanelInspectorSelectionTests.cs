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
    public void Select_TheModifiersGroupOfAnEntity_ShowsTheModifiersOfThatEntity()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entityNode = screen.Group<EntitiesGroup>().Children[0];

        screen.Select(entityNode.Children.Single(group => group.Group is ModifiersGroup));

        var panel = Assert.IsType<ModifiersGroup>(screen.Editor.Content);
        Assert.Same(EntityOf(screen), panel.Owner);
        var manager = screen.Find<ListCardModifier>()!;
        Assert.Same(EntityOf(screen).ModifierManager, manager.DataContext);
        Assert.Equal("Add Modifier", manager.Caption);

        // The panel that adds an item lists what can be added to an entity.
        var selection = (PanelAddTypes)manager.AddContent!;
        Assert.Equal(typeof(Entity), selection.PanelOwner);
    }

    [AvaloniaFact]
    public void Select_TheModifiersGroupOfAnEntity_HoldsTheListInAPanelSectionBody()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entityNode = screen.Group<EntitiesGroup>().Children[0];

        screen.Select(entityNode.Children.Single(group => group.Group is ModifiersGroup));

        var body = Assert.IsType<PanelSectionBody>(screen.Find<ListCardModifier>()!.GetVisualParent());
        Assert.Equal("groupRoot", body.Name);
    }

    [AvaloniaFact]
    public void Select_TheFiltersGroupOfALayerOrAComposition_ShowsTheListOfFilters()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.LayerNode.Children.Single(group => group.Group is FiltersGroup));
        var layerPanel = screen.Find<ListCardModifier>()!;
        Assert.Same(screen.Layer.TextureModifierManager, layerPanel.DataContext);
        Assert.Equal("Add Filter", layerPanel.Caption);
        Assert.Equal(typeof(CMiX.Core.Texturing.Filters.ITextureFilter), layerPanel.AddPanelInterface);
        Assert.Null(layerPanel.AddContent);

        screen.Select(screen.CompositionNode.Children.Single(group => group.Group is FiltersGroup));
        Assert.Same(((Composition)screen.CompositionNode.Item!).TextureModifierManager, screen.Find<ListCardModifier>()!.DataContext);
    }

    [AvaloniaFact]
    public void Select_TheModifiersGroupOfALayerOrAComposition_ListsWhatCanBeAdded()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.LayerNode.Children.Single(group => group.Group is ModifiersGroup));
        Assert.Equal(typeof(Layer), ((PanelAddTypes)screen.Find<ListCardModifier>()!.AddContent!).PanelOwner);

        screen.Select(screen.CompositionNode.Children.Single(group => group.Group is ModifiersGroup));
        Assert.Equal(typeof(Composition), ((PanelAddTypes)screen.Find<ListCardModifier>()!.AddContent!).PanelOwner);
    }

    [AvaloniaFact]
    public void Select_TheTexturesGroupOfAnEntity_ShowsItsDiffuseTexture()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entityNode = screen.Group<EntitiesGroup>().Children[0];

        screen.Select(entityNode.Children.Single(group => group.Group is TexturesGroup));

        Assert.IsType<TexturesGroup>(screen.Editor.Content);
        Assert.Same(EntityOf(screen).Texture.DiffuseTexture, screen.Find<DiffuseTexture>()!.DataContext);
    }

    [AvaloniaFact]
    public void Select_TheTexturesGroupOfAnEntity_StartsTheTexturePaddingSectionInFromItsBody()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entityNode = screen.Group<EntitiesGroup>().Children[0];

        screen.Select(entityNode.Children.Single(group => group.Group is TexturesGroup));

        var diffuse = screen.Find<DiffuseTexture>()!;
        var body = diffuse.GetVisualAncestors().OfType<PanelSectionBody>().First();
        var padding = (Thickness)Application.Current!.FindResource("PaddingSection")!;
        Assert.Equal(new Point(padding.Left, padding.Top), diffuse.TranslatePoint(new Point(0, 0), body));
    }

    [AvaloniaFact]
    public void Select_AModifierEntry_ShowsTheEditorOfThatModifier()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
        TestServiceProviderFactory.Pump();
        var node = screen.Group<EntitiesGroup>().Children[0].Children.Single(group => group.Group is ModifiersGroup).Children[0];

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
        EntityOf(screen).ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
        var modifier = (CMiX.Core.Modulation.IModulatable)EntityOf(screen).ModifierManager.ManagerData.Items[0];
        modifier.ModulatorManager.AddItem(typeof(CMiX.Core.Modulation.Modulators.LFOModulator));
        TestServiceProviderFactory.Pump();
        var node = screen.Group<EntitiesGroup>().Children[0].Children.Single(group => group.Group is ModifiersGroup).Children[0];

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
        screen.Layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
        TestServiceProviderFactory.Pump();
        var node = screen.LayerNode.Children.Single(group => group.Group is FiltersGroup).Children[0];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        Assert.Equal("Filter", screen.HeaderIcon.IconKey);
        Assert.NotNull(screen.Editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.GetType().Name == "Blur"));
    }

    private static PanelInspectorScreen ShowAKaleidoscope(TestWindows windows)
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Kaleidoscope));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.LayerNode.Children.Single(group => group.Group is FiltersGroup).Children[0]);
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
    public void Select_AFilterEntry_KeepsTheRowsOfTheFilterAtTheirPlace()
    {
        var screen = ShowAKaleidoscope(windows);

        var folds = screen.Editor.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => section.Header as string == "Folds");
        folds.IsExpanded = true;
        TestServiceProviderFactory.Pump();
        var amount = screen.Editor.GetVisualDescendants().OfType<DragValueModulatable>().First();
        var iterations = folds.GetVisualDescendants().OfType<DragValueModulatable>().First();
        var padding = (Thickness)Application.Current!.FindResource("PaddingSection")!;

        Assert.Equal(0, amount.TranslatePoint(new Point(0, 0), screen.Scroller)!.Value.X, 3);
        Assert.Equal(padding.Left, iterations.TranslatePoint(new Point(0, 0), screen.Scroller)!.Value.X, 3);
    }

    [AvaloniaFact]
    public void Select_ATextureEntry_ShowsTheEditorOfThatTexture()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));
        TestServiceProviderFactory.Pump();
        var node = screen.Group<EntitiesGroup>().Children[0].Children.Single(group => group.Group is TexturesGroup).Children[0];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        Assert.Equal("Texture", screen.HeaderIcon.IconKey);
        Assert.NotNull(screen.Editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.GetType().Name == "Image"));
    }

    private static TreeNode SelectAGradientInTheStack(PanelInspectorScreen screen)
    {
        ((Composition)screen.CompositionNode.Item!).LayerManager.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var node = screen.CompositionNode.Children.Single(group => group.Group is LayersGroup).Children.Single(child => child.Item is Gradient);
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
        EntityOf(screen).Texture.DiffuseTexture.TextureManager.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var node = screen.Group<EntitiesGroup>().Children[0].Children.Single(group => group.Group is TexturesGroup).Children.Single(child => child.Item is Gradient);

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
        EntityOf(screen).Texture.DiffuseTexture.TextureManager.AddItem(typeof(Gradient));
        TestServiceProviderFactory.Pump();
        var node = screen.Group<EntitiesGroup>().Children[0].Children.Single(group => group.Group is TexturesGroup).Children.Single(child => child.Item is Gradient);

        screen.Select(node);

        var settings = screen.Find<SettingsComposable>();
        Assert.True(settings is null || !settings.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Select_AModifierInTheInspectorList_SelectsItInTheTree()
    {
        var screen = PanelInspectorScreen.Show(windows);
        EntityOf(screen).ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
        EntityOf(screen).ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.ScaleModifier));
        TestServiceProviderFactory.Pump();
        var modifiers = screen.Group<EntitiesGroup>().Children[0].Children.Single(group => group.Group is ModifiersGroup);

        EntityOf(screen).ModifierManager.SelectAt(0);
        TestServiceProviderFactory.Pump();

        Assert.Same(modifiers.Children[0], screen.Tree.SelectedNode);
    }

    [AvaloniaFact]
    public void Select_ALayer_ShowsItsSettingsAndEffectsButNotItsItemLists()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.LayerNode);

        Assert.Same(screen.Layer, screen.Editor.Content);
        Assert.Same(screen.Layer, screen.Find<SettingsComposable>()!.DataContext);
        Assert.NotNull(screen.Find<TabLayerPostFX>());
        Assert.Null(screen.Find<TabLayerEntity>());
        Assert.Null(screen.Find<TabLayerCamera>());
        Assert.Null(screen.Find<TabLayerLight>());
        Assert.Equal("LayerScene", screen.HeaderIcon.IconKey);
    }

    [AvaloniaTheory]
    [InlineData(0, typeof(PanelEntity))]
    [InlineData(1, typeof(FullscreenQuadView))]
    [InlineData(2, typeof(TextEntityView))]
    public void Select_AnEntity_ShowsTheEditorOfItsKind(int index, Type editor)
    {
        var screen = PanelInspectorScreen.Show(windows);
        var node = screen.Group<EntitiesGroup>().Children[index];

        screen.Select(node);

        Assert.Same(node.Item, screen.Editor.Content);
        var view = screen.Editor.GetVisualDescendants().OfType<Control>().First(visual => visual.GetType() == editor);
        Assert.Same(node.Item, view.DataContext);
    }

    [AvaloniaFact]
    public void Select_ACameraOrALight_ShowsItsEditor()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.Group<CamerasGroup>().Children[0]);
        Assert.NotNull(screen.Find<CameraView>());
        Assert.Equal("Camera", screen.HeaderIcon.IconKey);

        screen.Select(screen.Group<LightsGroup>().Children[0]);
        Assert.NotNull(screen.Find<LightView>());
        Assert.Null(screen.Find<CameraView>());
    }

    [AvaloniaFact]
    public void Select_AGroup_ShowsItsNameAndTheListPanelOfItsKind()
    {
        var screen = PanelInspectorScreen.Show(windows);

        screen.Select(screen.Group<CamerasGroup>());
        Assert.True(screen.Header.IsVisible);
        Assert.Equal("Cameras", screen.Title.Text);
        Assert.False(screen.Placeholder.IsVisible);
        Assert.True(screen.Scroller.IsVisible);
        Assert.Same(screen.Layer, Assert.IsType<CamerasGroup>(screen.Editor.Content).Layer);
        Assert.Same(screen.Layer, screen.Find<TabLayerCamera>()!.DataContext);
        Assert.Null(screen.Find<TabLayerEntity>());

        screen.Select(screen.Group<EntitiesGroup>());
        Assert.Equal("Entities", screen.Title.Text);
        Assert.Same(screen.Layer, screen.Find<TabLayerEntity>()!.DataContext);
        Assert.Null(screen.Find<TabLayerCamera>());

        screen.Select(screen.Group<LightsGroup>());
        Assert.Equal("Lights", screen.Title.Text);
        Assert.Same(screen.Layer, screen.Find<TabLayerLight>()!.DataContext);
        Assert.Null(screen.Find<TabLayerEntity>());
    }

    [AvaloniaFact]
    public void Select_AnotherItemOrRename_UpdatesTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entity = screen.Group<EntitiesGroup>().Children[0];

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
        // The only camera: when it goes, the selection falls back to the group of cameras.
        var camera = screen.Group<CamerasGroup>().Children[0];
        screen.Select(camera);
        Assert.NotNull(screen.Find<CameraView>());

        screen.Layer.CameraManager.RemoveItem((IControl)camera.Item!);
        TestServiceProviderFactory.Pump();

        // The selection falls back to the group of cameras, which shows the panel of the list.
        Assert.Equal("Cameras", screen.Title.Text);
        Assert.IsType<CamerasGroup>(screen.Editor.Content);
        Assert.NotNull(screen.Find<TabLayerCamera>());
    }

    [AvaloniaFact]
    public void Select_AnItemInAList_SelectsItsEntryAndLeavesTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        // Selecting the first camera in its list moves the selection of the tree and not the inspector.
        screen.Layer.CameraManager.AddItem(typeof(CameraModel));
        TestServiceProviderFactory.Pump();
        var camera = screen.Group<CamerasGroup>().Children[0];

        screen.Layer.CameraManager.SelectAt(0);
        TestServiceProviderFactory.Pump();

        Assert.Same(camera, screen.Tree.SelectedNode);
        Assert.Null(screen.Tree.InspectedNode);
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
    [InlineData("entities group")]
    [InlineData("cameras group")]
    [InlineData("lights group")]
    public void Show_AnEditor_OpensEveryPanel(string kind)
    {
        var screen = PanelInspectorScreen.Show(windows);
        var node = kind switch
        {
            "composition" => screen.CompositionNode,
            "layer" => screen.LayerNode,
            "entity" => screen.Group<EntitiesGroup>().Children[0],
            "quad" => screen.Group<EntitiesGroup>().Children[1],
            "text" => screen.Group<EntitiesGroup>().Children[2],
            "camera" => screen.Group<CamerasGroup>().Children[0],
            "entities group" => screen.Group<EntitiesGroup>(),
            "cameras group" => screen.Group<CamerasGroup>(),
            "lights group" => screen.Group<LightsGroup>(),
            _ => screen.Group<LightsGroup>().Children[0]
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
        composition.LayerManager.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        var entity = screen.Group<EntitiesGroup>().Children[0];
        var item = entity.Item;
        screen.Select(entity);
        var otherEntities = screen.CompositionNode.Children[0].Children[1].Children.Single(group => group.Group is EntitiesGroup);

        screen.Tree.Drop(entity, otherEntities, DropPosition.Inside);
        TestServiceProviderFactory.Pump();

        Assert.Same(item, screen.Editor.Content);
        Assert.NotNull(screen.Find<PanelEntity>());
        Assert.Same(item, screen.Tree.SelectedNode!.Item);
    }

    [AvaloniaFact]
    public void Remove_TheCompositionOfTheSelectedLayer_ShowsTheHint()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Select(screen.LayerNode);
        Assert.NotNull(screen.Find<TabLayerPostFX>());

        screen.ViewModel.Project.CompositionManager.RemoveItem((IControl)screen.CompositionNode.Item!);
        TestServiceProviderFactory.Pump();

        Assert.Null(screen.Tree.SelectedNode);
        Assert.True(screen.Placeholder.IsEffectivelyVisible);
        Assert.False(screen.Header.IsVisible);
        Assert.False(screen.Scroller.IsVisible);
    }

    [AvaloniaFact]
    public void UndoAndRedo_OfARemoval_KeepTheInspectorWorking()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var camera = screen.Group<CamerasGroup>().Children[0];
        screen.Select(camera);

        screen.Layer.CameraManager.RemoveItem((IControl)camera.Item!);
        TestServiceProviderFactory.Pump();
        Assert.Equal("Cameras", screen.Title.Text);

        screen.UndoManager.Undo();
        TestServiceProviderFactory.Pump();
        screen.UndoManager.Redo();
        TestServiceProviderFactory.Pump();

        Assert.Equal("Cameras", screen.Title.Text);
        Assert.IsType<CamerasGroup>(screen.Editor.Content);
    }
}
