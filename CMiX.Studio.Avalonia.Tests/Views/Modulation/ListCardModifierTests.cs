using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Drag;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation;

// The modifier list of the Studio shows one Card for each item of its manager.
public class ListCardModifierTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (PrefabManager manager, Window window, CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier view) Show(int modulators = 2) => Show(TestServiceProviderFactory.Create(), modulators);

    private (PrefabManager manager, Window window, CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier view) Show(IServiceProvider provider, int modulators)
    {
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        for (var i = 0; i < modulators; i++)
            blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));

        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = blur.ModulatorManager, Caption = "Add Modulator", AddContent = new Panel() };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (blur.ModulatorManager, window, view);
    }

    private static List<Card> Items(Control view) => view.GetVisualDescendants().OfType<Card>().ToList();

    private static Button ButtonWithIcon(Card item, string iconKey) =>
        item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey == iconKey).GetVisualAncestors().OfType<Button>().First();

    private static ToggleButton EyeOf(Card item) =>
        item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey is "Visible" or "NotVisible")
            .GetVisualAncestors().OfType<ToggleButton>().First();

    [AvaloniaTheory]
    [InlineData(TreeCategory.Modulator, "Modulator")]
    [InlineData(TreeCategory.Modifier, "Modifier")]
    [InlineData(TreeCategory.Filter, "Filter")]
    public void Show_TheAddButtonOfACategory_ShowsThePlusThenTheIconOfThatKind(TreeCategory category, string iconKey)
    {
        var (_, _, view) = Show(0);
        view.Category = category;
        Dispatcher.UIThread.RunJobs();

        var addToggle = view.GetVisualDescendants().OfType<ToggleButtonPopup>().Single();
        var icons = addToggle.GetVisualDescendants().OfType<AppIcon>().Where(icon => icon.IsEffectivelyVisible).ToList();

        Assert.Equal(["Add", iconKey], icons.Select(icon => icon.IconKey));
        Assert.NotNull(icons[1].CategoryBrush);
        Assert.Contains(addToggle.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Add Modulator");
    }

    [AvaloniaFact]
    public void Show_TheAddButton_PutsThePlusUnderTheChevronOfTheCards()
    {
        var (_, _, view) = Show(1);
        view.Category = TreeCategory.Modulator;
        Dispatcher.UIThread.RunJobs();

        var chevron = Items(view).Single().GetVisualDescendants().OfType<Chevron>().First(c => c.IsEffectivelyVisible);
        var addToggle = view.GetVisualDescendants().OfType<ToggleButtonPopup>().Single();
        var plus = addToggle.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.IconKey == "Add");

        Assert.Equal(chevron.TranslatePoint(new Point(chevron.Bounds.Width / 2, 0), view)!.Value.X, plus.TranslatePoint(new Point(plus.Bounds.Width / 2, 0), view)!.Value.X, 1);
    }

    [AvaloniaFact]
    public void Show_TheItems_GivesOneCardWithItsNameForEachItem()
    {
        var (manager, _, view) = Show(2);

        var items = Items(view);

        Assert.Equal(2, items.Count);
        Assert.Equal(manager.ManagerData.Items.Cast<IModulator>().Select(m => m.Name.Value), items.Select(i => i.Title));
    }

    [AvaloniaFact]
    public void Show_TheList_HoldsAManagerReorderThatMovesItsItems()
    {
        var (manager, _, view) = Show(2);
        var first = manager.ManagerData.Items[0];

        var items = view.GetVisualDescendants().OfType<ItemsControl>().First();
        Assert.IsType<ManagerReorder>(ListBoxReorder.GetTarget(items)).Dropped(0, 2);

        Assert.Same(first, manager.ManagerData.Items[1]);
    }

    [AvaloniaFact]
    public void DragHandleIsPressed_OfAnItem_ReachesTheReorderTarget()
    {
        var (_, _, view) = Show(2);
        var items = view.GetVisualDescendants().OfType<ItemsControl>().First();

        Items(view)[0].DragHandleIsPressed = true;

        Assert.True(ListBoxReorder.GetTarget(items).DragHandleIsPressed);
    }

    [AvaloniaFact]
    public void Click_TheEye_WritesTheVisibilityOfTheItem()
    {
        var (manager, window, view) = Show(1);
        var modulator = manager.ManagerData.Items.Cast<IModulator>().Single();
        var before = modulator.Hidden.Value;

        PointerInput.Click(window, EyeOf(Items(view).Single()), MouseButton.Left);

        Assert.Equal(!before, modulator.Hidden.Value);
    }

    // The header of the card comes before the body in the tree.
    private static ToggleButton HeaderOf(Card item) => item.GetVisualDescendants().OfType<ToggleButton>().First(t => t.Name == "PART_toggle");

    // A point on the header of a card between the end of the title and the first toggle.
    private static Point EmptyAreaOf(Window window, Card item)
    {
        var header = HeaderOf(item);
        var toggles = item.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Compositing.TogglesComposable>().Single().TranslatePoint(new Point(0, 0), header)!.Value.X;
        return header.TranslatePoint(new Point(toggles - 10, header.Bounds.Height / 2), window)!.Value;
    }

    [AvaloniaFact]
    public void Show_ACard_HasTheSoloTheEyeAndTheCloseButtonAndNoEmptySlot()
    {
        var (_, _, view) = Show(1);
        var item = Items(view).Single();

        var toggles = item.GetVisualDescendants().OfType<ToggleButton>()
            .Where(toggle => toggle.IsEffectivelyVisible && toggle.Name != "PART_toggle").ToList();

        Assert.Equal(2, toggles.Count);
        Assert.Same(Application.Current!.FindResource("ToggleButtonSolo"), toggles[0].Theme);
        Assert.Same(Application.Current!.FindResource("ToggleButtonVisibility"), toggles[1].Theme);
        Assert.NotNull(ButtonWithIcon(item, "Close"));
        Assert.Equal(2, item.GetVisualDescendants().OfType<Border>().Count(border => border.Classes.Contains("slot") && border.IsEffectivelyVisible));
    }

    [AvaloniaFact]
    public void Click_TheSolo_WritesTheSoloOfTheItem()
    {
        var (manager, window, view) = Show(1);
        var modulator = manager.ManagerData.Items.Cast<IModulator>().Single();
        var solo = Items(view).Single().GetVisualDescendants().OfType<ToggleButton>()
            .Single(toggle => ReferenceEquals(toggle.Theme, Application.Current!.FindResource("ToggleButtonSolo")));

        solo.IsChecked = true;

        Assert.True(modulator.Solo.Value);
    }

    private static Point TitleOf(Window window, Card item)
    {
        var title = item.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == item.Title);
        return title.TranslatePoint(new Point(2, title.Bounds.Height / 2), window)!.Value;
    }

    private static Point TriangleOf(Window window, Card item) => PointerInput.CenterOf(window, HeaderOf(item).GetVisualDescendants().OfType<Chevron>().Single(chevron => chevron.IsVisible));

    [AvaloniaFact]
    public void Click_TheCloseButton_RemovesTheItemAsOneUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));
        var manager = blur.ModulatorManager;
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = manager, Caption = "Add Modulator" };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();

        PointerInput.Click(window, ButtonWithIcon(Items(view).First(), "Close"), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Single(manager.ManagerData.Items);
        Assert.Single(Items(view));

        undo.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, manager.ManagerData.Items.Count);
        Assert.False(undo.CanUndo);
    }

    public static TheoryData<string> PartsThatMove => ["title", "empty"];

    public static TheoryData<string> PartsThatDoNotMove => ["triangle", "eye", "close"];

    private static Point PointOf(Window window, Card item, string part) => part switch
    {
        "title" => TitleOf(window, item),
        "empty" => EmptyAreaOf(window, item),
        "triangle" => TriangleOf(window, item),
        "eye" => PointerInput.CenterOf(window, EyeOf(item)),
        _ => PointerInput.CenterOf(window, ButtonWithIcon(item, "Close")),
    };

    [AvaloniaTheory]
    [MemberData(nameof(PartsThatMove))]
    public void Drag_FromTheTitleOrTheEmptyAreaPastTheThreshold_MovesTheItemAsOneUndoStepAndLeavesTheCardAsItWas(string part)
    {
        var provider = TestServiceProviderFactory.Create();
        var (manager, window, view) = Show(provider, 2);
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var first = manager.ManagerData.Items[0];
        var panels = Items(view);
        panels.ForEach(panel => panel.IsExpanded = false);
        Dispatcher.UIThread.RunJobs();
        var wasExpanded = panels[0].IsExpanded;
        var start = PointOf(window, panels[0], part);
        var end = panels[1].TranslatePoint(new Point(20, panels[1].Bounds.Height - 2), window)!.Value;

        DragFromTo(window, start, end);

        Assert.Same(first, manager.ManagerData.Items[1]);
        Assert.Equal(wasExpanded, Items(view).Single(p => ReferenceEquals(p.DataContext, first)).IsExpanded);
        undo.Undo();
        Assert.Same(first, manager.ManagerData.Items[0]);
    }

    [AvaloniaTheory]
    [MemberData(nameof(PartsThatDoNotMove))]
    public void Drag_FromTheTriangleTheEyeOrTheClosePastTheThreshold_MovesNothing(string part)
    {
        var (manager, window, view) = Show(2);
        var order = manager.ManagerData.Items.ToList();
        var panels = Items(view);
        panels.ForEach(panel => panel.IsExpanded = false);
        Dispatcher.UIThread.RunJobs();
        var start = PointOf(window, panels[0], part);
        var end = panels[1].TranslatePoint(new Point(20, panels[1].Bounds.Height - 2), window)!.Value;

        DragFromTo(window, start, end);

        Assert.Equal(order, manager.ManagerData.Items);
    }

    private static void DragFromTo(Window window, Point start, Point end)
    {

        window.MouseMove(start);
        window.MouseDown(start, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(new Point(start.X, start.Y + 6), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Click_TheEmptyAreaOfTheHeader_OpensAndClosesTheCardAndMovesNothing()
    {
        var (manager, window, view) = Show(2);
        var order = manager.ManagerData.Items.ToList();
        var panel = Items(view)[0];
        var wasExpanded = panel.IsExpanded;

        PointerInput.Click(window, EmptyAreaOf(window, panel));

        Assert.Equal(!wasExpanded, panel.IsExpanded);
        Assert.Equal(order, manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Click_TheTitleOfACard_SelectsThatItemAndKeepsTheCardAsItWas()
    {
        var (manager, window, view) = Show(2);
        var first = manager.ManagerData.Items[0];
        var panel = Items(view).Single(p => ReferenceEquals(p.DataContext, first));
        var wasExpanded = panel.IsExpanded;

        PointerInput.Click(window, TitleOf(window, panel));

        Assert.Same(first, manager.SelectedItem);
        Assert.Equal(new[] { panel }, SelectedCards(view));
        Assert.Equal(wasExpanded, panel.IsExpanded);
    }

    [AvaloniaFact]
    public void Click_TheTriangleOfACard_SelectsThatItemAndOpensAndClosesTheCard()
    {
        var (manager, window, view) = Show(2);
        var first = manager.ManagerData.Items[0];
        var panel = Items(view).Single(p => ReferenceEquals(p.DataContext, first));
        var wasExpanded = panel.IsExpanded;

        PointerInput.Click(window, TriangleOf(window, panel));

        Assert.Equal(!wasExpanded, panel.IsExpanded);
        Assert.Same(first, manager.SelectedItem);
        Assert.Equal(new[] { panel }, SelectedCards(view));
    }

    private static List<Card> SelectedCards(Control view) => Items(view).Where(panel => panel.IsSelected).ToList();

    [AvaloniaFact]
    public void Click_TheEmptyAreaOfACard_SelectsThatItemInTheManagerAndOpensTheCard()
    {
        var (manager, window, view) = Show(2);
        var first = manager.ManagerData.Items[0];
        var panel = Items(view).Single(p => ReferenceEquals(p.DataContext, first));
        var wasExpanded = panel.IsExpanded;
        Assert.NotSame(first, manager.SelectedItem);

        PointerInput.Click(window, EmptyAreaOf(window, panel));

        Assert.Same(first, manager.SelectedItem);
        Assert.Same(first, view.GetVisualDescendants().OfType<ListCard>().Single().SelectedItem);
        Assert.Equal(0, manager.ManagerData.SelectedIndex);
        Assert.Equal(new[] { panel }, SelectedCards(view));
        Assert.Equal(!wasExpanded, panel.IsExpanded);
    }

    [AvaloniaFact]
    public void SelectAtAndUndo_OnTheManager_MoveTheSelectedCard()
    {
        var provider = TestServiceProviderFactory.Create();
        var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));
        var manager = blur.ModulatorManager;
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = manager, Caption = "Add Modulator" };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        Card CardOf(int index) => Items(view).Single(p => ReferenceEquals(p.DataContext, manager.ManagerData.Items[index]));
        Assert.Equal(new[] { CardOf(1) }, SelectedCards(view));

        PointerInput.Click(window, EmptyAreaOf(window, CardOf(0)));
        Assert.Equal(new[] { CardOf(0) }, SelectedCards(view));

        undo.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(manager.ManagerData.Items[1], manager.SelectedItem);
        Assert.Equal(new[] { CardOf(1) }, SelectedCards(view));
        Assert.False(undo.CanUndo);

        manager.ClearSelection();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(SelectedCards(view));
    }

    [AvaloniaFact]
    public void SelectedItem_SetOnTheManager_SelectsOnlyTheCardOfThatItem()
    {
        var (manager, _, view) = Show(3);
        var first = manager.ManagerData.Items[0];

        manager.SelectedItem = first;
        Dispatcher.UIThread.RunJobs();

        var card = Assert.Single(SelectedCards(view));
        Assert.Same(first, card.DataContext);
    }

    [AvaloniaFact]
    public void Click_TheEyeOfACard_SelectsNothing()
    {
        var (manager, window, view) = Show(2);
        var first = manager.ManagerData.Items[0];
        var selected = manager.SelectedItem;
        var panel = Items(view).Single(p => ReferenceEquals(p.DataContext, first));

        PointerInput.Click(window, EyeOf(panel), MouseButton.Left);

        Assert.Same(selected, manager.SelectedItem);
        Assert.NotSame(first, manager.SelectedItem);
        Assert.DoesNotContain(panel, SelectedCards(view));
    }

    [AvaloniaFact]
    public void MouseMove_OverAPanel_HoversItsModulator()
    {
        var (manager, window, view) = Show(2);
        var panels = Items(view);
        var modulators = manager.ManagerData.Items.Cast<IModulator>().ToList();
        var second = panels[1];

        window.MouseMove(second.TranslatePoint(new Point(second.Bounds.Width / 2, second.Bounds.Height / 2), window)!.Value);
        Dispatcher.UIThread.RunJobs();

        Assert.False(modulators[0].IsHovered);
        Assert.True(modulators[1].IsHovered);
    }

    [AvaloniaFact]
    public void AFilterAddedToAComposition_IsOpenWhenItIsCreated_AndFollowsTheModel()
    {
        var composition = (Composition)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Composition));
        composition.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = composition.TextureModifierManager, Caption = "Add Filter" };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        var filter = (Blur)composition.TextureModifierManager.ManagerData.Items.Single();
        var panel = Items(view).Single();

        Assert.True(filter.IsExpanded);
        Assert.True(panel.IsExpanded);

        panel.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(filter.IsExpanded);

        filter.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(panel.IsExpanded);
    }

    [AvaloniaFact]
    public void AModulator_IsOpenWhenItIsCreated_AndFollowsTheModel()
    {
        var (manager, _, view) = Show(1);
        var modulator = manager.ManagerData.Items.Cast<IModulator>().Single();
        var panel = Items(view).Single();

        Assert.True(modulator.IsExpanded);
        Assert.True(panel.IsExpanded);

        panel.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(modulator.IsExpanded);
    }

    private Card ShowOne(PrefabManager manager, Type type)
    {
        manager.Edits.AddItem(type);
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = manager, Caption = "Add" };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        return Items(view).Single();
    }

    private static global::Avalonia.Media.Color KindOf(TreeCategory category) => CategoryPalette.FromApplication().For(category, 0).KindSelected;

    [AvaloniaFact]
    public void Show_AModifier_GivesTheCardTheModifierIconInTheColourOfItsKind()
    {
        var layer = (Layer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));

        var card = ShowOne(layer.ModifierManager, typeof(ScaleModifier));

        Assert.Equal(TreeIcons.ModifierKey, card.IconKey);
        Assert.Equal(KindOf(TreeCategory.Modifier), Assert.IsAssignableFrom<ISolidColorBrush>(card.IconBrush).Color);
    }

    [AvaloniaFact]
    public void Show_AModulator_GivesTheCardTheModulatorIconInTheColourOfItsKind()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));

        var card = ShowOne(blur.ModulatorManager, typeof(FFTModulator));

        Assert.Equal(TreeIcons.ModulatorKey, card.IconKey);
        Assert.Equal(KindOf(TreeCategory.Modulator), Assert.IsAssignableFrom<ISolidColorBrush>(card.IconBrush).Color);
    }

    [AvaloniaFact]
    public void Show_AFilter_GivesTheCardTheFilterIconInTheColourOfItsKind()
    {
        var composition = (Composition)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Composition));

        var card = ShowOne(composition.TextureModifierManager, typeof(Blur));

        Assert.Equal(TreeIcons.FilterKey, card.IconKey);
        Assert.Equal(KindOf(TreeCategory.Filter), Assert.IsAssignableFrom<ISolidColorBrush>(card.IconBrush).Color);
    }

    [AvaloniaFact]
    public void ThePanelOfTheAddButton_GetsItsBindings_BeforeThePopupOpens()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        var panel = new Button();
        panel.Bind(Button.CommandParameterProperty, new Binding("ManagerData"));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = blur.ModulatorManager, Caption = "Add Modulator", AddContent = panel };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Same(blur.ModulatorManager.ManagerData, panel.CommandParameter);
    }

    [AvaloniaFact]
    public void Click_TheAddButton_OpensThePopupThatHoldsThePanel()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        var panel = new Button { Content = "the panel" };
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = blur.ModulatorManager, Caption = "Add Modulator", AddContent = panel };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var toggle = view.GetVisualDescendants().OfType<ToggleButtonPopup>().Single(p => Equals(ToolTip.GetTip(p), "Add Modulator"));
        var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();
        Assert.False(popup.IsOpen);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(popup.IsOpen);
        Assert.Same(panel, ((ContentControl)popup.Child!).Content);
    }

    // The filters of a composition with the Add Filter button that opens the Add panel of the window.
    private (PrefabManager Manager, Window Window, Button AddFilter) ShowAddFilter()
    {
        var composition = (Composition)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Composition));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier
        {
            DataContext = composition.TextureModifierManager,
            Caption = "Add Filter",
            Category = TreeCategory.Filter,
            AddPanelInterface = typeof(ITextureFilter),
        };
        // The window is wide, so the card of a category opens beside the panel inside the window.
        var window = windows.Add(new Window { Content = new Panel { Width = 400, HorizontalAlignment = HorizontalAlignment.Left, Children = { view } }, Width = 1200, Height = 800 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var button = view.GetVisualDescendants().OfType<Button>().Single(candidate => candidate.Name == "addRequestButton");
        return (composition.TextureModifierManager, window, button);
    }

    [AvaloniaFact]
    public void Press_OnAddFilter_OpensTheAddPanelWithTheFiltersFromAToZ()
    {
        var (_, window, addFilter) = ShowAddFilter();
        Assert.Empty(window.GetVisualDescendants().OfType<ToggleButtonPopup>().Where(toggle => toggle.IsVisible));

        window.Click(addFilter);
        Dispatcher.UIThread.RunJobs();

        var panel = PanelAdd.Of(addFilter)!;
        Assert.True(panel.IsOpen);
        Assert.Equal("Add Filter", panel.ShownTitle);
        Assert.True(panel.List.ShowsSearch);
        Assert.DoesNotContain(panel.List.EntryVisuals, entry => entry.Classes.Contains("header"));
        var items = Assert.Single(panel.List.Groups!).Items;
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, items.Count);
        Assert.Equal(items.Select(item => item.Text).Order(StringComparer.InvariantCultureIgnoreCase), items.Select(item => item.Text));
        Assert.Equal(Enum.GetNames<FilterCategory>().Order(), items.Select(item => item.TypeLabel).Distinct().Order());
        Assert.All(items, item => Assert.Equal(TreeCategory.Filter, item.Kind));
        panel.Close();
    }

    [AvaloniaFact]
    public void Pick_AFilterInTheAddPanel_AddsItToTheManager()
    {
        var (manager, window, addFilter) = ShowAddFilter();
        window.Click(addFilter);
        Dispatcher.UIThread.RunJobs();
        var panel = PanelAdd.Of(addFilter)!;

        window.Click(PanelAddEntries.Reveal(window, panel, AddableTypes.LabelOf(typeof(Blur))));
        Dispatcher.UIThread.RunJobs();

        Assert.False(panel.IsOpen);
        Assert.IsType<Blur>(Assert.Single(manager.ManagerData.Items));
    }

    // The button has the focus again when the panel closes, so the repeats of the held key go to it.
    [AvaloniaFact]
    public void Hold_EnterInTheAddPanel_AddsOneFilterUntilEnterGoesUp()
    {
        var (manager, window, addFilter) = ShowAddFilter();
        window.Click(addFilter);
        Dispatcher.UIThread.RunJobs();
        var panel = PanelAdd.Of(addFilter)!;

        for (var hold = 1; hold <= 2; hold++)
        {
            for (var i = 0; i < 5; i++)
            {
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.False(panel.IsOpen);
            Assert.Equal(hold, manager.ManagerData.Items.Count);

            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.True(addFilter.IsFocused);
            window.Press(PhysicalKey.Enter);
            Dispatcher.UIThread.RunJobs();
            Assert.True(panel.IsOpen);
        }

        panel.Close();
    }

    [AvaloniaFact]
    public void Hold_EnterOnTheAddButton_AddsNoFilterUntilEnterGoesUp()
    {
        var (manager, window, addFilter) = ShowAddFilter();
        addFilter.Focus();

        for (var i = 0; i < 5; i++)
        {
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.True(PanelAdd.Of(addFilter)!.IsOpen);
        Assert.Empty(manager.ManagerData.Items);

        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.Press(PhysicalKey.Enter);

        Assert.False(PanelAdd.Of(addFilter)!.IsOpen);
        Assert.Single(manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Pick_WithControlInTheAddPanel_ClosesIt()
    {
        var (manager, window, addFilter) = ShowAddFilter();
        window.Click(addFilter);
        Dispatcher.UIThread.RunJobs();
        var panel = PanelAdd.Of(addFilter)!;

        window.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();

        Assert.False(panel.IsOpen);
        Assert.Single(manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Pick_WithShiftInTheAddPanel_AddsAtTheEndAsWithNoShift()
    {
        var (manager, window, addFilter) = ShowAddFilter();
        manager.Edits.AddItem(typeof(Mosaic));
        window.Click(addFilter);
        Dispatcher.UIThread.RunJobs();
        var panel = PanelAdd.Of(addFilter)!;

        window.KeyPressQwerty(PhysicalKey.ShiftLeft, RawInputModifiers.Shift);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        Dispatcher.UIThread.RunJobs();

        Assert.False(panel.IsOpen);
        Assert.Equal(2, manager.ManagerData.Items.Count);
        Assert.IsType<Mosaic>(manager.ManagerData.Items[0]);
    }

    public static TheoryData<string> Kinds => ["modifier", "modulator", "filter"];

    // Two items of the kind in a shown list, and the undo cleared.
    private (PrefabManager Manager, CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier View, UndoManager Undo) ShowTwoOf(string kind)
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();
        var (manager, type) = kind switch
        {
            "modifier" => (((Layer)factory.Create(typeof(Layer))).ModifierManager, typeof(ScaleModifier)),
            "modulator" => (((Blur)factory.Create(typeof(Blur))).ModulatorManager, typeof(FFTModulator)),
            _ => (((Composition)factory.Create(typeof(Composition))).TextureModifierManager, typeof(Blur)),
        };
        manager.Edits.AddItem(type);
        manager.Edits.AddItem(type);
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = manager, Caption = "Add" };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        return (manager, view, undo);
    }

    // The right click of a user raises ContextRequested on the header of the card.
    private static List<MenuItem> OpenEntryMenu(Card card)
    {
        var header = card.GetVisualDescendants().OfType<CMiX.UI.Entries.EntryContent>().First(entry => entry.Name == "PART_Header");
        header.RaiseEvent(new ContextRequestedEventArgs { Source = header });
        Dispatcher.UIThread.RunJobs();
        return card.ContextMenu!.Items.OfType<MenuItem>().ToList();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void RightClick_TheHeaderOfACard_OpensTheEntryMenuOfTheTreeEntryWithRenameDisabled(string kind)
    {
        var (manager, view, _) = ShowTwoOf(kind);
        var name = ((IPrefab)manager.ManagerData.Items[0]).Name.Value;

        var entries = OpenEntryMenu(Items(view)[0]);

        Assert.Equal(name, PopupTitle.GetText(Items(view)[0].ContextMenu!));
        // Only a filter card has the Save preset entry.
        var expected = new List<object> { "Duplicate", "Rename", "-", "Move Up", "Move Down", "Move to Top", "Move to Bottom", "-", "Remove" };
        if (kind == "filter")
            expected.Insert(1, "Save Preset");
        Assert.Equal(expected.ToArray(), entries.Select(entry => entry.Header).ToArray());
        Assert.False(entries.Single(entry => Equals(entry.Header, "Rename")).IsEffectivelyEnabled);
        Assert.True(entries.Single(entry => Equals(entry.Header, "Duplicate")).IsEffectivelyEnabled);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Remove_FromTheEntryMenuOfACard_RemovesTheItemAsOneUndoStep(string kind)
    {
        var (manager, view, undo) = ShowTwoOf(kind);
        var item = manager.ManagerData.Items[0];

        OpenEntryMenu(Items(view)[0]).Single(entry => Equals(entry.Header, "Remove"))
            .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.DoesNotContain(item, manager.ManagerData.Items);
        Assert.Single(Items(view));
        undo.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(item, manager.ManagerData.Items[0]);
        Assert.False(undo.CanUndo);
    }

    // Modifiers of a layer in a window with the shortcuts of the Studio.
    private sealed record KeyScreen(PrefabManager Manager, CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier View, Window Window, UndoManager Undo, ShortcutMap Shortcuts)
    {
        public Card Card(int index) => Items(View)[index];

        // A click on the title of the card gives its header the focus.
        public void Focus(int index)
        {
            var point = TitleOf(Window, Card(index));
            Window.MouseMove(point);
            Window.MouseDown(point, MouseButton.Left);
            Window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
    }

    private KeyScreen ShowModifiersWithKeys(int count)
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = ((Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer))).ModifierManager;
        for (var i = 0; i < count; i++)
            manager.Edits.AddItem(typeof(ScaleModifier));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = manager, Caption = "Add", AddContent = new Button { Content = "the panel" } };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
        CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext.SetContext(window, provider.GetRequiredService<CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext>());
        var screen = new KeyScreen(manager, view, window, provider.GetRequiredService<UndoManager>(), provider.GetRequiredService<ShortcutMap>());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        screen.Undo.Clear();
        return screen;
    }

    [AvaloniaFact]
    public void Click_TheTitleOfACard_GivesItsHeaderTheKeyboardFocus()
    {
        var screen = ShowModifiersWithKeys(2);

        screen.Focus(1);

        Assert.Same(HeaderOf(screen.Card(1)), screen.Window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public void Delete_OnAFocusedModifierCard_RemovesItAsOneUndoStep()
    {
        var screen = ShowModifiersWithKeys(2);
        var item = screen.Manager.ManagerData.Items[0];
        screen.Focus(0);
        var steps = screen.Undo.StepCount;

        screen.Window.Press(PhysicalKey.Delete);

        Assert.DoesNotContain(item, screen.Manager.ManagerData.Items);
        Assert.Equal(steps + 1, screen.Undo.StepCount);
        screen.Undo.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(item, screen.Manager.ManagerData.Items[0]);
    }

    // The tree keys of the main window wait while the focus is in the inspector, so the card gets the key and the layer of the cursor stays.
    [AvaloniaFact]
    public void Delete_OnAModifierCardInTheInspector_RemovesOnlyThatModifier()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        screen.Layer.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.LayerNode);
        screen.Tree.Selection.CursorNode = screen.LayerNode;
        var view = screen.Editor.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier>()
            .Single(list => list.DataContext == screen.Layer.ModifierManager);
        var item = screen.Layer.ModifierManager.ManagerData.Items[0];
        var point = TitleOf(screen.Window, Items(view)[0]);
        screen.Window.MouseMove(point);
        screen.Window.MouseDown(point, MouseButton.Left);
        screen.Window.MouseUp(point, MouseButton.Left);
        screen.Window.Settle();

        screen.Window.Press(PhysicalKey.Delete);

        Assert.DoesNotContain(item, screen.Layer.ModifierManager.ManagerData.Items);
        Assert.Single(screen.Layer.ModifierManager.ManagerData.Items);
        Assert.Contains(screen.Layer, ((Composition)screen.CompositionNode.Item!).LayerManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Duplicate_ACardOfTheInspector_KeepsTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var modifiers = screen.Layer.ModifierManager;
        modifiers.Edits.AddItem(typeof(ScaleModifier));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.LayerNode);
        var view = screen.Editor.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier>()
            .Single(list => list.DataContext == modifiers);

        OpenEntryMenu(Items(view)[0]).Single(entry => Equals(entry.Header, "Duplicate"))
            .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, modifiers.ManagerData.Items.Count);
        Assert.Same(screen.LayerNode, screen.Tree.Inspector.InspectedNode);
    }

    // The modifiers of the layer in the inspector of the main window. The title of the card at the index has a click.
    private sealed record InspectorCards(PanelInspectorScreen Screen, CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier View, PrefabManager Manager)
    {
        public IInputElement? Focused => Screen.Window.FocusManager!.GetFocusedElement();

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Screen.Window.Press(key, modifiers);
            Screen.Window.Settle();
        }

        public void AssertFocusOnTheSelectedCard()
        {
            var card = Assert.Single(Items(View), card => card.IsSelected);
            Assert.Same(Manager.SelectedItem, card.DataContext);
            Assert.Same(HeaderOf(card), Focused);
        }
    }

    private InspectorCards ShowInspectorCards(int count, int clicked)
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = screen.Layer.ModifierManager;
        for (var i = 0; i < count; i++)
            manager.Edits.AddItem(typeof(ScaleModifier));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.LayerNode);
        var view = screen.Editor.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier>()
            .Single(list => list.DataContext == manager);
        screen.Window.Click(TitleOf(screen.Window, Items(view)[clicked]));
        screen.Window.Settle();
        return new InspectorCards(screen, view, manager);
    }

    [AvaloniaFact]
    public void Delete_ACardTwoTimes_RemovesTwoCards()
    {
        var cards = ShowInspectorCards(3, clicked: 1);
        var last = cards.Manager.ManagerData.Items[2];

        cards.Press(PhysicalKey.Delete);
        cards.AssertFocusOnTheSelectedCard();
        cards.Press(PhysicalKey.Delete);

        Assert.Same(last, Assert.Single(cards.Manager.ManagerData.Items));
        cards.AssertFocusOnTheSelectedCard();
    }

    [AvaloniaFact]
    public void Undo_AfterDeleteOfACard_Works()
    {
        var cards = ShowInspectorCards(2, clicked: 1);
        var item = cards.Manager.ManagerData.Items[1];
        cards.Press(PhysicalKey.Delete);
        Assert.DoesNotContain(item, cards.Manager.ManagerData.Items);

        cards.Press(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Same(item, cards.Manager.ManagerData.Items[1]);
        cards.AssertFocusOnTheSelectedCard();

        cards.Press(PhysicalKey.D, RawInputModifiers.Shift);
        Assert.Equal(3, cards.Manager.ManagerData.Items.Count);
    }

    [AvaloniaFact]
    public void Duplicate_ACard_FocusesTheCopy()
    {
        var cards = ShowInspectorCards(2, clicked: 0);

        for (var i = 1; i <= 2; i++)
        {
            cards.Press(PhysicalKey.D, RawInputModifiers.Shift);

            Assert.Same(cards.Manager.ManagerData.Items[i], cards.Manager.SelectedItem);
            cards.AssertFocusOnTheSelectedCard();
        }
    }

    [AvaloniaFact]
    public void Press_AltDownThenDeleteAfterTheTriangle_ActOnThatCard()
    {
        var cards = ShowInspectorCards(4, clicked: 3);
        var items = cards.Manager.ManagerData.Items.ToArray();
        cards.Screen.Window.Click(TriangleOf(cards.Screen.Window, Items(cards.View)[0]));
        Assert.Same(HeaderOf(Items(cards.View)[0]), cards.Focused);

        cards.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Assert.Equal([items[1], items[0], items[2], items[3]], cards.Manager.ManagerData.Items);
        cards.Press(PhysicalKey.Delete);

        Assert.Equal([items[1], items[2], items[3]], cards.Manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Duplicate_FromTheMenuOfACard_FocusesTheCopy()
    {
        var cards = ShowInspectorCards(2, clicked: 0);
        var window = cards.Screen.Window;
        window.RightClick(TitleOf(window, Items(cards.View)[1]));
        window.Settle();

        Items(cards.View)[1].ContextMenu!.Items.OfType<MenuItem>().Single(entry => Equals(entry.Header, "Duplicate"))
            .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Items(cards.View)[1].ContextMenu!.Close();
        window.Settle();

        Assert.Same(cards.Manager.ManagerData.Items[2], cards.Manager.SelectedItem);
        cards.AssertFocusOnTheSelectedCard();
    }

    [AvaloniaFact]
    public void Delete_TheLastCard_FocusesTheAddButton()
    {
        var cards = ShowInspectorCards(1, clicked: 0);

        cards.Press(PhysicalKey.Delete);

        Assert.Empty(cards.Manager.ManagerData.Items);
        var list = cards.View.FindControl<ListCard>("cards")!;
        Control[] addControls = [list.FindControl<ToggleButtonPopup>("addToggle")!, list.FindControl<Button>("addRequestButton")!];
        Assert.Same(addControls.Single(control => control.IsVisible), cards.Focused);

        cards.Press(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Single(cards.Manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void ShiftD_OnAFocusedModifierCard_DuplicatesItAfterItself()
    {
        var screen = ShowModifiersWithKeys(2);
        var first = screen.Manager.ManagerData.Items[0];
        var second = screen.Manager.ManagerData.Items[1];
        screen.Focus(0);

        screen.Window.Press(PhysicalKey.D, RawInputModifiers.Shift);

        Assert.Equal(3, screen.Manager.ManagerData.Items.Count);
        Assert.Same(first, screen.Manager.ManagerData.Items[0]);
        Assert.IsType<ScaleModifier>(screen.Manager.ManagerData.Items[1]);
        Assert.Same(second, screen.Manager.ManagerData.Items[2]);
    }

    [AvaloniaFact]
    public void AltUpAndAltDown_OnAFocusedModifierCard_MoveItAndStopAtTheEnds()
    {
        var screen = ShowModifiersWithKeys(2);
        var first = screen.Manager.ManagerData.Items[0];

        screen.Focus(0);
        var steps = screen.Undo.StepCount;
        screen.Window.Press(PhysicalKey.ArrowUp, RawInputModifiers.Alt);
        Assert.Same(first, screen.Manager.ManagerData.Items[0]);
        Assert.Equal(steps, screen.Undo.StepCount);

        screen.Window.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Assert.Same(first, screen.Manager.ManagerData.Items[1]);

        screen.Focus(1);
        screen.Window.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Assert.Same(first, screen.Manager.ManagerData.Items[1]);

        screen.Window.Press(PhysicalKey.ArrowUp, RawInputModifiers.Alt);
        Assert.Same(first, screen.Manager.ManagerData.Items[0]);
    }

    [AvaloniaFact]
    public void KeyDown_CtrlAltUpOnTheHeader_MovesTheCardToTheTop()
    {
        var screen = ShowModifiersWithKeys(3);
        var last = screen.Manager.ManagerData.Items[2];
        screen.Focus(2);
        var steps = screen.Undo.StepCount;

        screen.Window.Press(PhysicalKey.ArrowUp, RawInputModifiers.Control | RawInputModifiers.Alt);

        Assert.Same(last, screen.Manager.ManagerData.Items[0]);
        Assert.Equal(steps + 1, screen.Undo.StepCount);
    }

    [AvaloniaFact]
    public void CtrlR_OnAFocusedModifierCard_DoesNothing()
    {
        var screen = ShowModifiersWithKeys(1);
        screen.Focus(0);
        var steps = screen.Undo.StepCount;

        screen.Window.Press(PhysicalKey.R, RawInputModifiers.Control);

        Assert.All(screen.Card(0).GetVisualDescendants().OfType<TextBoxEditable>(), box => Assert.False(box.IsEditing));
        Assert.Equal(steps, screen.Undo.StepCount);
    }

    [AvaloniaFact]
    public void Delete_InAValueBoxOfACard_DoesNotRemoveTheCard()
    {
        var screen = ShowModifiersWithKeys(1);
        var card = screen.Card(0);
        card.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
        var value = card.GetVisualDescendants().OfType<NumericInput>().First(input => input.IsEffectivelyEnabled);
        value.IsEditing = true;
        screen.Window.Settle();
        var box = value.GetVisualDescendants().OfType<TextBox>().First();
        box.Focus();
        Assert.True(box.IsFocused);

        screen.Window.Press(PhysicalKey.Delete);

        Assert.Single(screen.Manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void ShiftA_OnAFocusedModifierCard_OpensTheAddPopupOfTheList()
    {
        var screen = ShowModifiersWithKeys(1);
        var add = screen.View.FindControl<ListCard>("cards")!.FindControl<ToggleButtonPopup>("addToggle")!;
        var popup = add.GetLogicalDescendants().OfType<Popup>().Single();
        screen.Focus(0);

        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);

        Assert.True(popup.IsOpen);
    }

    [AvaloniaFact]
    public void RightClick_AModifierCard_ShowsTheShortcutsOfTheMapInItsMenu()
    {
        var screen = ShowModifiersWithKeys(2);

        var entries = OpenEntryMenu(screen.Card(0));

        MenuItem Entry(string header) => entries.Single(entry => Equals(entry.Header, header));
        Assert.Equal(screen.Shortcuts["List.Remove"], Entry("Remove").InputGesture);
        Assert.Equal(screen.Shortcuts["List.Duplicate"], Entry("Duplicate").InputGesture);
        Assert.Equal(screen.Shortcuts["List.MoveDown"], Entry("Move Down").InputGesture);
        Assert.NotNull(Entry("Remove").InputGesture);
    }
}
