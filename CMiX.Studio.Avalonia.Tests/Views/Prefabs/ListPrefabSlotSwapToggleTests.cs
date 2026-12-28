using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Prefabs;

// The toggle of the slot that opens the list of the items of the repository.
public class ListPrefabSlotSwapToggleTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (ListPrefabSlot View, ObservableCollection<IControl> Repository, IServiceProvider Provider) Show()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = provider.GetRequiredService<PrefabManager>();
        var repository = new ObservableCollection<IControl>();
        var view = new ListPrefabSlot { DataContext = manager, ItemsSource = repository };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        return (view, repository, provider);
    }

    private static ToggleButton SwapToggle(ListPrefabSlot view) => view.FindControl<ToggleButton>("swapToggle")!;

    [AvaloniaFact]
    public void ThePopupOfTheToggle_HasTheSharedDropdownFrame_AndOpensUnderTheToggleWithoutAnOffset()
    {
        var (view, repository, provider) = Show();
        repository.Add(provider.GetRequiredService<ControlFactory>().Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();

        SwapToggle(view).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        Assert.IsType<DropdownFrame>(popup.Child);
        Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
        Assert.Equal(0, popup.HorizontalOffset);
        Assert.Equal(0, popup.VerticalOffset);
        Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(popup.Child!));
    }

    [AvaloniaFact]
    public void Open_ThePanelOfTheToggleWithNoRoomBelow_JoinsItAboveTheToggle()
    {
        var provider = TestServiceProviderFactory.Create();
        var repository = new ObservableCollection<IControl> { provider.GetRequiredService<ControlFactory>().Create(typeof(Entity)) };
        var view = new ListPrefabSlot
        {
            DataContext = provider.GetRequiredService<PrefabManager>(),
            ItemsSource = repository,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Bottom
        };
        windows.Add(new Window { Content = view, Width = 400, Height = 1280 }).Show();
        Dispatcher.UIThread.RunJobs();
        var toggle = SwapToggle(view);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        var panel = popup.Child!.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_Surface");
        var stitched = (double)Application.Current!.FindResource("SpacingStitched")!;
        Assert.Equal(toggle.PointToScreen(new Point(0, 0)).Y - stitched, panel.PointToScreen(new Point(0, panel.Bounds.Height)).Y, 0.51);
        Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(popup.Child!));
        Assert.Contains(TogglePopup.DropdownUpClass, toggle.Classes);
    }

    [AvaloniaFact]
    public void Open_ThePanelOfTheToggle_StartsAtTheLeftAndTheBottomEdgeOfTheToggle()
    {
        var (view, repository, provider) = Show();
        view.Margin = new Thickness(100, 40, 0, 0);
        repository.Add(provider.GetRequiredService<ControlFactory>().Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();
        var toggle = SwapToggle(view);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        var panel = popup.Child!.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_Surface");
        Assert.Equal(toggle.PointToScreen(new Point(0, 0)).X, panel.PointToScreen(new Point(0, 0)).X);
        Assert.Equal(toggle.PointToScreen(new Point(0, toggle.Bounds.Height)).Y + (double)Application.Current!.FindResource("SpacingStitched")!, panel.PointToScreen(new Point(0, 0)).Y);
    }

    [AvaloniaFact]
    public void Open_ThePanelOfTheToggle_HasTheLeastWidthOfAPopup()
    {
        var (view, repository, provider) = Show();
        repository.Add(provider.GetRequiredService<ControlFactory>().Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();

        SwapToggle(view).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        var panel = popup.Child!.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_Surface");
        Assert.Equal((double)Application.Current!.FindResource("PopupMinWidth")!, panel.Bounds.Width);
    }

    [AvaloniaFact]
    public void Show_TheSwapToggle_HasThePositionOfTheFirstPartOfTheBar()
    {
        var (view, _, _) = Show();
        var toggle = SwapToggle(view);
        var group = SwapToggle(view).FindAncestorOfType<DockPanelPositioned>()!;
        var addBox = group.Children.Single(child => child.GetType() == typeof(ContentControl));

        Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(toggle));
        Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(addBox));
        Assert.True(PositionedControl.GetStitched(toggle));
        Assert.Equal(-((Thickness)view.FindResource("OutlineThickness")!).Top, group.HorizontalSpacing);
    }

    [AvaloniaFact]
    public void Show_TheFlatButtons_KeepTheGapOfTheIconsAfterTheStitchedGroup()
    {
        var (view, _, _) = Show();
        var group = SwapToggle(view).FindAncestorOfType<DockPanelPositioned>()!;
        var duplicate = view.FindControl<Button>("duplicateButton")!;
        var gap = (double)view.FindResource("SpacingIcons")!;

        Assert.Equal(gap, group.FindAncestorOfType<DockPanelPositioned>()!.HorizontalSpacing);
        Assert.Equal(gap, duplicate.Bounds.Left - group.Bounds.Right);
    }

    [AvaloniaFact]
    public void Open_ThePopupOfALongRepository_Scrolls()
    {
        var (view, repository, provider) = Show();
        var factory = provider.GetRequiredService<ControlFactory>();
        for (var i = 0; i < 40; i++)
            repository.Add(factory.Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();

        SwapToggle(view).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        var scroll = popup.Child!.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "PART_Scroll");
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        Assert.True(scroll.Viewport.Height <= scroll.MaxHeight);
    }

    [AvaloniaFact]
    public void Open_ThePopup_ShowsTheListWithASearchField()
    {
        var (view, repository, provider) = Show();
        repository.Add(provider.GetRequiredService<ControlFactory>().Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();

        SwapToggle(view).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        var list = popup.Child!.GetVisualDescendants().OfType<ListPickerSearch>().Single();
        Assert.True(list.IsVisible);
        Assert.Single(popup.Child!.GetVisualDescendants().OfType<ListPicker>());
    }


    [AvaloniaFact]
    public void Press_TheArrowKeysInTheOpenPopup_MoveTheHighlight()
    {
        var (_, _, _, list) = ShowWithOpenPopup(5);

        TopLevel.GetTopLevel(list)!.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);

        Assert.Equal(1, list.HighlightedIndex);
    }

    private (ListPrefabSlot View, PrefabManager Manager, Popup Popup, ListPickerSearch List) ShowWithOpenPopup(int repositoryItems)
    {
        var (view, repository, provider) = Show();
        var factory = provider.GetRequiredService<ControlFactory>();
        for (var i = 0; i < repositoryItems; i++)
            repository.Add(factory.Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();

        SwapToggle(view).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
        var list = popup.Child!.GetVisualDescendants().OfType<ListPickerSearch>().Single();
        return (view, (PrefabManager)view.DataContext!, popup, list);
    }

    // The first item has its default name, the second item has a name that the user typed.
    [AvaloniaTheory]
    [InlineData("entity", 0)]
    [InlineData("实体", 0)]
    [InlineData("light", 1)]
    [InlineData("灯光", -1)]
    public void Search_InChinese_FindsTheTwoNamesOfADefaultNameAndOnlyTheTypedName(string text, int found)
    {
        var (view, _, _, list) = ShowWithOpenPopup(2);
        var items = view.ItemsSource.Cast<IPrefab>().ToArray();
        items[0].Name.Value = "Entity.001";
        items[1].Name.Value = "Light";

        LanguageScope.RunInChinese(() =>
        {
            list.SearchText = text;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(items.Where((_, index) => index == found), list.Matches);
        });
    }

    [AvaloniaFact]
    public void EnterInTheOpenPopup_AddsTheHighlightedItem_AndClosesThePopup()
    {
        var (view, manager, popup, list) = ShowWithOpenPopup(3);
        Assert.True(popup.IsOpen);
        Assert.Empty(manager.ManagerData.Items);

        TopLevel.GetTopLevel(list)!.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        TopLevel.GetTopLevel(list)!.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Single(manager.ManagerData.Items);
        Assert.Same(view.ItemsSource.Cast<object>().ElementAt(1), manager.ManagerData.Items[0]);
        Assert.False(popup.IsOpen);
        Assert.False(SwapToggle(view).IsChecked);
    }

    [AvaloniaFact]
    public void AClickOnAnEntryInTheOpenPopup_AddsTheItem_AndClosesThePopup()
    {
        var (view, manager, popup, list) = ShowWithOpenPopup(3);

        var window = (Window)TopLevel.GetTopLevel(list)!;
        var entry = list.GetVisualDescendants().OfType<Button>().ElementAt(2);
        var point = entry.TranslatePoint(new Point(10, 10), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Single(manager.ManagerData.Items);
        Assert.False(popup.IsOpen);
        Assert.False(SwapToggle(view).IsChecked);
    }

    [AvaloniaFact]
    public void ThePopup_OpensAgainAfterAPick_WithoutAFilter()
    {
        var (view, _, popup, list) = ShowWithOpenPopup(3);
        TopLevel.GetTopLevel(list)!.KeyTextInput("e");
        TopLevel.GetTopLevel(list)!.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        SwapToggle(view).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(popup.IsOpen);
        Assert.Equal(string.Empty, list.SearchText);
    }

    [AvaloniaFact]
    public void Show_AnEmptyRepository_DisablesTheToggle()
    {
        var (view, _, _) = Show();

        Assert.False(SwapToggle(view).IsEnabled);
    }

    [AvaloniaFact]
    public void AddItem_ToAnEmptyRepository_EnablesTheToggle()
    {
        var (view, repository, provider) = Show();

        repository.Add(provider.GetRequiredService<ControlFactory>().Create(typeof(Entity)));
        Dispatcher.UIThread.RunJobs();

        Assert.True(SwapToggle(view).IsEnabled);
    }

    [AvaloniaFact]
    public void RemoveItem_TheLastItemOfTheRepository_DisablesTheToggleAgain()
    {
        var (view, repository, provider) = Show();
        var item = provider.GetRequiredService<ControlFactory>().Create(typeof(Entity));
        repository.Add(item);
        Dispatcher.UIThread.RunJobs();

        repository.Remove(item);
        Dispatcher.UIThread.RunJobs();

        Assert.False(SwapToggle(view).IsEnabled);
    }

    private ListPrefabSlot ShowRealSlot(Control view)
    {
        windows.Add(new Window { Content = view, Width = 600, Height = 800 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view.GetVisualDescendants().OfType<ListPrefabSlot>().First();
    }

    private ListPrefabSlot ShowColorList()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        return ShowRealSlot(new CMiX.Studio.Avalonia.Views.ColorPaletteModifier { DataContext = factory.Create(typeof(CMiX.Core.Modulation.Modifiers.ColorPaletteModifier)) });
    }

    [AvaloniaFact]
    public void Show_TheColorListOfAColorPalette_HidesTheToggle()
    {
        var slot = ShowColorList();

        Assert.Null(slot.ItemsSource);
        Assert.False(SwapToggle(slot).IsVisible);
    }

    [AvaloniaFact]
    public void Show_TheColorListOfAColorPalette_GivesTheWholeGroupToTheAddButton()
    {
        var slot = ShowColorList();
        var group = SwapToggle(slot).FindAncestorOfType<DockPanelPositioned>()!;
        var addBox = group.Children.Single(child => child.GetType() == typeof(ContentControl));
        var border = slot.AddContent!.GetVisualDescendants().OfType<Border>().First();

        Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(addBox));
        Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(slot.AddContent!));
        Assert.Equal((CornerRadius)Application.Current!.FindResource("CornerRadiusAll")!, border.CornerRadius);
        Assert.Equal((Thickness)Application.Current.FindResource("OutlineThickness")!, border.BorderThickness);
        Assert.Equal(0, addBox.Bounds.Left);
        Assert.Equal(group.Bounds.Width, addBox.Bounds.Width);
    }

    [AvaloniaFact]
    public void Show_TheTextureListOfATextureSlot_ShowsTheToggle()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var slot = ShowRealSlot(new CMiX.Studio.Avalonia.Views.Texturing.TextureSlot { DataContext = factory.Create(typeof(CMiX.Core.Texturing.MaskTexture)) });

        Assert.NotNull(slot.ItemsSource);
        Assert.True(SwapToggle(slot).IsVisible);
        Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(SwapToggle(slot)));
    }
}
