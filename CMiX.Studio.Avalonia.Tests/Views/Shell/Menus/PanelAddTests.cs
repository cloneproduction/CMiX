using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Camera = CMiX.Core.Rendering.Cameras.Camera;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// The Add panel: the groups it shows, where its search field is, and what a pick does.
public class PanelAddTests : IDisposable
{
    private sealed record Shown(Window Window, Button Anchor, PanelAdd Panel, Scene Scene);

    private readonly List<Shown> shown = [];

    private readonly TempFolder temp = TempFolder.Create("paneladd");

    // A panel and its window are closed after each test, so one test does not leave a popup open for the next.
    public void Dispose()
    {
        foreach (var setup in shown)
        {
            setup.Panel.Close();
            setup.Window.Close();
        }

        Dispatcher.UIThread.RunJobs();
        temp.Dispose();
    }

    private Shown Show(double left = 40, double top = 100, double width = 900)
    {
        var scene = TreeFixtures.CreateScene([2]);
        var anchor = new Button
        {
            Content = "+", Width = 80, Height = 24,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(left, top, 0, 0),
        };
        var window = new Window { Content = new Panel { Children = { anchor } }, Width = width, Height = 600 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var setup = new Shown(window, anchor, PanelAdd.Of(anchor)!, scene);
        shown.Add(setup);
        return setup;
    }

    // A history of the last adds on a temp file, on the window, as MainWindow has one.
    private RecentAddsState HistoryOn(Shown setup)
    {
        var recentAdds = new RecentAddsState(new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{}")));
        setup.Window.SetValue(PanelAdd.RecentAddsProperty, recentAdds);
        return recentAdds;
    }

    private static PickerGroup? RecentOf(Shown setup) =>
        setup.Panel.List.Groups!.SingleOrDefault(group => group.Header == PanelAdd.RecentHeader);

    // At the middle of the anchor, as Shift+A opens it. The search field goes on the point.
    private static void OpenUnderCursor(Shown setup, string? title = null, TreeNode? node = null)
    {
        var middle = setup.Anchor.TranslatePoint(new Point(40, 12), setup.Window)!.Value;
        setup.Panel.Open(PopupAnchor.Point(middle, null, setup.Anchor), setup.Scene.Tree.Adds.GetAddGroups(node ?? setup.Scene.LayerNode), new PanelAddOptions(title));
        Dispatcher.UIThread.RunJobs();
        setup.Window.UpdateLayout();
    }

    private static Rect BoxOf(Shown setup)
    {
        var box = setup.Panel.Card.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
        return new Rect(box.TranslatePoint(default, setup.Window)!.Value, box.Bounds.Size);
    }

    private static StackPanel TitleRowOf(Shown setup) =>
        setup.Panel.Card.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "PART_Title");

    private static TextBox SearchBoxOf(Shown setup) =>
        setup.Panel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");

    private static Rect SearchOf(Shown setup)
    {
        var search = SearchBoxOf(setup);
        return new Rect(search.TranslatePoint(default, setup.Window)!.Value, search.Bounds.Size);
    }

    private static PickerItem[] ItemsOf(Shown setup) =>
        setup.Panel.List.Groups!.SelectMany(group => group.Items).ToArray();

    private static string[] TextsWithLabel(Shown setup, string label) =>
        ItemsOf(setup).Where(item => item.TypeLabel == label).Select(item => item.Text).ToArray();

    private const int BasicItems = 7;

    // The entries of the adds, in the order of the list. A header is not an add.
    private static Control[] AddEntriesOf(Shown setup)
    {
        var list = setup.Panel.List;
        var adds = list.Groups!.SelectMany(group => group.Items).Select(list.EntryOf).ToHashSet();
        return list.EntryVisuals.Where(adds.Contains).ToArray();
    }

    [AvaloniaFact]
    public void Of_TwoControlsOfOneWindow_GiveTheSamePanel()
    {
        var setup = Show();
        var other = new Button();
        ((Panel)setup.Window.Content!).Children.Add(other);

        Assert.Same(setup.Panel, PanelAdd.Of(other));
    }

    [AvaloniaFact]
    public void Of_TwoWindows_GiveTwoPanels()
    {
        var first = Show();
        var second = Show();

        Assert.NotSame(first.Panel, second.Panel);
    }

    [AvaloniaFact]
    public void Open_AnyNode_OpensEveryGroupEvenALongOne()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var groups = setup.Panel.List.Groups!.ToList();
        Assert.Contains(groups, group => group.Items.Count > 8);
        Assert.All(groups.SelectMany(group => group.Items), item => Assert.True(setup.Panel.List.EntryOf(item)!.IsVisible));
    }

