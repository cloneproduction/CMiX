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
using Avalonia.Markup.Xaml.Templates;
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

    // The list builds only the entries in view.

    private const int ManyItems = 400;

    private static ListBoxCMiX ListOf(int count, int shownCount) => new()
    {
        VerticalAlignment = VerticalAlignment.Top,
        MinItemCount = Tokens.ListVisibleItems,
        ShownItemCount = shownCount,
        ItemsSource = Enumerable.Range(1, count).Select(i => "Item " + i).ToList(),
        ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text }),
    };

    // The same list with a panel that builds every entry and sets the gap itself.
    private static ListBoxCMiX ListWithEveryEntry(int count, int shownCount)
    {
        var list = ListOf(count, shownCount);
        list.ItemsPanel = Tokens.Get<ItemsPanelTemplate>("ItemsPanelEntries");
        list.ItemContainerTheme = Tokens.Theme(typeof(ListBoxItem));
        return list;
    }

    private static ScrollViewer ScrollOf(ListBoxCMiX list) => Support.Parts.Find<ScrollViewer>(list, "PART_ScrollViewer");

    private static void ScrollTo(ListBoxCMiX list, double offset)
    {
        ScrollOf(list).Offset = new Vector(0, offset);
        Dispatcher.UIThread.RunJobs();
    }

    private static Rect PlaceIn(Visual parent, Control entry) => new Rect(entry.Bounds.Size).TransformToAABB(entry.TransformToVisual(parent)!.Value);

    // The entries that the user sees, from top to bottom: the index and the place in the list.
    private static List<(int Index, Rect Place)> EntriesInView(ListBoxCMiX list)
    {
        var view = PlaceIn(list, ScrollOf(list));
        return list.GetVisualDescendants().OfType<ListBoxItem>()
            .Where(entry => entry.IsVisible)
            .Select(entry => (list.IndexFromContainer(entry), PlaceIn(list, entry)))
            .Where(entry => entry.Item2.Bottom > view.Top + 0.01 && entry.Item2.Top < view.Bottom - 0.01)
            .OrderBy(entry => entry.Item2.Top)
            .ToList();
    }

    [AvaloniaFact]
    public void Show_ManyItems_BuildsOnlyTheEntriesInView()
    {
        var list = ListOf(ManyItems, Tokens.ListVisibleItems);
        TestWindow.Show(list, 400, 800);

        foreach (var first in new[] { 0, 200, 395, 0 })
        {
            ScrollTo(list, first * Tokens.EntryPitch);

            Assert.InRange(list.GetRealizedContainers().Count(), Tokens.ListVisibleItems, Tokens.ListVisibleItems + 4);
            Assert.Equal(Enumerable.Range(first, Tokens.ListVisibleItems),
                EntriesInView(list).Select(entry => entry.Index).Where(index => index >= first).Take(Tokens.ListVisibleItems));
        }
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void Show_ManyItems_HasTheSizesOfAListThatBuildsEveryEntry(double scale)
    {
        foreach (var count in new[] { 0, 1, 3, 5, 30, ManyItems })
        {
            foreach (var shownCount in new[] { Tokens.ListVisibleItems, 10 })
            {
                var list = ListOf(count, shownCount);
                var other = ListWithEveryEntry(count, shownCount);
                var windows = new[] { list, other }.Select(shown => TestWindow.ShowAtScale(shown, scale, 400, 800)).ToList();
                Assert.Equal(count, other.GetRealizedContainers().Count());

                foreach (var offset in new[] { 0, 5 * Tokens.EntryPitch, 100000 })
                {
                    ScrollTo(list, offset);
                    ScrollTo(other, offset);

                    Assert.Equal(other.Bounds.Size, list.Bounds.Size);
                    Assert.Equal(ScrollOf(other).Extent.Height, ScrollOf(list).Extent.Height, 3);
                    Assert.Equal(ScrollOf(other).Offset.Y, ScrollOf(list).Offset.Y, 3);
                    Assert.Equal(PlacesOf(other), PlacesOf(list));
                }

                foreach (var window in windows)
                    window.Close();
            }
        }
    }

    private static List<(int Index, double Top, double Height)> PlacesOf(ListBoxCMiX list) =>
        EntriesInView(list).Select(entry => (entry.Index, Math.Round(entry.Place.Top, 2), Math.Round(entry.Place.Height, 2))).ToList();

    // A gap of 2 is 2.5 pixels at 125 %. A list that builds every entry has gaps of 2 and of 3 pixels, this list has 2 pixels in each gap.
    [AvaloniaFact]
    public void Show_AtADisplayScaleWithHalfPixels_HasEqualGapsAndWholeEntries()
    {
        const double scale = 1.25;
        foreach (var shownCount in new[] { Tokens.ListVisibleItems, 10 })
        {
            var list = ListOf(30, shownCount);
            var other = ListWithEveryEntry(30, shownCount);
            TestWindow.ShowAtScale(list, scale, 400, 800);
            TestWindow.ShowAtScale(other, scale, 400, 800);
            var entries = EntriesInView(list);

            Assert.Equal(other.Bounds.Size, list.Bounds.Size);
            Assert.All(entries.Zip(entries.Skip(1)), pair => Assert.Equal(2 / scale, pair.Second.Place.Top - pair.First.Place.Bottom, 3));
            Assert.True(entries[shownCount - 1].Place.Bottom <= PlaceIn(list, ScrollOf(list)).Bottom);
        }
    }

    // The keys.

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Select(ListBoxCMiX list, int index)
    {
        list.SelectedIndex = index;
        list.ContainerFromIndex(index)!.Focus();
        Dispatcher.UIThread.RunJobs();
    }

    // The entry is whole in the list and in the area around it, it has the keyboard, and the entries around it are at their places.
    private static void AssertSelectedEntryShows(ListBoxCMiX list, Control area, int index)
    {
        Assert.Equal(index, list.SelectedIndex);
        var entry = list.ContainerFromIndex(index)!;
        Assert.True(entry.IsKeyboardFocusWithin);
        foreach (var view in new[] { ScrollOf(list), area })
        {
            var place = PlaceIn(view, entry);
            Assert.True(place.Top >= 0 && place.Bottom <= view.Bounds.Height, $"The entry {index} at {place} is not in {view.Bounds.Size}.");
        }

        Assert.All(EntriesInView(list),
            shown => Assert.Equal(PlaceIn(list, entry).Top + (shown.Index - index) * Tokens.EntryPitch, shown.Place.Top, 3));
        Assert.Equal(30 * Tokens.EntryPitch - Tokens.SpacingItem, ScrollOf(list).Extent.Height, 3);
    }

    // The area shows the whole list, or only its lower part.
    private static (ListBoxCMiX List, ScrollViewer Area, Window Window) ShowInAnArea(double height, double offset)
    {
        var list = ListOf(30, Tokens.ListVisibleItems);
        var area = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 100 }, list, new Border { Height = 600 } } } };
        var window = TestWindow.Show(area, 400, height);
        area.Offset = new Vector(0, offset);
        Dispatcher.UIThread.RunJobs();
        return (list, area, window);
    }

    [AvaloniaTheory]
    [InlineData(800, 0)]
    [InlineData(200, 150)]
    public void KeyDown_ThirtyTimes_KeepsTheSelectedEntryInView(double height, double offset)
    {
        var (list, area, window) = ShowInAnArea(height, offset);
        Select(list, 3);

        for (var round = 0; round < 2; round++)
        {
            for (var press = 1; press <= 30; press++)
            {
                Press(window, PhysicalKey.ArrowDown);
                AssertSelectedEntryShows(list, area, Math.Min(29, (round == 0 ? 3 : 0) + press));
            }

            for (var press = 1; press <= 30; press++)
            {
                Press(window, PhysicalKey.ArrowUp);
                AssertSelectedEntryShows(list, area, Math.Max(0, 29 - press));
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(800, 0)]
    [InlineData(200, 150)]
    public void KeyEnd_ALongList_ShowsTheLastEntry(double height, double offset)
    {
        var (list, area, window) = ShowInAnArea(height, offset);
        Select(list, 3);

        for (var round = 0; round < 2; round++)
        {
            Press(window, PhysicalKey.End);
            AssertSelectedEntryShows(list, area, 29);
            Press(window, PhysicalKey.Home);
            AssertSelectedEntryShows(list, area, 0);
        }
    }

    // The page keys scroll by one view and keep the selection. The selected entry is then out of view, and the next arrow starts from it.
    [AvaloniaFact]
    public void KeyPageDown_ALongList_ScrollsAndKeepsTheSelection()
    {
        var (list, area, window) = ShowInAnArea(800, 0);
        Select(list, 1);
        var page = ScrollOf(list).Viewport.Height;

        for (var round = 0; round < 2; round++)
        {
            Press(window, PhysicalKey.PageDown);
            Press(window, PhysicalKey.PageDown);
            Assert.Equal(2 * page, ScrollOf(list).Offset.Y);
            Assert.Equal(1, list.SelectedIndex);
            Press(window, PhysicalKey.PageUp);
            Assert.Equal(page, ScrollOf(list).Offset.Y);

            Press(window, PhysicalKey.ArrowDown);
            AssertSelectedEntryShows(list, area, 2);
            Press(window, PhysicalKey.ArrowUp);
            AssertSelectedEntryShows(list, area, 1);
            ScrollTo(list, 0);
        }
    }
}
