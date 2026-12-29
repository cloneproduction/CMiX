// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection;

// The resize of a list is a temporary mode: Escape and a right press give back the height of the press.
public class ListBoxCMiXTests
{
    private sealed class Scene
    {
        public ListBoxCMiX List { get; }
        public Window Window { get; }
        // The body of the template that the list has now.
        public Border Bd => List.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Bd");
        public double HeightAtPress { get; private set; }

        public Scene()
            : this(Tokens.ListVisibleItems)
        {
        }

        public Scene(int minItemCount)
            : this(minItemCount, Tokens.Theme(typeof(ListBoxCMiX)))
        {
        }

        public Scene(int minItemCount, ControlTheme theme)
        {
            List = new ListBoxCMiX
            {
                Theme = theme,
                VerticalAlignment = VerticalAlignment.Top,
                MinItemCount = minItemCount,
                ItemsSource = Enumerable.Range(1, 30).Select(i => "Item " + i).ToList(),
                ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text }),
            };
            Window = TestWindow.Show(List, 400, 800);
        }

        public static Scene Plain() => new(Tokens.ListVisibleItems, Tokens.Theme("ListBoxCMiXPlain"));

        public BorderPositioned Frame => Support.Parts.Find<BorderPositioned>(List, "outerBorder");

        // The box of the entry in the list.
        public Rect BoxOfEntry(int index)
        {
            var entry = List.ContainerFromIndex(index)!;
            return new Rect(entry.Bounds.Size).TransformToAABB(entry.TransformToVisual(List)!.Value);
        }

        // Resizes the list by whole entries and releases the button.
        public void ResizeAndRelease(int entries)
        {
            var end = Resize(Tokens.EntryPitch * entries);
            Window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        public void PressEscape()
        {
            Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }

        // Takes the list out of the window and puts it back with a new template.
        public void AttachAgain()
        {
            var before = Bd;
            var template = List.Template;
            List.Template = null;
            List.ApplyTemplate();
            Window.Content = null;
            Dispatcher.UIThread.RunJobs();
            List.Template = template;
            Window.Content = List;
            Dispatcher.UIThread.RunJobs();
            Assert.NotSame(before, Bd);
        }

        private Point HandleAt(double dy)
        {
            var handle = List.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "resizeBorder");
            var center = new Point(handle.Bounds.Width / 2, handle.Bounds.Height / 2 + dy);
            return handle.TranslatePoint(center, Window)!.Value;
        }

        // Presses the handle and moves the pointer three entries down.
        public void ResizeThreeEntriesDown() => Resize(Tokens.EntryPitch * 3);

        // Presses the handle and moves the pointer by dy. Gives the last point.
        public Point Resize(double dy)
        {
            TestWindow.Render();
            HeightAtPress = Bd.Height;
            Window.MouseMove(HandleAt(0));
            Window.MouseDown(HandleAt(0), MouseButton.Left);
            var end = HandleAt(dy);
            Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            return end;
        }
    }

    [AvaloniaFact]
    public void Resize_ThreeEntriesDown_SnapsToWholeEntries()
    {
        var scene = new Scene();

        scene.ResizeThreeEntriesDown();

        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems + 3), scene.Bd.Height);
    }

    [AvaloniaFact]
    public void Resize_FarUp_StopsAtTheMinimum()
    {
        var scene = new Scene();

        scene.Resize(-scene.Bd.Height * 2);

        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems), scene.Bd.Height);
    }

    [AvaloniaFact]
    public void RightPress_DuringAResize_GivesBackTheHeight()
    {
        var scene = new Scene();

        scene.ResizeThreeEntriesDown();
        Assert.NotEqual(scene.HeightAtPress, scene.Bd.Height);
        scene.Window.MouseDown(scene.List.TranslatePoint(new Point(20, 20), scene.Window)!.Value, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(scene.HeightAtPress, scene.Bd.Height);
    }

    [AvaloniaFact]
    public void Escape_DuringAResize_GivesBackTheHeight()
    {
        var scene = new Scene();

        scene.ResizeThreeEntriesDown();
        Assert.NotEqual(scene.HeightAtPress, scene.Bd.Height);
        scene.Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(scene.HeightAtPress, scene.Bd.Height);
    }

    [AvaloniaFact]
    public void Resize_TwoTimes_KeepsTheCountAfterANewTemplate()
    {
        var scene = new Scene();
        var count = Tokens.ListVisibleItems;

        for (var time = 0; time < 2; time++)
        {
            scene.ResizeAndRelease(3);
            count += 3;
            Assert.Equal(count, scene.List.ShownItemCount);
            Assert.Equal(Tokens.ListHeight(count), scene.Bd.Height);

            scene.AttachAgain();
            Assert.Equal(count, scene.List.ShownItemCount);
            Assert.Equal(Tokens.ListHeight(count), scene.Bd.Height);
        }
    }

    [AvaloniaFact]
    public void Escape_TwoTimes_KeepsTheOldCount()
    {
        var scene = new Scene();
        scene.ResizeAndRelease(2);
        var count = Tokens.ListVisibleItems + 2;

        for (var time = 0; time < 2; time++)
        {
            var end = scene.Resize(Tokens.EntryPitch * 3);
            Assert.Equal(Tokens.ListHeight(count + 3), scene.Bd.Height);
            scene.PressEscape();
            scene.Window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(count, scene.List.ShownItemCount);
            Assert.Equal(Tokens.ListHeight(count), scene.Bd.Height);
        }
    }

    [AvaloniaFact]
    public void ShownItemCount_WithABinding_TakesTheValueAndGivesItBack()
    {
        var scene = new Scene();
        var source = new Slider { Maximum = 100, Value = Tokens.ListVisibleItems + 1 };
        scene.List.Bind(ListBoxCMiX.ShownItemCountProperty, new Binding(nameof(Slider.Value)) { Source = source });
        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems + 1), scene.Bd.Height);

        scene.ResizeAndRelease(2);
        Assert.Equal(Tokens.ListVisibleItems + 3, source.Value);

        source.Value = Tokens.ListVisibleItems + 4;
        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems + 4), scene.Bd.Height);

        scene.ResizeAndRelease(-2);
        Assert.Equal(Tokens.ListVisibleItems + 2, source.Value);
    }

    [AvaloniaFact]
    public void ShownItemCount_BelowMinItemCount_ShowsMinItemCount()
    {
        var scene = new Scene();

        scene.List.ShownItemCount = 1;

        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems), scene.Bd.Height);
        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems), scene.List.MinHeight);
    }

    [AvaloniaFact]
    public void ShownItemCount_SetBeforeTheTemplate_GivesTheHeight()
    {
        var list = new ListBoxCMiX { ShownItemCount = 7, MinItemCount = 3 };
        TestWindow.Show(list, 400, 800);

        Assert.Equal(Tokens.ListHeight(7), Support.Parts.Find<Border>(list, "Bd").Height);
        Assert.Equal(Tokens.ListHeight(3), list.MinHeight);
    }

    [AvaloniaFact]
    public void ShownItemCount_WithMinItemCountZero_LeavesTheHeightToMinHeight()
    {
        var scene = new Scene(0);
        scene.List.MinHeight = 100;
        scene.List.ShownItemCount = 7;
        scene.AttachAgain();
        Assert.Equal(100, scene.Bd.Height);

        scene.ResizeAndRelease(3);
        Assert.True(scene.Bd.Height > 100, $"The body is {scene.Bd.Height} high.");
        Assert.Equal(7, scene.List.ShownItemCount);
    }

    // The space above and below the entries comes from the template, so a theme with another padding needs no code.
    [AvaloniaFact]
    public void Height_WithAnotherPaddingOfTheScrollViewer_HoldsWholeEntries()
    {
        var scene = new Scene();
        var scroll = Support.Parts.Find<ScrollViewer>(scene.List, "PART_ScrollViewer");

        scroll.Padding = default;
        scene.List.ShownItemCount = 8;

        Assert.Equal(Tokens.ListHeight(8) - Tokens.ListMargin, scene.Bd.Height);
    }

    // The default theme: the outline, then ListScrollMargin on every side of the entries.
    [AvaloniaFact]
    public void Show_TheDefaultTheme_HasABoxAndAnInsetAroundTheEntries()
    {
        var scene = new Scene();
        var outline = Tokens.Get<Thickness>("OutlineThickness");
        var inset = Tokens.Get<Thickness>("ListScrollMargin");
        var entry = scene.BoxOfEntry(0);

        Assert.Equal(Tokens.Color("SurfaceSubBandBrush"), ((ISolidColorBrush)scene.Frame.Background!).Color);
        Assert.Equal(outline, scene.Frame.BorderThickness);
        Assert.Equal(new Point(outline.Left + inset.Left, outline.Top + inset.Top), entry.TopLeft);
        Assert.Equal(scene.List.Bounds.Width - outline.Right - inset.Right, entry.Right);
        Assert.Equal(Tokens.ListHeight(Tokens.ListVisibleItems), scene.Bd.Bounds.Height);
    }

    [AvaloniaFact]
    public void Show_ThePlainTheme_HasNoFillAndNoOutline()
    {
        var scene = Scene.Plain();

        Assert.Equal(0, ((ISolidColorBrush)scene.Frame.Background!).Color.A);
        Assert.Equal(default, scene.Frame.BorderThickness);

        PseudoClassInput.Force(scene.Frame, ":pointerover");

        Assert.Equal(default, scene.Frame.BorderThickness);
    }

    [AvaloniaFact]
    public void Show_ThePlainTheme_TheEntriesHaveNoInsetAndLeaveTheRoomOfTheScrollBar()
    {
        var scene = Scene.Plain();
        var bar = scene.List.GetVisualDescendants().OfType<ScrollBar>().Single(part => part.Name == "PART_VerticalScrollBar");
        var first = scene.BoxOfEntry(0);
        var last = scene.BoxOfEntry(Tokens.ListVisibleItems - 1);

        Assert.Equal(default, first.TopLeft);
        Assert.Equal(scene.Bd.Bounds.Height, last.Bottom);
        Assert.Equal(scene.List.Bounds.Width - Tokens.Get<double>("ScrollBarSize"), first.Right);
        Assert.True(bar.IsVisible, "The list has no scroll bar.");
        Assert.True(bar.TranslatePoint(default, scene.List)!.Value.X >= first.Right, "The scroll bar covers an entry.");
    }

    [AvaloniaFact]
    public void Resize_ThePlainTheme_HoldsWholeEntries()
    {
        var scene = Scene.Plain();
        var count = Tokens.ListVisibleItems;
        Assert.Equal(Tokens.ListHeight(count) - Tokens.ListMargin, scene.Bd.Height);

        for (var time = 0; time < 2; time++)
        {
            scene.ResizeAndRelease(3);
            count += 3;

            Assert.Equal(count, scene.List.ShownItemCount);
            Assert.Equal(Tokens.ListHeight(count) - Tokens.ListMargin, scene.Bd.Height);
            Assert.Equal(scene.Bd.Bounds.Height, scene.BoxOfEntry(count - 1).Bottom);
        }
    }

    [AvaloniaFact]
    public void Show_AtRestAndUnderThePointer_HasTheOutlineOfAnInputField()
    {
        var scene = new Scene();
        var frame = Support.Parts.Find<BorderPositioned>(scene.List, "outerBorder");

        Assert.Same(Tokens.Theme("BorderOutlined"), frame.Theme);
        Assert.Equal(Tokens.Color("OutlineInputBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
        Assert.Equal(Tokens.Color("SurfaceSubBandBrush"), ((ISolidColorBrush)frame.Background!).Color);

        PseudoClassInput.Force(frame, ":pointerover");

        Assert.Equal(Tokens.Color("OutlineInputHoverBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
    }
}
