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
        var recentAdds = new RecentAddsState(new StudioSettingsFile(temp.File(StudioSettings.FileName, "{}")));
        setup.Window.SetValue(PanelAdd.RecentAddsProperty, recentAdds);
        return recentAdds;
    }

    // A modifier never goes to a parent, so the panel of a scene leaves it out.
    private static Type AModifierThatASceneCannotTake =>
        AddableTypes.AllModifiers().Except(AddableTypes.ForOwner(typeof(Layer))).First();

    private static PickerGroup? RecentOf(Shown setup) =>
        setup.Panel.List.Groups!.SingleOrDefault(group => group.Header == PanelAdd.RecentHeader);

    // At the middle of the anchor, as Shift+A opens it. The search field goes on the point.
    private static void OpenUnderCursor(Shown setup, string? title = null, TreeNode? node = null)
    {
        var middle = setup.Anchor.TranslatePoint(new Point(40, 12), setup.Window)!.Value;
        setup.Panel.Open(PopupPlace.UnderCursor, PopupAnchor.Point(middle, null, setup.Anchor), setup.Scene.Tree.GetAddGroups(node ?? setup.Scene.LayerNode), new PanelAddOptions(title));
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

    private static PickerGroup GroupOf(Shown setup, string header) =>
        setup.Panel.List.Groups!.Single(group => group.Header == header);

    private static string[] TopHeadersOf(Shown setup) =>
        setup.Panel.List.Groups!.Where(group => !group.IsSub).Select(group => group.Header).ToArray();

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
    public void Open_ALayerNode_ShowsItsContentUnderTheContentHeader()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        Assert.True(setup.Panel.IsOpen);
        Assert.Equal(["Entity", "Fullscreen Quad", "Text", "Camera", "Light"], GroupOf(setup, "Content").Items.Select(item => item.Text));
    }

    [AvaloniaFact]
    public void Open_ALayer_ShowsTheFilterCategoriesAsSubHeaders()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var groups = setup.Panel.List.Groups!.ToList();
        var filter = groups.IndexOf(GroupOf(setup, "Filter"));
        var subs = groups.Skip(filter + 1).TakeWhile(group => group.IsSub).ToList();
        Assert.Empty(groups[filter].Items);
        Assert.Equal(Enum.GetNames<FilterCategory>(), subs.Select(group => group.Header));
        Assert.All(subs, group => Assert.Equal(TreeCategory.Filter, group.Kind));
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
    public void Open_AtTheRoot_ShowsOnlyTheGroupsItCanTake()
    {
        var setup = Show();

        OpenUnderCursor(setup, node: setup.Scene.NodeA.Parent);

        Assert.Equal(["Composable", "Content", "Texture", "Filter"], TopHeadersOf(setup));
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

        setup.Panel.Open(PopupPlace.UnderCursor, PopupAnchor.Point(new Point(80, 112), null, setup.Anchor), [], new PanelAddOptions(null));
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
        var filters = list.Groups!.Where(group => group.Kind is TreeCategory.Filter).SelectMany(group => group.Items).Select(list.EntryOf).ToHashSet();
        var icons = list.EntryVisuals.Where(filters.Contains)
            .Select(entry => ((Panel)((ContentControl)entry).Content!).Children.OfType<CMiX.UI.Controls.Parts.AppIcon>().Single())
            .ToArray();

        Assert.NotEmpty(icons);
        Assert.All(icons, icon => Assert.Equal(KindSelectedColorOf(TreeCategory.Filter), ((ISolidColorBrush)icon.Foreground!).Color));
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

    // The filters of a category show under its sub header, with the path of the category and the label of their type.
    [AvaloniaFact]
    public void Open_FromShiftA_ShowsTheColorFiltersUnderTheirSubHeader()
    {
        var setup = Show();

        OpenUnderCursor(setup);

        var colorFilters = AddableTypes.ForInterface(typeof(ITextureFilter))
            .Where(type => FilterCategoryAttribute.Of(type) == FilterCategory.Color)
            .Select(AddableTypes.LabelOf);
        var color = GroupOf(setup, "Color");
        Assert.True(color.IsSub);
        Assert.Equal(colorFilters, color.Items.Select(item => item.Text));
        Assert.All(color.Items, item => Assert.Equal("Filter Color", item.Path));
        Assert.All(color.Items, item => Assert.Equal("Filter", item.TypeLabel));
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
    public void Open_AfterAPickOfBlur_ShowsBlurInRecentFirst()
    {
        var setup = Show();
        HistoryOn(setup);
        var blur = AddableTypes.LabelOf(typeof(Blur));
        OpenUnderCursor(setup);
        setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, blur));
        Dispatcher.UIThread.RunJobs();

        OpenUnderCursor(setup);

        var recent = setup.Panel.List.Groups!.First();
        Assert.Equal(PanelAdd.RecentHeader, recent.Header);
        Assert.Equal([blur], recent.Items.Select(item => item.Text));
        Assert.Equal([PanelAdd.RecentHeader, blur], setup.Panel.List.VisibleTexts.Take(2));
        var starts = TextStartsOf(setup);
        Assert.All(starts, start => Assert.Equal(starts[0], start, 0.5));
    }

    [AvaloniaFact]
    public void Open_ARecentAddTheTargetCannotTake_LeavesItOut()
    {
        var setup = Show();
        var recentAdds = HistoryOn(setup);
        recentAdds.Remember(TreeAddIds.ForType(typeof(Blur)));
        recentAdds.Remember(TreeAddIds.ForType(AModifierThatASceneCannotTake));

        OpenUnderCursor(setup);

        Assert.Equal([AddableTypes.LabelOf(typeof(Blur))], RecentOf(setup)!.Items.Select(item => item.Text));
    }

    [AvaloniaFact]
    public void Open_NoRecentAddFits_ShowsNoRecentGroup()
    {
        var setup = Show();
        var recentAdds = HistoryOn(setup);
        recentAdds.Remember(TreeAddIds.ForType(AModifierThatASceneCannotTake));

        OpenUnderCursor(setup);

        Assert.Null(RecentOf(setup));
        Assert.DoesNotContain(PanelAdd.RecentHeader, setup.Panel.List.VisibleTexts);
    }

    [AvaloniaFact]
    public void Type_ARecentAdd_ShowsItOnceAtTheTop()
    {
        var setup = Show();
        var recentAdds = HistoryOn(setup);
        var blur = AddableTypes.LabelOf(typeof(Blur));
        recentAdds.Remember(TreeAddIds.ForType(typeof(Blur)));
        OpenUnderCursor(setup);

        SearchBoxOf(setup).Text = blur;
        Dispatcher.UIThread.RunJobs();

        var texts = setup.Panel.List.VisibleTexts;
        Assert.Equal(blur, texts[0]);
        Assert.Single(texts, text => text == blur);
    }

    // An open panel keeps its words. The next opening has the words of the new language.
    [AvaloniaFact]
    public void Open_AfterAChangeOfLanguage_HasTheNewWords()
    {
        var setup = Show();
        HistoryOn(setup).Remember(TreeAddIds.ForType(typeof(Blur)));
        OpenUnderCursor(setup);

        LanguageScope.RunInChinese(() =>
        {
            Assert.Equal(["Recent", "Blur"], setup.Panel.List.VisibleTexts.Take(2));

            OpenUnderCursor(setup);

            Assert.Equal(["最近", "模糊"], setup.Panel.List.VisibleTexts.Take(2));
            Assert.Equal(["最近", "可合成项", "内容", "纹理", "滤镜", "修改器"], TopHeadersOf(setup));
        });
    }

    // The ids of the entries that a search shows, in order.
    private static string[] FoundIds(Shown setup, string text)
    {
        OpenUnderCursor(setup);
        SearchBoxOf(setup).Text = text;
        Dispatcher.UIThread.RunJobs();

        var list = setup.Panel.List;
        var ids = list.Groups!.SelectMany(group => group.Items).ToDictionary(item => list.EntryOf(item)!, item => ((TreeAdd)item.Value!).Id);
        return list.EntryVisuals.Select(entry => ids[entry]).ToArray();
    }

    [AvaloniaTheory]
    [InlineData("blur")]
    [InlineData("filter blur")]
    [InlineData("step")]
    [InlineData("camera")]
    public void Type_AnEnglishTextInChinese_FindsTheSameEntriesInTheSameOrder(string text)
    {
        var setup = Show();
        var inEnglish = FoundIds(setup, text);

        LanguageScope.RunInChinese(() => Assert.Equal(inEnglish, FoundIds(setup, text)));
    }

    [AvaloniaTheory]
    [InlineData("blur", "blur")]
    [InlineData("模糊", "blur")]
    [InlineData("filter blur", "filter blur")]
    [InlineData("滤镜 模糊", "filter blur")]
    public void Type_TheNameOfBlurInChinese_HasTheFirstMatchOfTheEnglishSearch(string text, string english)
    {
        var setup = Show();
        var first = FoundIds(setup, english)[0];

        LanguageScope.RunInChinese(() =>
        {
            var found = FoundIds(setup, text);
            Assert.Equal(first, found[0]);
            Assert.Contains(TreeAddIds.ForType(typeof(Blur)), found);
        });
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
        cameras.AddItem(typeof(Camera));
        cameras.AddItem(typeof(Camera));
        ((Camera)cameras.ManagerData.Items[0]).Name.Value = "Camera.001";
        ((Camera)cameras.ManagerData.Items[1]).Name.Value = "Sky";

        LanguageScope.RunInChinese(() =>
        {
            FoundIds(setup, text);
            Assert.Equal(found, setup.Panel.List.VisibleTexts[0]);
        });
    }

    [AvaloniaFact]
    public void Pick_TheSecondEntryOfARecentAdd_AddsIt()
    {
        var setup = Show();
        var recentAdds = HistoryOn(setup);
        var blur = AddableTypes.LabelOf(typeof(Blur));
        recentAdds.Remember(TreeAddIds.ForType(typeof(Blur)));
        recentAdds.Remember(TreeAddIds.Camera);
        OpenUnderCursor(setup);
        var list = setup.Panel.List;
        var second = list.EntryVisuals
            .Where((entry, index) => list.VisibleTexts[index] == blur && !entry.Classes.Contains("header"))
            .ElementAt(1);
        second.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        setup.Window.UpdateLayout();

        setup.Window.Click(second);
        Dispatcher.UIThread.RunJobs();

        Assert.IsType<Blur>(Assert.Single(setup.Scene.Layer.TextureModifierManager.ManagerData.Items));
        Assert.Equal(TreeAddIds.ForType(typeof(Blur)), recentAdds.IdsAmong(new HashSet<string> { TreeAddIds.ForType(typeof(Blur)), TreeAddIds.Camera })[0]);
    }

    [AvaloniaFact]
    public void Open_InAWindowWithNoHistory_ShowsNoRecentGroup()
    {
        var setup = Show();
        OpenUnderCursor(setup);
        setup.Window.Click(PanelAddEntries.Reveal(setup.Window, setup.Panel, AddableTypes.LabelOf(typeof(Blur))));
        Dispatcher.UIThread.RunJobs();

        OpenUnderCursor(setup);

        Assert.Null(RecentOf(setup));
    }
}
