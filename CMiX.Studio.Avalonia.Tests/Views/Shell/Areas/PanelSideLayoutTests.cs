using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Logs;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Themes;
using CMiX.UI.Wheel;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// Each side of the window has an icon ComboBox at its top. A click opens the list of what the side can show, each with its icon
// and its name. The user picks the tree or the tabs or the assets, on either side, or the same on both sides.
public class PanelSideLayoutTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed class Scene
    {
        public MainWindow Window { get; init; } = null!;
        public Main ViewModel { get; init; } = null!;

        public List<PanelSide> Hosts => Window.GetVisualDescendants().OfType<PanelSide>().Where(host => host.Choice != PanelChoice.Tempo).OrderBy(host => host.TranslatePoint(new Point(0, 0), Window)!.Value.X).ToList();
        public PanelSide Left => Hosts[0];
        public PanelSide Right => Hosts[1];
        public PanelChoice LeftChoice => TestServiceProviderFactory.ChoiceAt(ViewModel, PanelSidePosition.Left);
        public PanelChoice RightChoice => TestServiceProviderFactory.ChoiceAt(ViewModel, PanelSidePosition.Right);
        public List<PanelProjectTree> Trees => Window.GetVisualDescendants().OfType<PanelProjectTree>().ToList();
        public List<PanelMainTabs> Tabs => Window.GetVisualDescendants().OfType<PanelMainTabs>().ToList();
        public List<AssetManager> Assets => Window.GetVisualDescendants().OfType<AssetManager>().ToList();
        public List<PanelInspector> Inspectors => Window.GetVisualDescendants().OfType<PanelInspector>().ToList();
        public List<TabSettings> Settings => Window.GetVisualDescendants().OfType<TabSettings>().ToList();

        public static ComboBox PickerOf(PanelSide host) => host.FindControl<ComboBox>("picker")!;
        public static Popup PopupOf(PanelSide host) => PickerOf(host).GetVisualDescendants().OfType<Popup>().Single(popup => popup.Name == "PART_Popup");

        // The entries of the open list, as the user sees them after a click on the picker.
        public static List<ComboBoxItem> EntriesOf(PanelSide host) =>
            PopupOf(host).Child!.GetVisualDescendants().OfType<ComboBoxItem>().ToList();
    }

    private Scene Show()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        return new Scene { Window = window, ViewModel = viewModel };
    }

    // The user opens the list and picks the entry of the choice.
    private static void Pick(Scene screen, bool left, PanelChoice choice)
    {
        var host = left ? screen.Left : screen.Right;
        var picker = Scene.PickerOf(host);
        picker.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
        var entry = Scene.EntriesOf(host).Single(candidate => ReferenceEquals(candidate.DataContext, choice));
        var point = entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), screen.Window)!.Value;
        screen.Window.MouseMove(point);
        screen.Window.MouseDown(point, MouseButton.Left);
        screen.Window.MouseUp(point, MouseButton.Left);
        TestServiceProviderFactory.Pump();
        Assert.False(picker.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Show_ByDefault_PutsTheTreeLeftAndTheInspectorRight()
    {
        var screen = Show();

        Assert.Single(screen.Trees);
        Assert.Single(screen.Inspectors);
        Assert.Empty(screen.Tabs);
        Assert.Same(PanelChoice.Tree, screen.LeftChoice);
        Assert.Same(PanelChoice.Inspector, screen.RightChoice);
        Assert.True(screen.Trees[0].TranslatePoint(new Point(0, 0), screen.Window)!.Value.X < screen.Inspectors[0].TranslatePoint(new Point(0, 0), screen.Window)!.Value.X);
    }

    [AvaloniaFact]
    public void Show_TheIconOfTheButton_HasTheSameSpaceOnThreeSides()
    {
        var screen = Show();

        foreach (var host in screen.Hosts)
        {
            var picker = Scene.PickerOf(host);
            var icon = picker.GetVisualDescendants().OfType<AppIcon>().First(candidate => candidate.IconKey == host.Choice!.IconKey);
            var origin = icon.TranslatePoint(new Point(0, 0), picker)!.Value;

            var left = origin.X;
            var top = origin.Y;
            var bottom = picker.Bounds.Height - (origin.Y + icon.Bounds.Height);
            Assert.True(left > 0);
            Assert.Equal(top, left, 1);
            Assert.Equal(top, bottom, 1);

            var chevron = picker.GetVisualDescendants().OfType<Chevron>().Single();
            var right = picker.Bounds.Width - (chevron.TranslatePoint(new Point(chevron.Bounds.Width, 0), picker)!.Value.X);
            Assert.Equal(left, right, 1);
        }
    }

    [AvaloniaFact]
    public void Show_EachSide_HasAnIconButtonOfTheChoiceAtItsTop()
    {
        var screen = Show();

        foreach (var host in screen.Hosts)
        {
            var picker = Scene.PickerOf(host);
            var controlHeight = Convert.ToDouble(Application.Current!.FindResource("ControlHeightMD"));
            Assert.Equal(controlHeight, picker.Bounds.Height);
            Assert.True(picker.Bounds.Width > controlHeight, "The button has the room for the icon and the chevron.");

            var hostTop = host.TranslatePoint(new Point(0, 0), screen.Window)!.Value.Y;
            var pickerTop = picker.TranslatePoint(new Point(0, 0), screen.Window)!.Value.Y;
            Assert.True(pickerTop - hostTop < 10, "The button is not at the top of the panel.");

            var icon = picker.GetVisualDescendants().OfType<AppIcon>().First(candidate => candidate.IconKey == host.Choice!.IconKey);

            // A chevron at the right of the icon tells that the button opens a list.
            var chevron = Assert.Single(picker.GetVisualDescendants().OfType<Chevron>());
            Assert.True(chevron.TranslatePoint(new Point(0, 0), screen.Window)!.Value.X >= icon.TranslatePoint(new Point(icon.Bounds.Width, 0), screen.Window)!.Value.X);
            Assert.Equal(90, chevron.ClosedAngle);
            Assert.False(chevron.IsOpen);
            Assert.Empty(picker.GetVisualDescendants().OfType<TextBlock>().Where(text => !string.IsNullOrEmpty(text.Text)));
        }

        Assert.Contains(Scene.PickerOf(screen.Left).GetVisualDescendants().OfType<AppIcon>(), icon => icon.IconKey == "Tree");
        Assert.Contains(Scene.PickerOf(screen.Right).GetVisualDescendants().OfType<AppIcon>(), icon => icon.IconKey == "Inspector");
    }

    [AvaloniaFact]
    public void Open_TheList_TurnsTheChevron()
    {
        var screen = Show();
        var picker = Scene.PickerOf(screen.Left);
        var chevron = Assert.Single(picker.GetVisualDescendants().OfType<Chevron>());
        Assert.False(chevron.IsOpen);

        picker.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
        Assert.True(chevron.IsOpen);

        picker.IsDropDownOpen = false;
        TestServiceProviderFactory.Pump();
        Assert.False(chevron.IsOpen);
    }

    [AvaloniaFact]
    public void Show_TheButton_HasTheNameOfTheChoiceAsTooltipBelowIt()
    {
        var screen = Show();
        var picker = Scene.PickerOf(screen.Left);

        Assert.Equal("Tree", ToolTip.GetTip(picker));
        Assert.Equal(PlacementMode.Custom, ToolTip.GetPlacement(picker));
        Assert.Equal(CMiX.UI.Popups.Placement.PopupSide.Bottom, CMiX.UI.Popups.Placement.ToolTipDefaults.AnchoringOf(picker)!.Side);

        TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Assets, PanelSidePosition.Left);
        Assert.Equal("Assets", ToolTip.GetTip(picker));
    }

    [AvaloniaFact]
    public void Open_TheList_IsAsHighAsEveryChoice()
    {
        var screen = Show();
        Scene.PickerOf(screen.Left).IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        var scroll = Scene.PopupOf(screen.Left).Child!
            .GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "DropDownScrollViewer");

        Assert.Equal(PanelChoice.All.Count, ScrollStep.GetVisibleItemCount(scroll));
    }

    [AvaloniaFact]
    public void Open_TheList_ShowsAnEntryWithIconAndNameForEachChoice()
    {
        var screen = Show();
        Scene.PickerOf(screen.Left).IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        var entries = Scene.EntriesOf(screen.Left);

        Assert.Equal(["Tree", "Tabs", "Assets", "Inspector", "Project", "Tempo", "Network", "Log", "Preview"], entries.Select(entry => ((PanelChoice)entry.DataContext!).Name));
        Assert.Equal(["Tree", "Tabs", "Resources", "Inspector", "Settings", "Beat", "Network", "Info", "Preview"], entries.Select(entry => entry.GetVisualDescendants().OfType<AppIcon>().Single().IconKey));
        Assert.Equal(["Tree", "Tabs", "Assets", "Inspector", "Project", "Tempo", "Network", "Log", "Preview"], entries.Select(entry => entry.GetVisualDescendants().OfType<TextBlock>().Single().Text));
    }

    [AvaloniaFact]
    public void Choose_TheLog_ShowsAListLogBoundToTheLogOfTheContext()
    {
        var screen = Show();
        TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Log, PanelSidePosition.Left);

        var list = screen.Window.GetVisualDescendants().OfType<ListLog>().Single();

        Assert.Same(screen.ViewModel.Log, list.DataContext);
    }

    [AvaloniaFact]
    public void Choose_ThePreview_ShowsAPanelPreviewBoundToThePreviewReceiverOfTheContext()
    {
        var screen = Show();
        TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Preview, PanelSidePosition.Left);

        var panel = screen.Window.GetVisualDescendants().OfType<PanelPreview>().Single();

        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), panel.DataContext);
    }

    [AvaloniaFact]
    public void Open_TheList_UsesTheDropdownFrame()
    {
        var screen = Show();
        var popup = Scene.PopupOf(screen.Left);

        Assert.IsType<DropdownFrame>(popup.Child);
        Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
    }

    [AvaloniaFact]
    public void Open_TheList_ShowsTheTitlePanelAndIsAtLeastThePopupMinWidth()
    {
        var screen = Show();
        Scene.PickerOf(screen.Left).IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        var surface = Scene.PopupOf(screen.Left).Child!.GetVisualDescendants().OfType<PopupSurface>().Single();
        var card = surface.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
        Assert.Equal("Panel", surface.Title);
        Assert.True(card.Bounds.Width >= (double)Application.Current!.FindResource("PopupMinWidth")!, $"The list is {card.Bounds.Width} wide.");
    }

    [AvaloniaFact]
    public void Show_EveryChoice_HasAKnownIcon()
    {
        foreach (var choice in PanelChoice.All)
            Assert.True(Icons.Kinds.ContainsKey(choice.IconKey), "No icon for " + choice.Name);
    }

    [AvaloniaFact]
    public void Pick_AnEntry_ChangesThePanelAndClosesTheList()
    {
        var screen = Show();

        Pick(screen, left: false, PanelChoice.Tree);

        Assert.Same(PanelChoice.Tree, screen.RightChoice);
        Assert.False(Scene.PickerOf(screen.Right).IsDropDownOpen);
        Assert.Equal(2, screen.Trees.Count);
    }

    [AvaloniaFact]
    public void Choose_TheTreeRightAndTheTabsLeft_ShowsThemThere()
    {
        var screen = Show();

        Pick(screen, left: true, PanelChoice.Tabs);
        Pick(screen, left: false, PanelChoice.Tree);

        Assert.Same(PanelChoice.Tabs, screen.LeftChoice);
        Assert.Same(PanelChoice.Tree, screen.RightChoice);
        var tree = Assert.Single(screen.Trees);
        var tabs = Assert.Single(screen.Tabs);
        Assert.True(tabs.TranslatePoint(new Point(0, 0), screen.Window)!.Value.X < tree.TranslatePoint(new Point(0, 0), screen.Window)!.Value.X);
        Assert.Same(screen.ViewModel.ProjectTree, tree.DataContext);
        Assert.Same(screen.ViewModel, tabs.DataContext);
    }

    [AvaloniaFact]
    public void Choose_TheTreeOnBothSides_KeepsOneSelection()
    {
        var screen = Show();

        Pick(screen, left: false, PanelChoice.Tree);

        Assert.Equal(2, screen.Trees.Count);
        Assert.Empty(screen.Tabs);
        Assert.All(screen.Trees, tree => Assert.Same(screen.ViewModel.ProjectTree, tree.DataContext));

        screen.ViewModel.ProjectTree.Selection.SelectedNode = screen.ViewModel.ProjectTree.CompositionNodes()[0].Children[0];
        TestServiceProviderFactory.Pump();

        Assert.All(screen.Trees, tree =>
        {
            var selected = tree.Entries.Controls.RealizedEntries.Single(entry => entry.IsSelected);
            Assert.Same(screen.ViewModel.ProjectTree.Selection.SelectedNode, selected.DataContext);
        });
    }

    [AvaloniaFact]
    public void Choose_TheTabsOnEitherSide_ShowsThemThere()
    {
        var screen = Show();

        Pick(screen, left: true, PanelChoice.Tabs);
        Pick(screen, left: false, PanelChoice.Tabs);

        Assert.Equal(2, screen.Tabs.Count);
        Assert.Empty(screen.Trees);
    }

    [AvaloniaFact]
    public void Choose_TheAssetsOnEitherSide_ShowsTheAssetManagerOfTheProject()
    {
        var screen = Show();

        Pick(screen, left: false, PanelChoice.Assets);

        var assets = Assert.Single(screen.Assets);
        Assert.Same(screen.ViewModel.AssetManager, assets.DataContext);
        Assert.Empty(screen.Tabs);
        Assert.Single(screen.Trees);

        Pick(screen, left: true, PanelChoice.Assets);
        Assert.Equal(2, screen.Assets.Count);
        Assert.Empty(screen.Trees);
    }

    [AvaloniaFact]
    public void Choose_TheInspectorAndTheSettings_ShowsThemThere()
    {
        var screen = Show();

        Pick(screen, left: true, PanelChoice.Inspector);
        Pick(screen, left: false, PanelChoice.Settings);

        var inspector = Assert.Single(screen.Inspectors);
        var settings = Assert.Single(screen.Settings);
        Assert.Same(screen.ViewModel.ProjectTree.Inspector, inspector.DataContext);
        Assert.Same(screen.ViewModel, settings.DataContext);
        Assert.True(screen.Left.IsVisualAncestorOf(inspector));
        Assert.True(screen.Right.IsVisualAncestorOf(settings));
        Assert.Empty(screen.Tabs);
        Assert.Empty(screen.Trees);
        Assert.Empty(screen.Left.FindControl<ContentControl>("barTools")!.GetVisualDescendants().OfType<TextBoxSearchTree>());
        Assert.Empty(screen.Right.FindControl<ContentControl>("barTools")!.GetVisualDescendants().OfType<TextBoxSearchTree>());
    }

    [AvaloniaFact]
    public void Show_TheTabs_HaveNoAssetsTab()
    {
        var screen = Show();

        var keys = TestServiceProviderFactory.MainTabControl(screen.Window).Items.OfType<TabItem>()
            .Select(item => (item.Header as AppIcon)?.IconKey).ToList();

        Assert.DoesNotContain("Resources", keys);
        Assert.Empty(screen.Assets);
    }

    [AvaloniaFact]
    public void Choose_FromTheViewModelOrTheButton_KeepsBothInStep()
    {
        var screen = Show();

        TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Tree, PanelSidePosition.Right);
        Assert.Contains(Scene.PickerOf(screen.Right).GetVisualDescendants().OfType<AppIcon>(), icon => icon.IconKey == "Tree");
        Assert.Equal(2, screen.Trees.Count);

        Pick(screen, left: false, PanelChoice.Tabs);
        Assert.Same(PanelChoice.Tabs, screen.RightChoice);
        Assert.Single(screen.Tabs);
    }

    [AvaloniaFact]
    public void Click_ATree_KeepsTheTabOnTheOtherSide()
    {
        var screen = Show();
        Pick(screen, left: false, PanelChoice.Tree);
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Settings, PanelSidePosition.Left);

        var tree = Assert.Single(screen.Trees);
        var layerNode = screen.ViewModel.ProjectTree.CompositionNodes()[0].Children[0];
        var entry = tree.Entries.EntryOf(layerNode)!;
        Support.TreeTestScreen.Settle(screen.Window);
        var point = entry.TranslatePoint(new Point(entry.Bounds.Width * 0.5, entry.Bounds.Height / 2), screen.Window)!.Value;
        screen.Window.MouseDown(point, MouseButton.Left);
        screen.Window.MouseUp(point, MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.Same(PanelChoice.Settings, screen.LeftChoice);
        Assert.True(screen.Left.IsVisualAncestorOf(Assert.Single(screen.Settings)));
    }

    [AvaloniaFact]
    public void Click_ATreeWithNoTabsOnScreen_ChangesNothingElse()
    {
        var screen = Show();
        Pick(screen, left: false, PanelChoice.Tree);
        var layerNode = screen.ViewModel.ProjectTree.CompositionNodes()[0].Children[0];
        var tree = screen.Trees[1];
        var entry = tree.Entries.EntryOf(layerNode)!;
        Support.TreeTestScreen.Settle(screen.Window);
        var point = entry.TranslatePoint(new Point(entry.Bounds.Width * 0.5, entry.Bounds.Height / 2), screen.Window)!.Value;

        screen.Window.MouseDown(point, MouseButton.Left);
        screen.Window.MouseUp(point, MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.Same(layerNode, screen.ViewModel.ProjectTree.Selection.SelectedNode);
    }

    [AvaloniaFact]
    public void Show_TheTwoSides_HaveTheirContentAtTheSameHeight()
    {
        var screen = Show();
        var tree = Assert.Single(screen.Trees);
        var tabs = TestServiceProviderFactory.MainTabControl(screen.Window);

        Assert.Equal(tree.TranslatePoint(new Point(0, 0), screen.Window)!.Value.Y, tabs.TranslatePoint(new Point(0, 0), screen.Window)!.Value.Y, 0.5);
    }

    [AvaloniaFact]
    public void Show_TheHostInAnyPanel_Works()
    {
        var host = new PanelSide { Choices = PanelChoice.All, Choice = PanelChoice.Tabs };

        Assert.Same(PanelChoice.Tabs, host.Choice);
        Assert.Equal(9, host.Choices!.Cast<object>().Count());
        host.Choice = PanelChoice.Assets;
        Assert.Same(PanelChoice.Assets, host.Choice);
    }
}
