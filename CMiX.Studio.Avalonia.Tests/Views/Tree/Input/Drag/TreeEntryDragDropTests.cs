// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Entity = CMiX.Core.Entities.Entity;
using Image = CMiX.Core.Texturing.Sources.Image;
using Layer = CMiX.Core.Compositing.Layer;
using ScaleModifier = CMiX.Core.Modulation.Modifiers.ScaleModifier;
using TranslateModifier = CMiX.Core.Modulation.Modifiers.TranslateModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Input.Drag;

// The tree after a drop of a drag: the open cards, the flash and the scroll to the dropped entry.
public class TreeEntryDragDropTests : IDisposable
{
    // A point on the empty area of an entry at every depth: a drag from the triangle or the kind icon does not start.
    private const double PressX = 260;

    private Scene scene = null!;
    private Window window = null!;
    private PanelProjectTree view = null!;
    private Point last;

    public void Dispose() => window.Close();

    // Layer 1 of A has two entities, the first with two modifiers. Layer 2 of A and the layer of B are empty. Every card is open.
    private void Show(double height)
    {
        scene = CreateScene([2, 1], s =>
        {
            AddKinds(s.Layer);
            var entity = (Entity)s.Layer.ModelEntityManager.ManagerData.Items[0];
            entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
            entity.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        });
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        var screen = TreeTestScreen.Show(scene.Tree, 400, height);
        view = screen.View;
        window = screen.Window;
    }

    private PanelTreeEntries Panel => view.Entries;

    private TreeDrag Drag => Assert.IsType<TreeDrag>(view.EntryDrag.Drag);

    private ScrollViewer Scroller => view.GetVisualDescendants().OfType<ScrollViewer>().First(scroller => scroller.Name == "scroller");

    private TreeNode Entity(int index) => scene.Rows<EntitiesGroup>(0)[index];

    private static TreeNode TextureOf(TreeNode entity) => entity.Rows<TexturesGroup>()[0];

    private Layer LayerOfB => (Layer)scene.B.LayerManager.ManagerData.Items[0];

    private Point InWindow(double x, double y) => Panel.TranslatePoint(new Point(x, y), window)!.Value;

    private void MoveTo(double x, double y)
    {
        last = InWindow(x, y);
        TreeDragMouse.MoveTo(window, last);
    }

    private void DropInside(TreeNode source, TreeNode card)
    {
        TreeDragMouse.Render(window);
        var y = Panel.Layout.PlaceOf(TreeKeys.Of(source))!.Y + 16;
        window.MouseDown(InWindow(PressX, y), MouseButton.Left);
        MoveTo(PressX, y + 8);
        var target = Drag.Candidates.First(candidate => candidate.Slot.Position == DropPosition.Inside && ReferenceEquals(candidate.Slot.ShownTarget.Model, card.Item));
        MoveTo(PressX + (target.Place.Depth - Drag.Press.Depth) * 24, target.Place.Y + Drag.Press.GrabOffsetY);
        TreeDragMouse.Release(window, last);
        TreeTestScreen.Settle(window);
    }

    [AvaloniaFact]
    public void Release_ACardIntoAnotherList_GivesBackTheOpenStateOfTheCardAndOfEveryCardUnderIt()
    {
        Show(900);
        var entity = Entity(0).Item!;
        ((Entity)entity).Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(Image));
        ((Image)((Entity)entity).Texture.DiffuseTexture.TextureManager.ManagerData.Items[0]).TextureModifierManager.Edits.AddItem(typeof(Blur));
        TextureOf(Entity(0)).IsExpanded = false;
        TreeTestScreen.Settle(window);

        DropInside(Entity(0), scene.LayerNodeOfA(1));

        var dropped = scene.Tree.Selection.SelectedNode!;
        Assert.Same(entity, dropped.Item);
        Assert.True(dropped.IsExpanded);
        Assert.False(TextureOf(dropped).IsExpanded);
        Assert.True(scene.LayerNodeOfA(1).IsExpanded);
    }

    [AvaloniaFact]
    public void Release_OnACandidate_FlashesTheDroppedEntryInTheAccentColour()
    {
        Show(900);

        DropInside(Entity(1), scene.LayerNodeOfA(1));

        var entry = Assert.IsType<EntryTree>(Panel.EntryOf(scene.Tree.Selection.SelectedNode!));
        Assert.Contains(EntryTree.FlashClass, entry.Classes);
        Assert.Equal(((ISolidColorBrush)Application.Current!.FindResource("AccentBrush")!).Color, ((ISolidColorBrush)entry.FlashSurface.Background!).Color);
    }

    [AvaloniaFact]
    public void Flash_TheStyleOfAnEntry_FadesFromTheTokenInTheFlashTime()
    {
        Show(900);
        var entry = new EntryTree();

        var animation = entry.Styles.OfType<Style>().SelectMany(style => style.Animations).OfType<Animation>().Single();

        Assert.Equal(TimeSpan.FromSeconds(0.7), ThemeMotion.FlashDuration);
        Assert.Equal(ThemeMotion.FlashDuration, animation.Duration);
        Assert.Equal(Application.Current!.FindResource("OpacityFlash"), ((Setter)animation.Children[0].Setters[0]).Value);
    }

    [AvaloniaFact]
    public void Release_OnAPlaceOutOfView_BringsTheDroppedEntryIntoView()
    {
        Show(200);

        // The layer has two filters. The first filter is in view at the start, and the place of the drop is out of view.
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        TreeTestScreen.Settle(window);
        DropInside(scene.Rows<FiltersGroup>(0)[0], scene.LayerNodeOfB(0));

        var entry = Assert.IsType<EntryTree>(Panel.EntryOf(scene.Tree.Selection.SelectedNode!));
        var top = Panel.Bounds.Y + TreeEntryPlaces.GetTop(entry) - Scroller.Offset.Y;
        Assert.Contains(scene.Tree.Selection.SelectedNode!.Item!, LayerOfB.TextureModifierManager.ManagerData.Items);
        Assert.True(Scroller.Offset.Y > 0);
        Assert.InRange(top, 0, Scroller.Viewport.Height - entry.Box.Bounds.Height);
    }

    private static void FailOnChange(object? sender, NotifyCollectionChangedEventArgs e) => throw new InvalidOperationException("The list is broken.");

    [AvaloniaFact]
    public void Release_ADropThatFails_AddsAnErrorToTheLogAndTheNextDropWorks()
    {
        Show(900);
        var log = scene.Provider.GetRequiredService<Log>();
        var first = Entity(0);
        var second = Entity(1);
        var name = first.ShownName;
        var next = second.Item!;
        var target = scene.LayerOfA(1).ModelEntityManager.ManagerData.Items;

        target.CollectionChanged += FailOnChange;
        DropInside(first, scene.LayerNodeOfA(1));
        target.CollectionChanged -= FailOnChange;

        var entry = Assert.IsType<LogEntry>(log.Latest);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal($"The move of \"{name}\" stopped on an error: The list is broken.", entry.Text);
        Assert.False(scene.Tree.Drag.IsDragging);

        DropInside(second, scene.LayerNodeOfB(0));

        Assert.Contains(next, LayerOfB.ModelEntityManager.ManagerData.Items);
        Assert.DoesNotContain(next, scene.Layer.ModelEntityManager.ManagerData.Items);
        Assert.Single(log.All);
    }
}
