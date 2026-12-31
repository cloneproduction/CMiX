// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One mouse drag of entries of the tree, in parts: Ready, Start, MoveTo, Release. Start, MoveTo and Release hold the input and the
// layout that it causes, and no drawing of a frame. Ready, Settle and Cancel are not for the measured time.
internal sealed class MeasuredTreeDrag
{
    private const double PressX = 130;

    // Two presses at one point are a double click, so each press is beside the one before.
    private const double PressStep = 10;

    // Longer than the threshold that starts a drag.
    private static Vector StartMove => new(0, 2 * TreeDragNumbers.Default.Threshold);

    private readonly MeasuredScreen screen;
    private int presses;
    private Point press;
    private Point last;

    public MeasuredTreeDrag(MeasuredScreen screen)
    {
        this.screen = screen;
    }

    public bool IsRunning => screen.View.EntryDrag.IsDragging;

    public TreeDrag Drag => Assert.IsType<TreeDrag>(screen.View.EntryDrag.Drag);

    public TreePlace Picked => Drag.Look!.Candidate.Place;

    // The pointer is over the last item, near the top of the view. Several items are selected. One item is not: the press selects it.
    public void Ready(IReadOnlyList<IControl> items)
    {
        Cancel();
        screen.Tree.Selection.SelectedNode = null;
        if (items.Count > 1)
        {
            foreach (var item in items)
                screen.Tree.Selection.AddToSelection(screen.NodeOf(item));
        }

        var pressed = screen.NodeOf(items[^1]);
        screen.ScrollToTop(pressed);
        screen.Settle();
        presses++;
        var place = screen.View.Entries.Layout.PlaceOf(TreeKeys.Of(pressed))!;
        press = InWindow(PressX + presses % 2 * PressStep, place.Y + place.EntryHeight / 2);
        screen.Input.Move(press);
        TestServiceProviderFactory.Pump();
    }

    // The press and the first move.
    public void Start()
    {
        screen.Input.Press(press);
        MoveTo(press + StartMove);
    }

    public void MoveTo(Point point)
    {
        MoveWithNoLayout(point);
        TestServiceProviderFactory.Pump();
    }

    // For a frame that holds other actions too: the layout comes after all of them.
    public void MoveWithNoLayout(Point point)
    {
        last = point;
        screen.Input.Drag(point);
    }

    public void Release()
    {
        screen.Input.Release(last);
        TestServiceProviderFactory.Pump();
    }

    // Escape, then the button goes up. Nothing moves.
    public void Cancel()
    {
        if (IsRunning)
            TreeDragMouse.Cancel(screen.Window, last);
    }

    // The point where the place is the nearest one.
    public Point PointOf(TreePlace place)
    {
        var level = place.Depth - Drag.Press.Depth;
        return InWindow(Drag.Press.Pointer.X + level * TreeDragNumbers.Default.PixelsPerLevel, place.Y + Drag.Press.GrabOffsetY);
    }

    public TreePlace PlaceAt(PrefabManager list, int index) =>
        Drag.Candidates.Single(candidate => ReferenceEquals(candidate.Slot.ListPlace.List, list) && candidate.Slot.ListPlace.Index == index).Place;

    // The other places of the view, from the top, with no place in the zone of the scroll. Two slots of a block can give one place.
    public IReadOnlyList<TreePlace> PlacesInView()
    {
        var picked = Picked;
        return Drag.Candidates.Select(candidate => candidate.Place).Distinct().Where(place => place != picked && IsInView(PointOf(place))).ToList();
    }

    private bool IsInView(Point point)
    {
        var scroller = screen.View.Scroller;
        var y = screen.Window.TranslatePoint(point, scroller)!.Value.Y;
        return y > TreeAutoScroll.EdgeZone && y < scroller.Bounds.Height - TreeAutoScroll.EdgeZone;
    }

    private Point InWindow(double x, double y) => screen.View.Entries.TranslatePoint(new Point(x, y), screen.Window)!.Value;
}
