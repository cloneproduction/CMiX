// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Messages;
using CMiX.Studio.Avalonia.Shell.FileDrop;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;
using Entity = CMiX.Core.Entities.Entity;
using VideoPlayer = CMiX.Core.Texturing.Sources.VideoPlayer;

namespace CMiX.Studio.Avalonia.Tests.Shell.FileDrop;

// Files from disk over the tree: the rules of TreeFileDropRules, the marks of the drop, the outline of the target.
public class TreeFileDropTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("list-tree-drop");
    private Window? window;
    private PanelProjectTree? view;
    private Scene? scene;

    public void Dispose()
    {
        window?.Close();
        temp.Dispose();
    }

    private PanelProjectTree View => view!;

    private Scene Shown => scene!;

    private PanelTreeEntries Entries => View.Entries;

    // One layer with entities, a texture modifier and modifiers, every card open.
    private void Show(int[] layers)
    {
        scene = CreateScene(layers, s => { if (layers.Length > 0) AddKinds(s.Layer); });
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        var screen = TreeTestScreen.Show(scene.Tree, 400, 700);
        view = screen.View;
        window = screen.Window;
        scene.ClearUndo();
    }

    private DataObject FilesOf(params string[] paths)
    {
        var provider = window!.StorageProvider;
        var items = paths.Select(path => (IStorageItem)provider.TryGetFileFromPathAsync(new Uri(path)).GetAwaiter().GetResult()!).ToArray();
        var data = new DataObject();
        data.Set(DataFormats.Files, items);
        return data;
    }

    private void Drag(Point point, DataObject data, RawDragEventType last)
    {
        var effects = DragDropEffects.Copy | DragDropEffects.Move;
        window!.DragDrop(point, RawDragEventType.DragEnter, data, effects);
        window.DragDrop(point, RawDragEventType.DragOver, data, effects);
        if (last != RawDragEventType.DragOver)
            window.DragDrop(point, last, data, effects);
        Dispatcher.UIThread.RunJobs();
        TreeTestScreen.Settle(window);
    }

    private Point EntryPoint(TreeNode node)
    {
        var entry = Assert.IsType<EntryTree>(Entries.EntryOf(node));
        return entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), window!)!.Value;
    }

    private Point UnderTheEntries() => Entries.TranslatePoint(new Point(200, Entries.Layout.TotalHeight + 40), window!)!.Value;

    private TreeNode[] Entities => Shown.Rows<EntitiesGroup>(0);

    private TreeNode Filter => Shown.Rows<FiltersGroup>(0)[0];

    private Composition CompositionAt(int index) => (Composition)Shown.Project.CompositionManager.ManagerData.Items[index];

    [AvaloniaFact]
    public void Drop_AnImageUnderTheEntriesOfAnEmptyTree_AddsItsTextureToTheRootOnOutput1AsOneUndoStep()
    {
        Show([]);
        var undo = Shown.Provider.GetRequiredService<CMiX.Foundation.Undo.UndoManager>();
        undo.Clear();

        Drag(UnderTheEntries(), FilesOf(temp.File("one.png")), RawDragEventType.Drop);

        var image = Assert.IsType<CMiX.Core.Texturing.Sources.Image>(Assert.Single(Shown.Project.CompositionManager.ManagerData.Items));
        Assert.Equal(1, image.SelectedOutput.Value);
        Assert.Equal(1, undo.StepCount);

        undo.Undo();

        Assert.Empty(Shown.Project.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Drop_ATextFileUnderTheEntriesOfAnEmptyTree_AddsOnlyASceneWithTheEntityOnOutput1AsOneUndoStep()
    {
        Show([]);
        var undo = Shown.Provider.GetRequiredService<CMiX.Foundation.Undo.UndoManager>();
        undo.Clear();

        Drag(UnderTheEntries(), FilesOf(temp.File("notes.txt")), RawDragEventType.Drop);

        var layer = Assert.IsType<CMiX.Core.Compositing.Layer>(Assert.Single(Shown.Project.CompositionManager.ManagerData.Items));
        Assert.Single(layer.ModelEntityManager.ManagerData.Items);
        Assert.Equal(1, layer.SelectedOutput.Value);
        Assert.Equal(1, undo.StepCount);

        undo.Undo();

        Assert.Empty(Shown.Project.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Drop_AnImageOnACompositionEntry_AddsItsTextureToTheStackOfTheComposition()
    {
        Show([1]);

        Drag(EntryPoint(Shown.CompositionNode), FilesOf(temp.File("one.png")), RawDragEventType.Drop);

        Assert.Equal(2, CompositionAt(0).LayerManager.ManagerData.Items.Count);
        Assert.Single(CompositionAt(0).LayerManager.ManagerData.Items.OfType<CMiX.Core.Texturing.Sources.Image>());
        Assert.Single(Shown.Project.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Drop_ATextFileOnACompositionEntry_AddsALayerUnderTheComposition()
    {
        Show([1]);

        Drag(EntryPoint(Shown.CompositionNode), FilesOf(temp.File("notes.txt")), RawDragEventType.Drop);

        Assert.Equal(2, CompositionAt(0).LayerManager.ManagerData.Items.OfType<CMiX.Core.Compositing.Layer>().Count());
    }

    [AvaloniaFact]
    public void Drop_FilesOnAFilterOfALayer_AddsTheEntityToTheLayer()
    {
        Show([1]);
        var before = Shown.Layer.ModelEntityManager.ManagerData.Items.Count;

        Drag(EntryPoint(Filter), FilesOf(temp.File("one.png")), RawDragEventType.Drop);

        Assert.Equal(before + 1, Shown.Layer.ModelEntityManager.ManagerData.Items.Count);
    }

    [AvaloniaFact]
    public void Drop_FilesOnATextureOfAnEntity_AddsTheEntityToTheLayer()
    {
        Show([1]);
        Shown.Layer.ModelEntityManager.AddItem(typeof(Entity));
        var entity = (Entity)Shown.Layer.ModelEntityManager.ManagerData.Items[^1];
        entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));
        var entityNode = Entities.Single(child => child.Item == entity);
        var texture = Assert.Single(Scene.Rows<TexturesGroup>(entityNode));
        var before = Shown.Layer.ModelEntityManager.ManagerData.Items.Count;

        Shown.Tree.DropPaths(texture, [temp.File("one.png")]);

        Assert.Equal(before + 1, Shown.Layer.ModelEntityManager.ManagerData.Items.Count);
        Assert.Single(Shown.Project.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Drop_OfThreeFiles_SendsOneMessage()
    {
        Show([1]);
        var before = Shown.Layer.ModelEntityManager.ManagerData.Items.Count;
        var recorder = new RecordingMessageSender();
        Shown.Provider.GetRequiredService<ControlMessenger>().Register(recorder);

        Shown.Tree.DropPaths(Shown.LayerNode, [temp.File("one.png"), temp.File("two.png"), temp.File("three.png")]);

        Assert.Equal(before + 3, Shown.Layer.ModelEntityManager.ManagerData.Items.Count);
        Assert.IsType<MessageTransaction>(Assert.Single(recorder.Outgoing));
    }

    [AvaloniaFact]
    public void DropPaths_AFolderWithImagesOnALayer_AddsAnEntityWithAVideoPlayer()
    {
        Show([1]);
        var before = Shown.Layer.ModelEntityManager.ManagerData.Items.ToList();

        Shown.Tree.DropPaths(Shown.LayerNode, [temp.Folder("frames", "frame_0001.png")]);

        var added = Assert.Single(Shown.Layer.ModelEntityManager.ManagerData.Items.Except(before));
        var entity = Assert.IsType<Entity>(added);
        Assert.IsType<VideoPlayer>(Assert.Single(entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items));
    }

    [AvaloniaFact]
    public void DragOver_FilesOverEachEntry_MarksOnlyTheEntryThatTakesThem()
    {
        Show([1]);
        var data = FilesOf(temp.File("one.png"));

        Drag(EntryPoint(Shown.LayerNode), data, RawDragEventType.DragOver);
        Assert.Same(Shown.LayerNode, Entries.Surfaces.DropTarget);

        Drag(EntryPoint(Entities[0]), data, RawDragEventType.DragOver);
        Assert.Null(Entries.Surfaces.DropTarget);

        Drag(EntryPoint(Filter), data, RawDragEventType.DragOver);
        Assert.Null(Entries.Surfaces.DropTarget);

        Drag(EntryPoint(Shown.CompositionNode), data, RawDragEventType.DragOver);
        Assert.Same(Shown.CompositionNode, Entries.Surfaces.DropTarget);

        Drag(UnderTheEntries(), data, RawDragEventType.DragOver);
        Assert.Null(Entries.Surfaces.DropTarget);
        Assert.False(Entries.Surfaces.Outline.IsVisible);
    }

    [AvaloniaFact]
    public void DragOver_ACard_FramesTheCardInsideItsAreaInTheKindColour()
    {
        Show([1]);
        var layer = Shown.LayerNode;

        Drag(EntryPoint(layer), FilesOf(temp.File("one.png")), RawDragEventType.DragOver);

        var place = Entries.Layout.PlaceOf(TreeKeys.Of(layer))!;
        var outline = Entries.Surfaces.Outline;
        Assert.True(outline.IsVisible);
        Assert.Equal(new Rect(0, place.Y, Entries.Bounds.Width, place.AreaHeight), outline.Bounds);
        Assert.Equal(new Thickness(1.5), outline.BorderThickness);
        var expected = CategoryPalette.FromApplication().ForListTree(layer.Category!.Value, layer.ComposableDepth).DropOutline;
        Assert.Equal(expected, ((ISolidColorBrush)outline.BorderBrush!).Color);
        Assert.Contains(FrameTreeCard.DropTargetClass, Entries.Surfaces.CardAreaOf(TreeKeys.Of(layer))!.Classes);
    }

    [AvaloniaFact]
    public void DragLeave_AfterADragOverAnEntry_TakesTheMarkAway()
    {
        Show([1]);
        var data = FilesOf(temp.File("one.png"));
        Drag(EntryPoint(Shown.LayerNode), data, RawDragEventType.DragOver);

        window!.DragDrop(new Point(-10, -10), RawDragEventType.DragLeave, data, DragDropEffects.Copy);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(Entries.Surfaces.DropTarget);
        Assert.False(Entries.Surfaces.Outline.IsVisible);
    }

    [AvaloniaFact]
    public void Drop_FilesThatTheTreeRefuses_AddsNothing()
    {
        Show([]);

        Drag(UnderTheEntries(), FilesOf(temp.File("notes.xyz")), RawDragEventType.Drop);

        Assert.Empty(Shown.Project.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void DragOver_FilesThatTheTreeRefusesAtTheBottomEdge_ScrollsNot()
    {
        Show([3]);
        var edge = View.Scroller.TranslatePoint(new Point(200, View.Scroller.Bounds.Height - 4), window!)!.Value;

        Drag(edge, FilesOf(temp.File("notes.xyz")), RawDragEventType.DragOver);

        Assert.False(View.AutoScroll.IsRunning);
    }
}
