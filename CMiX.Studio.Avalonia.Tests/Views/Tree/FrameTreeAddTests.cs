// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.ColorMath;
using CMiX.UI.KeyHints;
using CMiX.UI.Language;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Image = CMiX.Core.Texturing.Sources.Image;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// The line of the Add menu in the tree. The rows of the project: Front, a group with Image, Displace and Planet (a scene), Last.
public class FrameTreeAddTests : IDisposable
{
    private readonly TestWindows windows = new();
    private TreeMainScreen screen = null!;

    public void Dispose()
    {
        screen?.View.MenuAddPanel.Close();
        windows.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    private PanelTreeEntries Entries => screen.View.Entries;
    private FrameTreeAdd Line => Entries.Surfaces.AddLine;
    private PanelAdd Menu => screen.View.MenuAddPanel;

    private void Show()
    {
        KeyHintPointer.Start();
        screen = TreeMainScreen.Show(windows, 0, Fill, PanelChoice.Tree);
        Settle(screen.Window);
    }

    private static void Fill(Composition group)
    {
        group.Name.Value = "Group";
        Add<Image>(group.LayerManager, "Image");
        Add<BubbleNoise>(Add<Displace>(group.LayerManager, "Displace").MapSelector, "Map texture");
        Add<Displace>(group.LayerManager, "Empty Displace");
        var planet = Add<Layer>(group.LayerManager, "Planet");
        Add<BubbleNoise>(Add<Displace>(planet.TextureModifierManager, "Own Displace").MapSelector, "Own Map");
        Add<Blur>(planet.TextureModifierManager, "Own Blur");
        Add<Entity>(planet.ModelEntityManager, "Sphere");
        Add<Entity>(planet.ModelEntityManager, "Last entity");
        Add<Layer>(group.LayerManager, "Last");
    }

    private static T Add<T>(PrefabManager list, string name) where T : IPrefab
    {
        list.AddItem(typeof(T));
        var item = (T)list.ManagerData.Items[^1];
        item.Name.Value = name;
        return item;
    }

    private TreeNode Row(string name) => TreeWalk.FindNode(screen.Tree.Roots, row => row.Header == name)!;

    private void OpenAt(string? row)
    {
        screen.Tree.SelectedNode = row is null ? null : Row(row);
        Settle(screen.Window);
        var view = screen.View;
        screen.Window.MouseMove(view.TranslatePoint(new Point(view.Bounds.Width / 2, view.Bounds.Height / 2), screen.Window)!.Value);
        screen.Window.KeyPressQwerty(PhysicalKey.ShiftLeft, RawInputModifiers.Shift);
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        RaiseShift(InputElement.KeyUpEvent);
        Assert.True(Menu.IsOpen);
    }

    private void RaiseShift(global::Avalonia.Interactivity.RoutedEvent key)
    {
        screen.Window.RaiseEvent(new KeyEventArgs { RoutedEvent = key, Key = Key.LeftShift, Source = screen.Window });
        Settle(screen.Window);
    }

    private void Type(string text)
    {
        Menu.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search").Text = text;
        Settle(screen.Window);
    }

    private void Enter(RawInputModifiers modifiers)
    {
        screen.Window.Press(PhysicalKey.Enter, modifiers);
        Settle(screen.Window);
    }

    private double TopOf(string row) => BoxTopOf(Row(row));

    private double BoxTopOf(TreeNode row) => Entries.EntryOf(row)!.Bounds.Y + Entries.EntryGap / 2;

    private double BottomOf(string row) => TopOf(row) + Entries.EntryHeight;

    // The line is in the gap over the top of a row, one pixel high, from the indent to the right edge.
    private void AssertLine(double below, int depth)
    {
        Assert.True(Line.IsVisible);
        Assert.Equal(new Rect(depth * 20, below - 2, Entries.Bounds.Width - depth * 20, 1), Line.Bounds);
    }

    private static Color KindOf(string key)
    {
        var color = (Color)Application.Current!.FindResource(key)!;
        return Color.FromArgb(179, color.R, color.G, color.B);
    }

    private void AssertColor(string key) => Assert.Equal(KindOf(key), ((ISolidColorBrush)Line.Background!).Color);

    [AvaloniaFact]
    public void Show_AFilterOnATextureOfAStack_IsAboveTheTexture()
    {
        Show();
        var before = TopOf("Displace");
        OpenAt("Image");
        Type("blur");

        AssertLine(TopOf("Image"), 1);
        AssertColor("CategoryFilter");
        Assert.Null(Line.Role);
        Assert.Equal(before, TopOf("Displace"));
    }

    [AvaloniaFact]
    public void Show_BelowAnOpenRow_IsUnderTheLastRowInsideIt()
    {
        Show();
        OpenAt("Own Displace");
        Type("mosaic");

        AssertLine(BottomOf("Own Map") + 2, 2);
        AssertColor("CategoryFilter");
    }

    [AvaloniaFact]
    public void Show_InsideAGroup_IsAboveItsFirstRow()
    {
        Show();
        OpenAt("Group");
        Type("group");

        AssertLine(TopOf("Image"), 1);
        AssertColor("CategoryComposable1");
    }

    [AvaloniaFact]
    public void Shift_OnASceneWithAnEntity_ShowsTheNewSceneAboveTheScene()
    {
        Show();
        OpenAt("Planet");
        Type("text");
        AssertLine(BottomOf("Last entity") + 2, 2);
        AssertColor("CategoryEntity");

        RaiseShift(InputElement.KeyDownEvent);
        AssertLine(TopOf("Planet"), 1);
        AssertColor("CategoryComposable1");

        RaiseShift(InputElement.KeyUpEvent);
        AssertLine(BottomOf("Last entity") + 2, 2);
        AssertColor("CategoryEntity");
    }

    // The new row takes the place of the line, also in an empty list between two other lists.
    [AvaloniaTheory]
    [InlineData("Image", "blur")]
    [InlineData("Displace", "mosaic")]
    [InlineData("Group", "scene")]
    [InlineData("Planet", "camera")]
    [InlineData("Planet", "light")]
    [InlineData("Planet", "mosaic")]
    [InlineData("Planet", "scene")]
    [InlineData("Own Displace", "mosaic")]
    [InlineData("Own Blur", "mosaic")]
    [InlineData("Sphere", "grid modifier")]
    [InlineData("Sphere", "bubble noise")]
    [InlineData("Empty Displace", "bubble noise")]
    [InlineData("Last", "entity")]
    [InlineData("Last", "blur")]
    [InlineData(null, "group")]
    public void Show_BeforeAPick_IsWhereTheNewRowComes(string? selected, string text)
    {
        Show();
        screen.View.ViewSettings!.ShowsModifiers = true;
        foreach (var isShift in new[] { false, true })
        {
            OpenAt(selected);
            Type(text);
            if (isShift)
                RaiseShift(InputElement.KeyDownEvent);
            var line = Line.Bounds;
            Assert.True(Line.IsVisible);
            var rowsBefore = All(screen.Tree.Roots).ToHashSet();

            Enter(isShift ? RawInputModifiers.Shift : RawInputModifiers.None);

            Assert.False(Line.IsVisible);
            var added = All(screen.Tree.Roots).First(row => !rowsBefore.Contains(row));
            Assert.Equal(BoxTopOf(added) - 2, line.Y);
            Assert.Equal(Entries.ShownPlaceOf(added)!.Indent, line.X);
        }
    }

    // A label is centered on the line, 8 from the right edge.
    [AvaloniaFact]
    public void Show_AnInputOfAFilter_HasALabelWithTheRole()
    {
        Show();
        OpenAt("Empty Displace");
        Type("bubble noise");

        AssertLine(BottomOf("Empty Displace") + 2, 2);
        AssertColor("CategoryTexture");
        Assert.Equal("Map", Line.Role);
        Assert.Equal(Line.Bounds.Width - 8, Line.Label.Bounds.Right);
        Assert.Equal(0.5, Line.Label.Bounds.Center.Y, 1.0);
        Assert.True(Line.Label.Bounds.Width > 20);
    }

    [AvaloniaFact]
    public void Show_AnInputInChinese_HasTheTranslatedRole()
    {
        Show();

        LanguageScope.Run(new Dictionary<string, string> { ["Map"] = "贴图" }, () =>
        {
            OpenAt("Empty Displace");
            Type("bubble noise");
            Assert.Equal("贴图", Line.Role);
        });
    }

    [AvaloniaFact]
    public void Label_OnEveryKind_KeepsTheTextReadable()
    {
        var text = ((ISolidColorBrush)Application.Current!.FindResource("ActiveForegroundBrush")!).Color;
        var palette = CategoryPalette.FromApplication();

        foreach (var category in Enum.GetValues<TreeCategory>())
            Assert.True(ColorMix.Contrast(text, palette.For(category, 0, 0).FillHover) >= 4.5, category.ToString());
    }

    [AvaloniaFact]
    public void Show_AClosedOwner_IsUnderItsRowOneStepIn()
    {
        Show();
        Row("Planet").IsExpanded = false;
        OpenAt("Planet");
        Type("camera");

        AssertLine(BottomOf("Planet") + 2, 2);
        AssertColor("CategoryCamera");
    }

    // A search keeps Planet for its entity. The filters have no match, so their list is hidden.
    [AvaloniaFact]
    public void Show_AListThatTheSearchHides_IsUnderTheOwner()
    {
        Show();
        screen.Tree.SearchText = "Sphere";
        Settle(screen.Window);
        OpenAt("Planet");
        Type("mosaic");

        AssertLine(BottomOf("Planet") + 2, 2);
    }

    [AvaloniaFact]
    public void Show_AListThatAToggleHides_IsUnderTheOwner()
    {
        Show();
        screen.View.ViewSettings!.ShowsFilters = false;
        Settle(screen.Window);
        OpenAt("Planet");
        Type("mosaic");

        AssertLine(BottomOf("Planet") + 2, 2);
    }

    // The owner is the filter that the toggle hides. Its group is the nearest shown parent.
    [AvaloniaFact]
    public void Show_AnOwnerThatAToggleHides_IsUnderItsNearestShownParent()
    {
        Show();
        OpenAt("Empty Displace");
        screen.View.ViewSettings!.ShowsFilters = false;
        Settle(screen.Window);
        Type("bubble noise");
        Assert.Null(Entries.ShownPlaceOf(Row("Empty Displace")));
        Assert.Equal("Map", Line.Role);

        AssertLine(BottomOf("Group") + 2, 1);
    }

    [AvaloniaFact]
    public void Show_AnEmptyProject_IsAtTheTopOfTheEntries()
    {
        Show();
        screen.ViewModel.Project.CompositionManager.ClearItems();
        Settle(screen.Window);
        OpenAt(null);

        AssertLine(0, 0);
    }

    [AvaloniaFact]
    public void Show_AnExistingEntry_WaitsForItsList()
    {
        Show();
        OpenAt("Last");
        Type("existing entity");
        Assert.False(Line.IsVisible);

        Enter(RawInputModifiers.None);
        Assert.Equal("Existing Entity", Menu.List.OpenedItem!.Text);
        AssertLine(BottomOf("Last") + 2, 2);
        AssertColor("CategoryEntity");
    }

    [AvaloniaFact]
    public void Show_NoMatchThenAMatchThenTheClose_HidesAndShowsTheLine()
    {
        Show();
        OpenAt("Planet");
        Type("zzzz");
        Assert.False(Line.IsVisible);

        Type("camera");
        Assert.True(Line.IsVisible);

        Menu.Close();
        Settle(screen.Window);
        Assert.False(Line.IsVisible);

        Entries.InvalidateMeasure();
        screen.Tree.SelectedNode = Row("Image");
        Settle(screen.Window);
        Assert.False(Line.IsVisible);
    }

    [AvaloniaFact]
    public void Show_TheMenuOfThePlus_ShowsTheLine()
    {
        Show();
        screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        screen.Tree.SelectedNode = Row("Planet");
        Settle(screen.Window);
        screen.Window.Click(screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton"));
        Settle(screen.Window);

        Assert.True(Menu.IsOpen);
        Assert.True(Line.IsVisible);
    }

    // The second add goes above the first one. The line is there at once, before the next layout pass.
    [AvaloniaFact]
    public void Pick_WithControl_ShowsTheNextPlaceFromTheNewRow()
    {
        Show();
        OpenAt("Own Displace");
        Type("mosaic");
        var first = Line.Bounds;

        Enter(RawInputModifiers.Control);
        Type("mosaic");

        var added = screen.Tree.SelectedNode!;
        Assert.IsType<Mosaic>(added.Item);
        Assert.Equal(first.Y + Entries.Sizes.Pitch, Line.Bounds.Y);
        AssertLine(BoxTopOf(added) + Entries.Sizes.Pitch, 2);
    }

    [AvaloniaFact]
    public void Rebuild_AfterAPeerAddsARowAbove_MovesTheLine()
    {
        Show();
        OpenAt("Planet");
        Type("camera");
        var before = Line.Bounds;

        for (var time = 1; time <= 2; time++)
        {
            using (screen.Provider.GetRequiredService<ChangeOrigins>().Enter(ChangeOrigin.Peer))
                screen.Composition.LayerManager.AddItemAt(typeof(Blur), 0, _ => { });
            Settle(screen.Window);
            Assert.Equal(before.Translate(new Vector(0, time * Entries.Sizes.Pitch)), Line.Bounds);
        }
    }

    // A place index counts the rows of the list, so a new filter of a peer moves a place at the end of the list.
    [AvaloniaFact]
    public void Rebuild_AfterAPeerAddsToTheList_KeepsTheLineAtItsEnd()
    {
        Show();
        OpenAt("Planet");
        Type("mosaic");

        var filters = ((Layer)Row("Planet").Item!).TextureModifierManager;
        using (screen.Provider.GetRequiredService<ChangeOrigins>().Enter(ChangeOrigin.Peer))
            Add<Blur>(filters, "Of the peer");
        Settle(screen.Window);

        AssertLine(BottomOf("Of the peer") + 2, 2);
    }

    [AvaloniaFact]
    public void Drop_WhileTheMenuIsOpen_ShowsTheOutlineAndNoLine()
    {
        Show();
        OpenAt("Planet");
        Type("camera");

        Entries.Surfaces.MarkDropTarget(Row("Last"));
        Assert.True(Entries.Surfaces.Outline.IsVisible);
        Assert.False(Line.IsVisible);

        Entries.Surfaces.MarkDropTarget(null);
        Assert.False(Entries.Surfaces.Outline.IsVisible);
        Assert.True(Line.IsVisible);
    }

    [AvaloniaFact]
    public void Line_UnderThePointer_TakesNoInput()
    {
        Show();
        OpenAt("Empty Displace");
        Type("bubble noise");

        Assert.False(Line.IsHitTestVisible);
        Assert.Equal(TreeLayers.DropOutline, Line.ZIndex);
    }

    private double OffsetY => screen.View.Scroller.Offset.Y;

    private void AssertLineInView()
    {
        var top = Entries.Bounds.Y + Line.Bounds.Y - OffsetY;
        Assert.InRange(top, -0.01, screen.View.Scroller.Viewport.Height - 1 + 0.01);
    }

    private void AddManyScenes()
    {
        for (var i = 0; i < 60; i++)
            Add<Layer>(screen.Composition.LayerManager, "Scene " + i);
        Settle(screen.Window);
    }

    // The target at the end of a long group: its other place is next to it, and a new group goes to the top of the group row.
    [AvaloniaFact]
    public void Highlight_APlaceOutOfView_ScrollsTheSmallestDistance()
    {
        Show();
        AddManyScenes();
        OpenAt("Scene 59");
        Type("camera");
        var bottom = OffsetY;
        Assert.True(bottom > 0);
        AssertLineInView();
        var place = Menu.Card.TranslatePoint(default, screen.Window);

        Type("group");
        AssertLineInView();
        Assert.Equal(bottom, OffsetY);

        RaiseShift(InputElement.KeyDownEvent);
        AssertLineInView();
        Assert.Equal(Entries.Bounds.Y + Line.Bounds.Y, OffsetY);
        Assert.Equal(place, Menu.Card.TranslatePoint(default, screen.Window));
        Assert.True(Menu.IsOpen);

        RaiseShift(InputElement.KeyUpEvent);
        AssertLineInView();
        Assert.Equal(Entries.Bounds.Y + Line.Bounds.Bottom - screen.View.Scroller.Viewport.Height, OffsetY);
    }

    [AvaloniaFact]
    public void Open_FromThePlusWithTheTargetOutOfView_ScrollsToTheTarget()
    {
        Show();
        AddManyScenes();
        screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        screen.Tree.SelectedNode = Row("Scene 59");
        Settle(screen.Window);
        screen.View.Scroller.Offset = default;
        Settle(screen.Window);

        screen.Window.Click(screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton"));
        Settle(screen.Window);

        var top = Entries.Bounds.Y + TopOf("Scene 59") - OffsetY;
        Assert.InRange(top, 0, screen.View.Scroller.Viewport.Height - Entries.EntryHeight);
    }

    [AvaloniaFact]
    public void Highlight_ManyTimes_MakesNoRebuild()
    {
        Show();
        AddManyScenes();
        OpenAt("Scene 59");
        var layout = Entries.Layout;

        for (var i = 0; i < 10; i++)
            screen.Window.Press(PhysicalKey.ArrowDown);
        Type("bl");
        Type("blur");

        Assert.Same(layout, Entries.Layout);
        Assert.True(Line.IsVisible);
    }

    // The view goes out of the window while a scroll to the line waits.
    [AvaloniaFact]
    public void Highlight_AfterTheViewWasDetachedAndAttached_ScrollsToTheLine()
    {
        Show();
        AddManyScenes();
        OpenAt("Scene 59");
        Menu.List.SearchText = "camera";
        var view = screen.View;
        var parent = (ContentPresenter)view.GetVisualParent()!;
        parent.Content = null;
        Settle(screen.Window);
        parent.Content = view;
        Settle(screen.Window);
        Menu.Close();
        Settle(screen.Window);

        OpenAt("Scene 59");
        Type("group");
        RaiseShift(InputElement.KeyDownEvent);

        AssertLineInView();
    }
}