    [AvaloniaFact]
    public void Open_ALayer_ShowsTheBasicItemsThenTheOthersFromAToZ()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        Assert.True(setup.Panel.IsOpen);
        Assert.Equal(
            [
                "Group: Composable", "Scene: Composable", "Entity: Content", "Fullscreen Quad: Content", "Text: Content", "Camera: Content", "Light: Content",
                "Alpha: Modifier", "Anaglyph: Color", "Ascii: Stylize", "Background Subtraction: Color", "Barrel Blur Chroma: Blur"
            ],
            ItemsOf(setup).Take(12).Select(item => $"{item.Text}: {item.TypeLabel}"));
        var others = setup.Panel.List.VisibleTexts.Skip(BasicItems).ToList();
        Assert.Equal(others.Order(StringComparer.InvariantCultureIgnoreCase), others);
    }

    [AvaloniaFact]
    public void Open_ALayer_ShowsNoHeader()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        Assert.DoesNotContain(setup.Panel.List.EntryVisuals, entry => entry.Classes.Contains("header"));
        Assert.Equal(ItemsOf(setup).Select(item => item.Text), setup.Panel.List.VisibleTexts);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_AnyNode_HasNoTwoEntriesWithTheSameNameAndLabel(bool inChinese)
    {
        var setup = Show();
        var scene = setup.Scene.LayerOfA(0);
        scene.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.Entity));
        scene.CameraManager.Edits.AddItem(typeof(Camera));
        scene.LightManager.Edits.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
        Dispatcher.UIThread.RunJobs();

        void Check()
        {
            foreach (var node in setup.Scene.All().ToList())
            {
                OpenUnderCursor(setup, node: node);
                Assert.Empty(ItemsOf(setup).GroupBy(item => (item.Text, item.TypeLabel)).Where(pair => pair.Count() > 1).Select(pair => pair.Key));
            }
        }

        if (inChinese)
            LanguageScope.RunInChinese(Check);
        else
            Check();
    }

    [AvaloniaFact]
    public void Open_TheEntriesOfTheAdds_StartTheirTextAtTheSameX()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var starts = TextStartsOf(setup);
        Assert.All(starts, start => Assert.Equal(starts[0], start, 0.5));

        SearchBoxOf(setup).Text = "Light";
        Dispatcher.UIThread.RunJobs();
        setup.Window.UpdateLayout();

        Assert.NotEmpty(setup.Panel.List.VisibleTexts);
        Assert.All(TextStartsOf(setup), start => Assert.Equal(starts[0], start, 0.5));
    }

    // The left of the name of each entry of an add, in the window. The name is the last text of the entry.
    private static double[] TextStartsOf(Shown setup) =>
        AddEntriesOf(setup)
            .Select(entry => ((Panel)((ContentControl)entry).Content!).Children.OfType<TextBlock>().Last())
            .Select(block => block.TranslatePoint(default, setup.Window)!.Value.X)
            .ToArray();

    // The search field is the widest part of the list, so a row that ends at its right edge takes the full width of the card.
    [AvaloniaFact]
    public void Open_ARowOfTheTopLevel_EndsAtTheRightEdgeOfTheSearchField()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var search = SearchOf(setup);
        Assert.All(setup.Panel.List.EntryVisuals, entry => Assert.Equal(search.Right, entry.TranslatePoint(new Point(entry.Bounds.Width, 0), setup.Window)!.Value.X, 0.5));
    }

    [AvaloniaFact]
    public void Open_AtATargetWhereAnEntryCannotBeAdded_HidesTheEntry()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        Assert.DoesNotContain(setup.Panel.List.Groups!.SelectMany(group => group.Items), item => item.Text == "Layer");
        Assert.DoesNotContain("Layer", setup.Panel.List.VisibleTexts);
    }

    [AvaloniaFact]
    public void Open_AtTheRoot_LeavesOutTheModifiers()
    {
        var setup = Show();

        OpenUnderCursor(setup, node: setup.Scene.NodeA.Parent);

        Assert.Empty(TextsWithLabel(setup, "Modifier"));
        Assert.NotEmpty(TextsWithLabel(setup, "Noise"));
    }

    private static TextBlock NoMatchLineOf(Shown setup) =>
        setup.Panel.List.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "PART_NoMatch");

    private static TreeNode AnImageOf(Shown setup)
    {
        setup.Scene.Project.CompositionManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));
        return setup.Scene.All().Single(node => node.Item is CMiX.Core.Texturing.Sources.Image);
    }

    [AvaloniaTheory]
    [InlineData("orbit", "Orbit: select a camera first")]
    [InlineData("alpha mod", "Alpha: select a group or a scene first")]
    [InlineData("grid mod", "Grid: select an entity or a light first")]
    [InlineData("zzz", "No match")]
    public void Search_ATypeWithNoPlaceOnAnImage_SaysWhatToSelect(string text, string line)
    {
        var setup = Show();

        Assert.Empty(FoundIds(setup, text, AnImageOf(setup)));

        Assert.True(NoMatchLineOf(setup).IsVisible);
        Assert.Equal(line, NoMatchLineOf(setup).Text);
    }

    [AvaloniaFact]
    public void Search_OrbitOnAnImage_SaysToSelectACamera()
    {
        var setup = Show();
        var image = AnImageOf(setup);
        Assert.Empty(FoundIds(setup, "orbit", image));
        Assert.Equal("Orbit: select a camera first", NoMatchLineOf(setup).Text);

        // The line is no entry: the keys do nothing on it.
        foreach (var key in new[] { Key.Down, Key.Up, Key.Enter })
            SearchBoxOf(setup).RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });
        Dispatcher.UIThread.RunJobs();

        Assert.True(setup.Panel.IsOpen);
        Assert.Equal(-1, setup.Panel.List.HighlightedIndex);
        Assert.Empty(setup.Panel.List.EntryVisuals);

        LanguageScope.RunInChinese(() =>
        {
            Assert.Empty(FoundIds(setup, "环绕", image));
            Assert.Equal("环绕：请先选择一个摄像机", NoMatchLineOf(setup).Text);
        });
    }

    // Grid is a texture that an image takes beside it, and a modifier that it does not take.
    [AvaloniaFact]
    public void Search_AMatchBesideATypeWithNoPlace_ShowsNoReason()
    {
        var setup = Show();

        Assert.NotEmpty(FoundIds(setup, "grid", AnImageOf(setup)));

        Assert.False(NoMatchLineOf(setup).IsVisible);
    }

    [AvaloniaFact]
    public void Search_ALongReason_ShowsItWhole()
    {
        var setup = Show();
        FoundIds(setup, "circular spread");
        setup.Window.UpdateLayout();

        var line = NoMatchLineOf(setup);
        Assert.Equal("Circular Spread: select an entity or a light first", line.Text);
        Assert.True(line.Bounds.Width <= setup.Panel.List.Bounds.Width);
        Assert.All(line.TextLayout.TextLines, part => Assert.True(part.Width <= line.Bounds.Width - line.Padding.Left - line.Padding.Right + 0.5));
        Assert.True(line.Bounds.Height >= line.TextLayout.Height);
    }

    [AvaloniaTheory]
    [InlineData("noise", "Bubble Noise", "Fbm")]
    [InlineData("filter", "Blur", "Mosaic")]
    [InlineData("distort", "Lens", "Mirror")]
    public void Type_ALabelACategoryOrAKind_FindsItsEntriesInTheTwoLanguages(string text, params string[] names)
    {
        var setup = Show();
        OpenUnderCursor(setup);
        var ids = ItemsOf(setup).Where(item => names.Contains(item.Text)).Select(item => ((TreeAdd)item.Value!).Id).ToList();

        Assert.Equal(names.Length, ids.Count);
        Assert.Subset(FoundIds(setup, text).ToHashSet(), ids.ToHashSet());
        LanguageScope.RunInChinese(() => Assert.Subset(FoundIds(setup, text).ToHashSet(), ids.ToHashSet()));
    }

    private static CMiX.Core.Entities.Entity AddEntityTo(Layer scene, string name)
    {
        scene.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.Entity));
        var entity = (CMiX.Core.Entities.Entity)scene.ModelEntityManager.ManagerData.SelectedItem!;
        entity.Name.Value = name;
        return entity;
    }

    private static Camera AddCameraTo(Layer scene, string name)
    {
        scene.CameraManager.Edits.AddItem(typeof(Camera));
        var camera = (Camera)scene.CameraManager.ManagerData.SelectedItem!;
        camera.Name.Value = name;
        return camera;
    }

    // The scene Moon holds Rock and Tree. The scene Planet, which gets the add, holds no entity.
    private Shown ShowWithEntitiesOnMoon()
    {
        var setup = Show();
        setup.Scene.LayerOfA(0).Name.Value = "Planet";
        setup.Scene.LayerOfA(1).Name.Value = "Moon";
        AddEntityTo(setup.Scene.LayerOfA(1), "Tree");
        AddEntityTo(setup.Scene.LayerOfA(1), "Rock");
        Dispatcher.UIThread.RunJobs();
        return setup;
    }

    private static void Click(Shown setup, string text)
    {
        var list = setup.Panel.List;
        var entry = list.EntryVisuals[list.VisibleTexts.ToList().IndexOf(text)];
        entry.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        setup.Window.UpdateLayout();
        setup.Window.Click(entry);
        Dispatcher.UIThread.RunJobs();
    }

    // Types the text, then Enter picks its best match.
    private static void TypeAndEnter(Shown setup, string text)
    {
        SearchBoxOf(setup).Text = text;
        Dispatcher.UIThread.RunJobs();
        setup.Window.Press(PhysicalKey.Enter);
    }

    private static string HighlightedTextOf(Shown setup) => setup.Panel.List.VisibleTexts[setup.Panel.List.HighlightedIndex];

    private static string[] LabelsOfTheOpenGroup(Shown setup) =>
        setup.Panel.List.OpenedItem!.Group!.Items.Select(item => $"{item.Text}: {item.TypeLabel}").ToArray();

    [AvaloniaFact]
    public void Open_AScene_ShowsOneEntryForTheExistingItemsOfAKind()
    {
        var setup = ShowWithEntitiesOnMoon();
        AddCameraTo(setup.Scene.LayerOfA(1), "Sky");

        OpenUnderCursor(setup);

        var texts = setup.Panel.List.VisibleTexts;
        Assert.Equal(["Existing Entity", "Existing Camera"], texts.Skip(BasicItems).Take(2));
        Assert.DoesNotContain("Existing Light", texts);
        Assert.DoesNotContain("Rock", texts);
        Assert.DoesNotContain("Sky", texts);
        Assert.Empty(FoundIds(setup, "rock"));
        Assert.Equal([TreeAddIds.ExistingEntity], FoundIds(setup, "existing entity"));
    }

    // The click, Enter and Right open the group. The popup of the menu stays open.
    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData(PhysicalKey.Enter)]
    [InlineData(PhysicalKey.ArrowRight)]
    public void Pick_ExistingEntity_ShowsTheEntitiesInTheSameMenu(PhysicalKey? key)
    {
        var setup = ShowWithEntitiesOnMoon();
        var picks = 0;
        setup.Panel.List.AddHandler(PopupClose.PickedEvent, (_, _) => picks++);
        OpenUnderCursor(setup);

        if (key is { } pressed)
        {
            for (var i = 0; i < BasicItems; i++)
                setup.Window.Press(PhysicalKey.ArrowDown);

            Assert.Equal("Existing Entity", HighlightedTextOf(setup));
            setup.Window.Press(pressed);
        }
        else
        {
            Click(setup, "Existing Entity");
        }

        Assert.True(setup.Panel.IsOpen);
        Assert.Equal(0, picks);
        Assert.Equal(["Rock", "Tree"], setup.Panel.List.VisibleTexts);
        Assert.Equal(["Rock: Moon", "Tree: Moon"], LabelsOfTheOpenGroup(setup));
        Assert.Equal(string.Empty, SearchBoxOf(setup).Text ?? string.Empty);
        Assert.Equal("Existing Entity", SearchBoxOf(setup).Watermark);
        Assert.True(SearchBoxOf(setup).IsFocused);
        if (key is not null)
            Assert.Equal("Rock", HighlightedTextOf(setup));
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.Escape)]
    [InlineData(PhysicalKey.ArrowLeft)]
    [InlineData(PhysicalKey.Backspace)]
    public void Press_AKeyThatGoesBackInTheSubList_ShowsTheFlatListWithItsSearch(PhysicalKey key)
    {
        var setup = ShowWithEntitiesOnMoon();
        OpenUnderCursor(setup);
        TypeAndEnter(setup, "existing");
        Assert.Equal(["Rock", "Tree"], setup.Panel.List.VisibleTexts);

        setup.Window.Press(key);

        Assert.True(setup.Panel.IsOpen);
        Assert.Null(setup.Panel.List.OpenedItem);
        Assert.Equal("existing", SearchBoxOf(setup).Text);
        Assert.Equal("existing".Length, SearchBoxOf(setup).CaretIndex);
        Assert.Equal("Search", SearchBoxOf(setup).Watermark);
        Assert.Equal("Existing Entity", HighlightedTextOf(setup));
    }

    [AvaloniaFact]
    public void Escape_InTheSubList_GoesBackToTheEntry()
    {
        var setup = ShowWithEntitiesOnMoon();
        OpenUnderCursor(setup);
        Click(setup, "Existing Entity");
        SearchBoxOf(setup).Text = "ro";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Rock"], setup.Panel.List.VisibleTexts);

        setup.Window.Press(PhysicalKey.Escape);
        Assert.Equal(["Rock", "Tree"], setup.Panel.List.VisibleTexts);

        setup.Window.Press(PhysicalKey.Escape);
        Assert.True(setup.Panel.IsOpen);
        Assert.Equal("Existing Entity", HighlightedTextOf(setup));
        Assert.True(setup.Panel.List.VisibleTexts.Count > BasicItems);

        setup.Window.Press(PhysicalKey.Escape);
        Assert.False(setup.Panel.IsOpen);
    }

    [AvaloniaFact]
    public void Press_BackspaceAndLeftWithATextInTheSubList_EditTheText()
    {
        var setup = ShowWithEntitiesOnMoon();
        OpenUnderCursor(setup);
        TypeAndEnter(setup, "existing");
        SearchBoxOf(setup).Text = "ro";
        SearchBoxOf(setup).CaretIndex = 2;

        setup.Window.Press(PhysicalKey.ArrowLeft);
        Assert.Equal(1, SearchBoxOf(setup).CaretIndex);

        setup.Window.Press(PhysicalKey.Backspace);
        Assert.Equal("o", SearchBoxOf(setup).Text);
        Assert.NotNull(setup.Panel.List.OpenedItem);
    }

    [AvaloniaFact]
    public void Pick_AnItemOfTheSubList_AddsTheSameItemToTheNearestScene()
    {
        var setup = ShowWithEntitiesOnMoon();
        var planet = setup.Scene.LayerOfA(0).ModelEntityManager.ManagerData.Items;
        var rock = setup.Scene.LayerOfA(1).ModelEntityManager.ManagerData.Items.Single(item => ((CMiX.Core.Entities.Entity)item).Name.Value == "Rock");
        setup.Scene.ClearUndo();
        OpenUnderCursor(setup, node: setup.Scene.LayerNodeOfA(0));
        Click(setup, "Existing Entity");

        Click(setup, "Rock");

        Assert.False(setup.Panel.IsOpen);
        Assert.Same(rock, Assert.Single(planet));
        Assert.Contains(rock, setup.Scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
        Assert.Equal(1, setup.Scene.Undo.StepCount);

        setup.Scene.Undo.Undo();
        Assert.Empty(planet);
        Assert.Contains(rock, setup.Scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void SubList_AnItemOfTheScene_IsNotInTheList()
    {
        var setup = ShowWithEntitiesOnMoon();
        AddEntityTo(setup.Scene.LayerOfA(0), "Cloud");

        OpenUnderCursor(setup, node: setup.Scene.LayerNodeOfA(0));
        TypeAndEnter(setup, "existing");

        Assert.Equal(["Rock", "Tree"], setup.Panel.List.VisibleTexts);
    }

    [AvaloniaFact]
    public void SubList_NothingToAdd_SaysThatTheSceneHoldsThemAll()
    {
        var setup = ShowWithEntitiesOnMoon();
        OpenUnderCursor(setup, node: setup.Scene.LayerNodeOfA(1));
        TypeAndEnter(setup, "existing");

        Assert.Empty(setup.Panel.List.VisibleTexts);
        Assert.True(NoMatchLineOf(setup).IsVisible);
        Assert.Equal("The scene already holds all of them", NoMatchLineOf(setup).Text);

        SearchBoxOf(setup).Text = "zzz";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("No match", NoMatchLineOf(setup).Text);

        setup.Window.Press(PhysicalKey.Escape);
        Assert.Equal("The scene already holds all of them", NoMatchLineOf(setup).Text);

        setup.Window.Press(PhysicalKey.Escape);
        Assert.False(NoMatchLineOf(setup).IsVisible);

        LanguageScope.RunInChinese(() =>
        {
            OpenUnderCursor(setup, node: setup.Scene.LayerNodeOfA(1));
            TypeAndEnter(setup, "existing");
            Assert.Equal("场景已包含所有这些项", NoMatchLineOf(setup).Text);
        });
    }

    [AvaloniaFact]
    public void SubList_TwoItemsWithTheSameNameInTwoScenes_HaveDifferentLabels()
    {
        var setup = ShowWithEntitiesOnMoon();
        setup.Scene.A.LayerManager.Edits.AddItem(typeof(Layer));
        var third = setup.Scene.A.LayerManager.ManagerData.Items.OfType<Layer>().Single(layer => layer.Name.Value is not ("Moon" or "Planet"));
        third.Name.Value = "Comet";
        AddEntityTo(third, "Rock");
        Dispatcher.UIThread.RunJobs();
        var planet = setup.Scene.All().Single(node => node.Item is Layer { Name.Value: "Planet" });

        OpenUnderCursor(setup, node: planet);
        TypeAndEnter(setup, "existing");
        Assert.Equal(["Rock: Comet", "Rock: Moon", "Tree: Moon"], LabelsOfTheOpenGroup(setup));

        SearchBoxOf(setup).Text = "moon";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Rock", "Tree"], setup.Panel.List.VisibleTexts);
    }

    [AvaloniaFact]
    public void Search_ExistingCameraWithNoSceneNear_SaysToSelectAScene()
    {
        var setup = Show();
        Assert.Empty(FoundIds(setup, "existing camera", setup.Scene.CompositionNode));
        Assert.Equal("No match", NoMatchLineOf(setup).Text);

        AddCameraTo(setup.Scene.LayerOfA(1), "Sky");

        Assert.Empty(FoundIds(setup, "existing camera", setup.Scene.CompositionNode));
        Assert.Equal("Existing Camera: select a scene first", NoMatchLineOf(setup).Text);
    }

    [AvaloniaFact]
    public void Open_AgainAfterASubList_StartsWithTheFlatList()
    {
        var setup = ShowWithEntitiesOnMoon();
        OpenUnderCursor(setup);
        TypeAndEnter(setup, "existing");
        setup.Panel.Close();
        Dispatcher.UIThread.RunJobs();

        OpenUnderCursor(setup);

        Assert.Null(setup.Panel.List.OpenedItem);
        Assert.Equal("Group", setup.Panel.List.VisibleTexts[0]);
        Assert.Equal("Search", SearchBoxOf(setup).Watermark);
    }

    [AvaloniaFact]
    public void Open_UnderCursorWithATitle_KeepsTheSearchFieldOnThePointer()
    {
        var setup = Show();

        OpenUnderCursor(setup, "Add to Layer 02");

        Assert.True(TitleRowOf(setup).IsVisible);
        Assert.Equal("Add to Layer 02", setup.Panel.ShownTitle);
        Assert.Equal(112, SearchOf(setup).Center.Y, 0.51);
    }

    [AvaloniaFact]
    public void Open_WithoutATitle_HidesTheTitleLine()
    {
        var setup = Show();

        OpenUnderCursor(setup, "Add to Layer 02");
        OpenUnderCursor(setup);

        Assert.False(TitleRowOf(setup).IsVisible);
        Assert.Equal(112, SearchOf(setup).Center.Y, 0.51);
    }

    [AvaloniaFact]
    public void Open_NoGroups_OpensNothing()
    {
        var setup = Show();

        setup.Panel.Open(PopupAnchor.Point(new Point(80, 112), null, setup.Anchor), [], new PanelAddOptions(null));
        Dispatcher.UIThread.RunJobs();

        Assert.False(setup.Panel.IsOpen);
    }

    [AvaloniaFact]
    public void Open_ForAnotherNode_ShowsTheGroupsOfThatNode()
    {
        var setup = Show();

        OpenUnderCursor(setup);
        OpenUnderCursor(setup, node: setup.Scene.CompositionNode);

        Assert.Contains(setup.Panel.List.Groups!.SelectMany(group => group.Items), item => item.Text == "Scene");
        Assert.True(setup.Panel.IsOpen);
    }

    [AvaloniaFact]
    public void Open_TheAddPanel_ShowsTheIconOfBlurInTheColorOfItsKind()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var blur = PanelAddEntries.Reveal(setup.Window, setup.Panel, AddableTypes.LabelOf(typeof(Blur)));
        var icon = ((Panel)((ContentControl)blur).Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>().Single();

        Assert.Equal(TreeIcons.OfCategory(TreeCategory.Filter), icon.IconKey);
        Assert.Equal(KindSelectedColorOf(TreeCategory.Filter), ((ISolidColorBrush)icon.Foreground!).Color);
    }

    [AvaloniaFact]
    public void Open_TheAddPanel_ShowsEveryFilterIconInTheKindSelectedColorOfFilter()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var list = setup.Panel.List;
        var filters = ItemsOf(setup).Where(item => item.Kind is TreeCategory.Filter).Select(list.EntryOf).ToHashSet();
        var icons = list.EntryVisuals.Where(filters.Contains)
            .Select(entry => ((Panel)((ContentControl)entry).Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>().Single())
            .ToArray();

        Assert.NotEmpty(icons);
        Assert.All(icons, icon => Assert.Equal(KindSelectedColorOf(TreeCategory.Filter), ((ISolidColorBrush)icon.Foreground!).Color));
    }

    // The menu and a row of the tree show the same icon for the same thing.
    [AvaloniaFact]
    public void Open_TheAddPanel_ShowsTheIconOfTheTreeRowOnEveryEntry()
    {
        var setup = Show();
        setup.Scene.LayerOfA(1).ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.TextEntity));

        OpenUnderCursor(setup);

        var icons = ItemsOf(setup).ToDictionary(item => item, item => ((Panel)((ContentControl)setup.Panel.List.EntryOf(item)!).Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>().Single());
        Assert.Equal(["Composition", "LayerScene", "Geometry", "FullscreenQuad", "TextIcon", "Camera", "MeshLight"], ItemsOf(setup).Take(BasicItems).Select(item => icons[item].IconKey));
        Assert.Equal("Geometry", icons[ItemsOf(setup).Single(item => item.Text == "Existing Entity")].IconKey);
        Assert.All(ItemsOf(setup), item => Assert.Equal(KindSelectedColorOf(((TreeAdd)item.Value!).Category!.Value), ((ISolidColorBrush)icons[item].Foreground!).Color));

        TypeAndEnter(setup, "existing");
        Assert.Equal("TextIcon", setup.Panel.List.EntryVisuals.Single().GetVisualDescendants().OfType<CMiX.UI.Controls.Parts.AppIcon>().Single().IconKey);
    }

    private static Color KindSelectedColorOf(TreeCategory category) =>
        ((ISolidColorBrush)new CategoryToneConverter().Convert(category, typeof(IBrush), nameof(ToneRole.KindSelected), System.Globalization.CultureInfo.InvariantCulture)!).Color;

    [AvaloniaFact]
    public void Open_TheAddPanel_ShowsAnIconOnEveryEntry()
    {
        var setup = Show();

        OpenUnderCursor(setup);
        var rows = AddEntriesOf(setup);

        SearchBoxOf(setup).Text = "Light";
        Dispatcher.UIThread.RunJobs();
        var matches = setup.Panel.List.EntryVisuals;

        Assert.NotEmpty(matches);
        Assert.All(rows.Concat(matches), row => Assert.Single(((Panel)((ContentControl)row).Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>()));
    }

    [AvaloniaFact]
    public void Pick_AnEntry_ClosesThePanelThenAddsTheItem()
    {
        var setup = Show();
        OpenUnderCursor(setup);
        var camera = PanelAddEntries.Reveal(setup.Window, setup.Panel, "Camera");

        setup.Window.Click(camera);
        Dispatcher.UIThread.RunJobs();

        Assert.False(setup.Panel.IsOpen);
        Assert.IsType<Camera>(Assert.Single(setup.Scene.Layer.CameraManager.ManagerData.Items));
    }

    // The label of a filter is its category. The search reads the path.
    [AvaloniaFact]
    public void Open_FromShiftA_ShowsTheColorFiltersWithTheLabelColor()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var colorFilters = AddableTypes.ForInterface(typeof(ITextureFilter))
            .Where(type => FilterCategoryAttribute.Of(type) == FilterCategory.Color)
            .Select(AddableTypes.LabelOf);
        var color = ItemsOf(setup).Where(item => item.TypeLabel == "Color").ToList();
        Assert.Equal(colorFilters.Order(), color.Select(item => item.Text).Order());
        Assert.All(color, item => Assert.Equal("Filter Color", item.Path));
    }

    [AvaloniaFact]
    public void Pick_AFilterInItsCategory_ClosesThePanelThenAddsTheFilter()
    {
        var setup = Show();
        OpenUnderCursor(setup);
        var blur = PanelAddEntries.Reveal(setup.Window, setup.Panel, AddableTypes.LabelOf(typeof(Blur)));

        setup.Window.Click(blur);
        Dispatcher.UIThread.RunJobs();

        Assert.False(setup.Panel.IsOpen);
        Assert.IsType<Blur>(Assert.Single(setup.Scene.Layer.TextureModifierManager.ManagerData.Items));
    }

    // The top of an anchor with room above it for the card.
    private const double LowTop = 400;

    private static double MiddleYOf(Shown setup, Control entry) =>
        entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), setup.Window)!.Value.Y;

    [AvaloniaFact]
    public void Open_UnderCursorAfterAPickOfAFilter_PutsTheSearchFieldUnderThePointer()
    {
        var setup = Show(top: LowTop);
        OpenUnderCursor(setup);
        setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, AddableTypes.LabelOf(typeof(Blur))));
        Dispatcher.UIThread.RunJobs();

        OpenUnderCursor(setup);

        var search = setup.Panel.List.SearchField;
        Assert.Same(search, setup.Panel.AnchorEntry);
        Assert.True(MenuAnchor.GetIsAnchor(search));
        Assert.Equal(LowTop + 12, MiddleYOf(setup, SearchBoxOf(setup)), 0.51);
    }

    [AvaloniaFact]
    public void AnchorEntry_BeforeAndAfterAPick_IsTheSearchField()
    {
        var setup = Show();
        OpenUnderCursor(setup);
        var search = setup.Panel.List.SearchField;

        Assert.Same(search, setup.Panel.AnchorEntry);
        Assert.True(MenuAnchor.GetIsAnchor(search));

        setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, "Entity"));
        Dispatcher.UIThread.RunJobs();
        OpenUnderCursor(setup);

        Assert.Same(search, setup.Panel.AnchorEntry);
        Assert.True(MenuAnchor.GetIsAnchor(search));
        Assert.All(setup.Panel.List.EntryVisuals, entry => Assert.False(MenuAnchor.GetIsAnchor(entry)));
    }

    [AvaloniaFact]
    public void Scroll_TheListOfAPopupUnderCursor_KeepsTheCard()
    {
        var setup = Show(top: LowTop);
        setup.Panel.List.VisibleEntries = 3;
        OpenUnderCursor(setup);
        var entry = setup.Panel.List.EntryVisuals[0];
        var scroll = setup.Panel.List.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "PART_Scroll");
        var opened = BoxOf(setup);
        var entryOpened = entry.TranslatePoint(default, setup.Window)!.Value;

        TreeDragMouse.Render(setup.Window);
        setup.Window.MouseWheel(setup.Window.CenterOf(entry), new Vector(0, -1));
        setup.Window.Settle();

        Assert.True(scroll.Offset.Y > 0, "The list scrolls.");
        Assert.True(entry.TranslatePoint(default, setup.Window)!.Value.Y < entryOpened.Y, "The entry moves up.");
        Assert.Equal(opened, BoxOf(setup));
    }

    [AvaloniaFact]
    public void Type_AFilterThatHidesAnEntry_KeepsTheCard()
    {
        var setup = Show(top: LowTop);
        OpenUnderCursor(setup);
        var search = SearchBoxOf(setup);
        var opened = BoxOf(setup).TopLeft;

        setup.Window.Click(search);
        setup.Window.KeyTextInput("i");
        Dispatcher.UIThread.RunJobs();
        setup.Window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("i", search.Text);
        Assert.Contains("Light", setup.Panel.List.VisibleTexts);
        Assert.DoesNotContain("Camera", setup.Panel.List.VisibleTexts);
        Assert.Equal(opened, BoxOf(setup).TopLeft);
    }

    [AvaloniaFact]
    public void Type_AFilterThatMakesTheCardShorter_KeepsTheCard()
    {
        var setup = Show(top: LowTop);
        OpenUnderCursor(setup);
        var search = SearchBoxOf(setup);
        var opened = BoxOf(setup);

        setup.Window.Click(search);
        setup.Window.KeyTextInput("Light");
        Dispatcher.UIThread.RunJobs();
        setup.Window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Light", search.Text);
        Assert.True(BoxOf(setup).Height < opened.Height, "The card is shorter.");
        Assert.Equal(opened.TopLeft, BoxOf(setup).TopLeft);
    }

    [AvaloniaFact]
    public void Press_EscapeInTheSearchField_ClosesThePanelAndAddsNothing()
    {
        var setup = Show();
        OpenUnderCursor(setup);
        var search = SearchBoxOf(setup);

        search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
        Dispatcher.UIThread.RunJobs();

        Assert.False(setup.Panel.IsOpen);
        Assert.Empty(setup.Scene.Layer.CameraManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Close_ThePanel_RaisesClosed()
    {
        var setup = Show();
        var closed = 0;
        setup.Panel.Closed += (_, _) => closed++;
        OpenUnderCursor(setup);

        setup.Panel.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, closed);
        Assert.False(setup.Panel.IsOpen);
    }

    [AvaloniaFact]
    public void Open_WithAHistory_ShowsNoRecentGroup()
    {
        var setup = Show();
        HistoryOn(setup).Remember(TreeAddIds.ForType(typeof(Blur)));

        OpenUnderCursor(setup);

        Assert.Null(RecentOf(setup));
        Assert.Equal("Group", setup.Panel.List.VisibleTexts[0]);
        Assert.Single(setup.Panel.List.VisibleTexts, text => text == AddableTypes.LabelOf(typeof(Blur)));
    }

    [AvaloniaFact]
    public void Pick_AnEntry_IsStillRemembered()
    {
        var setup = Show();
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{}"));
        setup.Window.SetValue(PanelAdd.RecentAddsProperty, new RecentAddsState(file));
        OpenUnderCursor(setup);

        setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, AddableTypes.LabelOf(typeof(Blur))));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([TreeAddIds.ForType(typeof(Blur))], file.Current.Interface!.RecentAdds);
    }

    [AvaloniaFact]
    public void Pick_AnExistingItem_RemembersTheEntryThatOpenedItsList()
    {
        var setup = ShowWithEntitiesOnMoon();
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{}"));
        setup.Window.SetValue(PanelAdd.RecentAddsProperty, new RecentAddsState(file));
        OpenUnderCursor(setup);
        Click(setup, "Existing Entity");

        Click(setup, "Rock");

        Assert.Equal([TreeAddIds.ExistingEntity], file.Current.Interface!.RecentAdds);
    }

    // An open panel keeps its words. The next opening has the words of the new language.
    [AvaloniaFact]
    public void Open_AfterAChangeOfLanguage_HasTheNewWords()
    {
        var setup = Show();
        OpenUnderCursor(setup);

        LanguageScope.RunInChinese(() =>
        {
            Assert.Equal(["Group", "Scene"], setup.Panel.List.VisibleTexts.Take(2));

            OpenUnderCursor(setup);

            Assert.Equal(
                [
                    "组: 可合成项", "场景: 可合成项", "实体: 内容", "全屏四边形: 内容", "文本: 内容", "摄像机: 内容", "灯光: 内容",
                    "白噪波: 噪波", "背景减除: 颜色", "边缘: 风格化", "变换纹理: 扭曲", "变换颜色通道: 颜色"
                ],
                ItemsOf(setup).Take(12).Select(item => $"{item.Text}: {item.TypeLabel}"));
        });
    }

    // The ids of the entries that a search shows, in order.
    private static string[] FoundIds(Shown setup, string text, TreeNode? node = null)
    {
        OpenUnderCursor(setup, node: node);
        SearchBoxOf(setup).Text = text;
        Dispatcher.UIThread.RunJobs();

        var list = setup.Panel.List;
        var ids = list.Groups!.SelectMany(group => group.Items).ToDictionary(item => list.EntryOf(item)!, item => ((TreeAdd)item.Value!).Id);
        return list.EntryVisuals.Select(entry => ids[entry]).ToArray();
    }

    // Two entries with the same rank keep the order of the list, and that order follows the language.
    [AvaloniaTheory]
    [InlineData("blur", "blur")]
    [InlineData("filter blur", "filter blur")]
    [InlineData("滤镜 模糊", "filter blur")]
    [InlineData("camera", "camera")]
    public void Type_ATextInChinese_FindsTheEntriesOfTheEnglishSearch(string text, string english)
    {
        var setup = Show();
        var inEnglish = FoundIds(setup, english);

        Assert.NotEmpty(inEnglish);
        LanguageScope.RunInChinese(() => Assert.Equal(inEnglish.Order(), FoundIds(setup, text).Order()));
    }

    [AvaloniaTheory]
    [InlineData("blur")]
    [InlineData("模糊")]
    public void Type_TheNameOfBlurInChinese_FindsBlurFirst(string text)
    {
        var setup = Show();

        LanguageScope.RunInChinese(() => Assert.Equal(TreeAddIds.ForType(typeof(Blur)), FoundIds(setup, text)[0]));
    }

    // Camera.001 is a default name, Sky is a name that the user typed.
    [AvaloniaTheory]
    [InlineData("camera.001", "摄像机.001")]
    [InlineData("摄像机.001", "摄像机.001")]
    [InlineData("sky", "Sky")]
    public void Type_AnExistingCameraInChinese_FindsItsTwoNames(string text, string found)
    {
        var setup = Show();
        var cameras = setup.Scene.LayerOfA(1).CameraManager;
        cameras.Edits.AddItem(typeof(Camera));
        cameras.Edits.AddItem(typeof(Camera));
        ((Camera)cameras.ManagerData.Items[0]).Name.Value = "Camera.001";
        ((Camera)cameras.ManagerData.Items[1]).Name.Value = "Sky";

        LanguageScope.RunInChinese(() =>
        {
            OpenUnderCursor(setup);
            TypeAndEnter(setup, "existing camera");
            SearchBoxOf(setup).Text = text;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(found, setup.Panel.List.VisibleTexts[0]);
        });
    }
}
