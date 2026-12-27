// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Entries;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// The entry controls during a drag that makes a new scene. Group A has one scene with entities. Group B has no scene.
public class TreeEntryControlsDragTests : IDisposable
{
    private const double PressX = 120;
    private const double PixelsPerLevel = 24;

    private readonly Scene scene;
    private readonly Window window;
    private readonly PanelProjectTree view;

    private double pressY;

    public TreeEntryControlsDragTests()
    {
        scene = CreateScene([1, 0], s => AddKinds(s.Layer));
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        view = screen.View;
        window = screen.Window;
    }

    public void Dispose() => window.Close();

    private PanelTreeEntries Panel => view.Entries;

    private TreeDrag Drag => Assert.IsType<TreeDrag>(view.EntryDrag.Drag);

    private Point InWindow(double x, double y) => Panel.TranslatePoint(new Point(x, y), window)!.Value;

    private void Start(TreeNode node)
    {
        TreeDragMouse.Render(window);
        pressY = Panel.Layout.PlaceOf(TreeKeys.Of(node))!.Y + 16;
        window.MouseDown(InWindow(PressX, pressY), MouseButton.Left);
        TreeDragMouse.MoveTo(window, InWindow(PressX, pressY + 8));
    }

    private void MoveTo(TreeCandidate candidate) =>
        TreeDragMouse.MoveTo(window, InWindow(PressX + (candidate.Place.Depth - Drag.Press.Depth) * PixelsPerLevel, candidate.Place.Y + Drag.Press.GrabOffsetY));

    private static Color IconColorOf(EntryTree entry) => Assert.IsAssignableFrom<ISolidColorBrush>(entry.IconForeground).Color;

    [AvaloniaFact]
    public void ShowDrag_AnEntityOntoAGroupWithNoScene_ShowsTheMarkerOfTheNewSceneAndTheEntityAsDragged()
    {
        var entity = scene.Rows<EntitiesGroup>(0)[0];
        Start(entity);
        var target = Drag.Candidates.First(candidate => candidate.Slot.Position == DropPosition.Inside && ReferenceEquals(candidate.Slot.ShownTarget.Model, scene.B));

        MoveTo(target);

        Assert.Same(target, Drag.Look!.Candidate);
        var marker = Assert.IsType<EntryTree>(Panel.EntryOf(target.Place.Key));
        var dragged = Assert.IsType<EntryTree>(Panel.EntryOf(new TreeEntryKey(entity.Item!, null, target.Place.Key)));
        var realScene = Assert.IsType<EntryTree>(Panel.EntryOf(scene.LayerNodeOfA(0)));
        Assert.Equal(TreeIcons.OfType(typeof(Layer)), marker.IconKey);
        Assert.Equal(entity.Header, Assert.IsType<EntryContent>(marker.IndentedContent).Text);
        Assert.Equal(IconColorOf(realScene), IconColorOf(marker));
        Assert.DoesNotContain(EntryTree.DraggedClass, marker.Classes);
        Assert.Equal(entity.EntryIconKey, dragged.IconKey);
        Assert.Contains(EntryTree.DraggedClass, dragged.Classes);
    }
}
