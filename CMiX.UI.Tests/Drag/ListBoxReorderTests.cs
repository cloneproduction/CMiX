// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Drag;
using CMiX.UI.KeyHints;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Drag;

// The drag of an item is a temporary mode: a drop moves the item, Escape and a right press move nothing.
public class ListBoxReorderTests
{
    private const double ItemHeight = 40;

    private sealed class RecordingReorder : IReorderTarget
    {
        public bool DragHandleIsPressed { get; set; } = true;
        public List<(int Source, int Insert)> Drops { get; } = [];
        public bool CanDrop(int sourceIndex, int insertIndex) => insertIndex != sourceIndex && insertIndex != sourceIndex + 1;
        public void Dropped(int sourceIndex, int insertIndex) => Drops.Add((sourceIndex, insertIndex));
    }

    private sealed class Scene
    {
        public RecordingReorder Target { get; } = new();
        public ItemsControl List { get; }
        public Window Window { get; }

        public Scene()
        {
            List = new ItemsControl
            {
                ItemsSource = new[] { "one", "two", "three" },
                ItemTemplate = new FuncDataTemplate<string>((text, _) => new Border { Height = ItemHeight, Background = Brushes.Gray, Child = new TextBlock { Text = text } }),
                VerticalAlignment = VerticalAlignment.Top,
                ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Duplicate" } } },
            };
            ListBoxReorder.SetTarget(List, Target);
            Window = TestWindow.Show(List, 300, 300);
        }

        public Point At(double y) => List.TranslatePoint(new Point(50, y), Window)!.Value;

        // Presses the first item and moves the pointer under the last item.
        public void DragFirstUnderLast()
        {
            TestWindow.Render();
            Window.MouseMove(At(ItemHeight / 2));
            Window.MouseDown(At(ItemHeight / 2), MouseButton.Left);
            Window.MouseMove(At(ItemHeight * 2), RawInputModifiers.LeftMouseButton);
            Window.MouseMove(At(ItemHeight * 2.75), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }

        public void ReleaseUnderLast()
        {
            Window.MouseUp(At(ItemHeight * 2.75), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void Drop_UnderTheLastItem_MovesTheItemOnce()
    {
        var scene = new Scene();

        scene.DragFirstUnderLast();
        Assert.NotNull(scene.List.Cursor);
        scene.ReleaseUnderLast();

        Assert.Equal(new[] { (0, 3) }, scene.Target.Drops);
        Assert.False(scene.Target.DragHandleIsPressed);
        Assert.Null(scene.List.Cursor);
    }

    [AvaloniaFact]
    public void Escape_DuringADrag_MovesNothingAndEndsTheDrag()
    {
        var scene = new Scene();

        scene.DragFirstUnderLast();
        scene.Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(scene.List.Cursor);
        Assert.False(scene.Target.DragHandleIsPressed);
        scene.ReleaseUnderLast();

        Assert.Empty(scene.Target.Drops);
    }

    [AvaloniaFact]
    public void CanMove_TheContentOfAnItemAndTheList_IsTrueOnlyForTheContent()
    {
        var scene = new Scene();
        TestWindow.Render();
        var content = scene.List.GetVisualDescendants().OfType<Border>().First(border => border.Background == Brushes.Gray);

        Assert.True(ListBoxReorder.CanMove(content));
        Assert.False(ListBoxReorder.CanMove(scene.List));
    }

    private static ItemsControl ListOf(Control item) => new() { ItemsSource = new[] { "one" }, ItemTemplate = new FuncDataTemplate<string>((_, _) => item) };

    [AvaloniaFact]
    public void CanMove_AnItemWithAPartBetweenItAndItsContainer_IsTrueOnlyWithATarget()
    {
        var item = new Border { Height = ItemHeight };
        var list = ListOf(new Decorator { Child = item });
        var window = TestWindow.Show(list);
        Assert.False(ListBoxReorder.CanMove(item));

        ListBoxReorder.SetTarget(list, new RecordingReorder());

        Assert.True(ListBoxReorder.CanMove(item));
        window.Close();
    }

    [AvaloniaFact]
    public void CanMove_AnItemOfAnInnerListWithNoTarget_IsFalse()
    {
        var item = new Border { Height = ItemHeight };
        var inner = ListOf(item);
        var outer = ListOf(new Decorator { Child = inner });
        ListBoxReorder.SetTarget(outer, new RecordingReorder());
        var window = TestWindow.Show(outer);

        Assert.False(ListBoxReorder.CanMove(item));
        Assert.True(ListBoxReorder.CanMove(inner));
        window.Close();
    }

    [AvaloniaFact]
    public void Drag_AnItem_ShowsTheCancelHintsUntilTheRelease()
    {
        var scene = new Scene();

        scene.DragFirstUnderLast();
        Assert.Same(ListBoxReorder.DraggingHints, KeyHintPointer.GetContent(scene.Window)?.Hints);
        scene.ReleaseUnderLast();

        Assert.Null(KeyHintSource.GetHints(scene.List));
        Assert.Null(KeyHintPointer.GetContent(scene.Window));
    }

    [AvaloniaFact]
    public void RightPress_DuringADrag_MovesNothingAndOpensNoMenu()
    {
        var scene = new Scene();

        scene.DragFirstUnderLast();
        scene.Window.MouseDown(scene.At(ItemHeight * 2.75), MouseButton.Right);
        scene.Window.MouseUp(scene.At(ItemHeight * 2.75), MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(scene.List.Cursor);
        scene.ReleaseUnderLast();

        Assert.Empty(scene.Target.Drops);
        Assert.NotEqual(true, scene.List.ContextMenu?.IsOpen);
    }

    [AvaloniaFact]
    public void RightClick_AfterADragEndedByARightPress_OpensTheMenu()
    {
        var scene = new Scene();
        scene.DragFirstUnderLast();
        scene.Window.MouseDown(scene.At(ItemHeight * 2.75), MouseButton.Right);
        scene.Window.MouseUp(scene.At(ItemHeight * 2.75), MouseButton.Right);
        scene.ReleaseUnderLast();

        scene.Window.MouseDown(scene.At(ItemHeight / 2), MouseButton.Right);
        scene.Window.MouseUp(scene.At(ItemHeight / 2), MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.True(scene.List.ContextMenu!.IsOpen);
        scene.List.ContextMenu.Close();
    }
}
