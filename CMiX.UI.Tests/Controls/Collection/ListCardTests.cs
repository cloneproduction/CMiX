using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Drag;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection
{
    // ListCard shows its items with the template of the application, and an add button under them.
    public class ListCardTests
    {
        private sealed class Model
        {
            public string Name => "model name";
        }

        private sealed class FakeReorder : IReorderTarget
        {
            public bool DragHandleIsPressed { get; set; }
            public bool CanDrop(int sourceIndex, int insertIndex) => true;
            public void Dropped(int sourceIndex, int insertIndex) { }
        }

        private static (Window window, ListCard list) Show(ListCard list) => (TestWindow.Show(list, 400, 500), list);

        private static ListCard NewList(IEnumerable<string>? items = null)
        {
            return new ListCard
            {
                ItemsSource = items ?? new[] { "one", "two", "three" },
                ItemTemplate = new FuncDataTemplate<string>((text, _) => new Card { Title = text }),
                AddCaption = "Add",
                AddContent = new Panel()
            };
        }

        private static ToggleButtonPopup AddToggleOf(ListCard list) => list.FindControl<ToggleButtonPopup>("addToggle")!;

        [AvaloniaFact]
        public void Show_TheSource_ShowsOneItemForEachItemWithTheTemplate()
        {
            var (_, list) = Show(NewList());

            var titles = list.GetVisualDescendants().OfType<Card>().Select(p => p.Title).ToList();

            Assert.Equal(new[] { "one", "two", "three" }, titles);
        }

        [AvaloniaFact]
        public void ItemsSource_AChange_IsShown()
        {
            var source = new ObservableCollection<string> { "one" };
            var (_, list) = Show(NewList(source));

            source.Add("two");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, list.GetVisualDescendants().OfType<Card>().Count());
        }

        [AvaloniaFact]
        public void CardPrepared_ANewItem_IsRaisedWithItsCard()
        {
            var source = new ObservableCollection<string> { "one" };
            var (_, list) = Show(NewList(source));
            var prepared = new List<Control>();
            list.CardPrepared += (_, card) => prepared.Add(card);

            source.Add("two");
            Dispatcher.UIThread.RunJobs();

            var card = Assert.Single(prepared);
            Assert.Same(list.GetVisualDescendants().OfType<Card>().Single(p => p.Title == "two"), card);
        }

        [AvaloniaFact]
        public void AddButton_Show_SitsAboveTheItems()
        {
            var (_, list) = Show(NewList());

            var toggle = AddToggleOf(list);
            var firstItem = list.GetVisualDescendants().OfType<Card>().First();

            Assert.True(toggle.TranslatePoint(new Point(0, toggle.Bounds.Height), list)!.Value.Y <= firstItem.TranslatePoint(new Point(0, 0), list)!.Value.Y);
        }

        [AvaloniaFact]
        public void AddButton_Show_HasThePlusAtTheLeftAndTheKindIconAndTheCaptionInTheMiddle()
        {
            var list = NewList();
            list.AddCaption = "Add Modulator";
            list.AddIconKey = "Modulator";
            Show(list);

            var toggle = AddToggleOf(list);
            var icons = toggle.GetVisualDescendants().OfType<AppIcon>().Where(icon => icon.IsEffectivelyVisible).ToList();
            var caption = toggle.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Add Modulator");
            double Left(Visual part) => part.TranslatePoint(new Point(0, 0), toggle)!.Value.X;
            double Right(Visual part) => part.TranslatePoint(new Point(part.Bounds.Width, 0), toggle)!.Value.X;
            var padding = (Thickness)Application.Current!.FindResource("PaddingContent")!;
            var gap = (double)Application.Current!.FindResource("SpacingContent")!;

            Assert.Equal(new[] { "Add", "Modulator" }, icons.Select(icon => icon.IconKey));
            Assert.Equal(padding.Left, Left(icons[0]), 1);
            Assert.Equal(gap, Left(caption) - Right(icons[1]), 1);
            var spaceLeft = Left(icons[1]) - Right(icons[0]) - gap;
            var spaceRight = toggle.Bounds.Width - padding.Right - Right(caption);
            Assert.True(spaceLeft > gap);
            Assert.Equal(spaceLeft, spaceRight, 1);
            Assert.Equal("Add Modulator", ToolTip.GetTip(AddToggleOf(list)));
        }

        [AvaloniaFact]
        public void AddButton_ShowWithoutAnIconKey_HasOnlyThePlusBeforeTheCaption()
        {
            var (_, list) = Show(NewList());

            var icons = AddToggleOf(list).GetVisualDescendants().OfType<AppIcon>().Where(icon => icon.IsEffectivelyVisible).ToList();

            Assert.Equal("Add", Assert.Single(icons).IconKey);
        }

        [AvaloniaFact]
        public void AddButton_Show_HasThePlusAtTheActionOpacity()
        {
            var (_, list) = Show(NewList());

            var plus = AddToggleOf(list).GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IconKey == "Add");

            Assert.Equal(Tokens.Get<double>("OpacityIconAction"), plus.Opacity);
        }

        [AvaloniaFact]
        public void AddButton_PointerOver_ShowsThePlusAtFullOpacity()
        {
            var (window, list) = Show(NewList());
            var toggle = AddToggleOf(list);
            var plus = toggle.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IconKey == "Add");

            PointerInput.Move(window, PointerInput.CenterOf(window, toggle));

            Assert.Equal(1, plus.Opacity);
        }

        [AvaloniaFact]
        public void AddButton_Click_OpensThePopupWithTheAddContent()
        {
            var panel = new Button { Content = "the panel" };
            var list = NewList();
            list.AddContent = panel;
            Show(list);
            var toggle = AddToggleOf(list);
            var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();
            Assert.False(popup.IsOpen);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.Same(panel, ((ContentControl)popup.Child!).Content);
        }

        [AvaloniaFact]
        public void AddCommand_Set_ShowsAButtonThatRunsItAndHidesTheToggle()
        {
            object? received = null;
            var list = NewList();
            list.AddCommand = new RelayCommand<object?>(parameter => received = parameter);
            list.AddCommandParameter = "the kind";
            var (window, _) = Show(list);
            var button = list.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "addButton");
            Assert.True(button.IsVisible);
            Assert.Equal("Add", ToolTip.GetTip(button));
            Assert.IsType<AppIcon>(button.Content);
            Assert.False(AddToggleOf(list).IsVisible);

            PointerInput.Click(window, button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value);

            Assert.Equal("the kind", received);
        }

        [AvaloniaFact]
        public void PressAddButton_WithoutAddCommand_OpensThePopup()
        {
            var list = NewList();
            list.AddContent = new Button { Content = "the panel" };
            Show(list);
            var popup = AddToggleOf(list).GetLogicalDescendants().OfType<Popup>().Single();

            list.PressAddButton();
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
        }

        [AvaloniaFact]
        public void PressAddButton_WithAddCommand_RunsItWithItsParameter()
        {
            object? received = null;
            var list = NewList();
            list.AddCommand = new RelayCommand<object?>(parameter => received = parameter);
            list.AddCommandParameter = "the kind";
            Show(list);

            list.PressAddButton();

            Assert.Equal("the kind", received);
        }

        [AvaloniaFact]
        public void AddCommand_NotSet_ShowsTheToggleAndNoButton()
        {
            var (_, list) = Show(NewList());

            var button = list.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "addButton");

            Assert.True(AddToggleOf(list).IsVisible);
            Assert.False(button.IsVisible);
        }

        [AvaloniaFact]
        public void Press_OnTheAddButtonWithNoAddContent_RaisesAddRequested()
        {
            var list = NewList();
            list.AddContent = null;
            var (window, _) = Show(list);
            var button = list.FindControl<Button>("addRequestButton")!;
            object? source = null;
            list.AddRequested += (_, e) => source = e.Source;
            Assert.True(button.IsVisible);
            Assert.False(AddToggleOf(list).IsVisible);
            Assert.Equal("Add", ToolTip.GetTip(button));

            PointerInput.Press(window, button, MouseButton.Left);

            Assert.Same(button, source);
        }

        [AvaloniaFact]
        public void AddButton_Show_HasTheThemeToggleButtonPopupSurface()
        {
            var (_, list) = Show(NewList());

            Assert.Same(Tokens.Theme("ToggleButtonPopupSurface"), AddToggleOf(list).Theme);
        }

        [AvaloniaFact]
        public void TheAddContent_GetsItsBindings_BeforeThePopupOpens()
        {
            var panel = new Button();
            panel.Bind(ContentControl.ContentProperty, new Binding("Name"));
            var list = NewList();
            list.DataContext = new Model();
            list.AddContent = panel;
            Show(list);

            Assert.Equal("model name", panel.Content);
        }

        [AvaloniaFact]
        public void ReorderTarget_Set_ReachesTheListOfItems()
        {
            var reorder = new FakeReorder();
            var list = NewList();
            list.ReorderTarget = reorder;
            Show(list);

            var items = list.GetVisualDescendants().OfType<ItemsControl>().Single();

            Assert.Same(reorder, ListBoxReorder.GetTarget(items));
        }

        [AvaloniaFact]
        public void ReorderTarget_NotSet_LeavesTheListWithoutOne()
        {
            var (_, list) = Show(NewList());

            Assert.Null(ListBoxReorder.GetTarget(list.GetVisualDescendants().OfType<ItemsControl>().Single()));
        }

        private static Card CardOf(ListCard list, string title) =>
            list.GetVisualDescendants().OfType<Card>().Single(p => p.Title == title);

        private static List<string> SelectedTitles(ListCard list) =>
            list.GetVisualDescendants().OfType<Card>().Where(p => p.IsSelected).Select(p => p.Title).ToList();

        private static void ClickName(Window window, Card card)
        {
            var name = card.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == card.Title);
            PointerInput.Click(window, name.TranslatePoint(new Point(2, 2), window)!.Value);
        }

        [AvaloniaFact]
        public void SelectedItem_Set_SelectsOnlyTheCardOfThatItem()
        {
            var (_, list) = Show(NewList());
            Assert.Empty(SelectedTitles(list));

            list.SelectedItem = "two";
            Assert.Equal(new[] { "two" }, SelectedTitles(list));

            list.SelectedItem = "three";
            Assert.Equal(new[] { "three" }, SelectedTitles(list));

            list.SelectedItem = null;
            Assert.Empty(SelectedTitles(list));
        }

        [AvaloniaFact]
        public void ItemsSource_ANewItemThatIsSelected_GetsASelectedCard()
        {
            var source = new ObservableCollection<string> { "one" };
            var list = NewList(source);
            list.SelectedItem = "two";
            Show(list);
            Assert.Empty(SelectedTitles(list));

            source.Add("two");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "two" }, SelectedTitles(list));
        }

        [AvaloniaFact]
        public void Click_TheNameOfACard_SetsSelectedItemAndKeepsTheBinding()
        {
            var holder = new SelectionHolder { Selected = "one" };
            var list = NewList();
            list.DataContext = holder;
            list.Bind(ListCard.SelectedItemProperty, new Binding(nameof(SelectionHolder.Selected)));
            var (window, _) = Show(list);
            Assert.Equal(new[] { "one" }, SelectedTitles(list));

            ClickName(window, CardOf(list, "three"));

            Assert.Equal("three", list.SelectedItem);
            Assert.Equal("three", holder.Selected);
            Assert.Equal(new[] { "three" }, SelectedTitles(list));

            holder.Selected = "two";
            Assert.Equal(new[] { "two" }, SelectedTitles(list));
        }

        [AvaloniaFact]
        public void Click_TheNameOfACardInTheBodyOfACard_LeavesSelectedItem()
        {
            var list = new ListCard
            {
                ItemsSource = new[] { "outer" },
                ItemTemplate = new FuncDataTemplate<string>((text, _) =>
                    new Card { Title = text, IsExpanded = true, Content = new Card { Title = "inner" } }),
                SelectedItem = "other"
            };
            var (window, _) = Show(list);

            ClickName(window, CardOf(list, "inner"));

            Assert.Equal("other", list.SelectedItem);
            Assert.Empty(SelectedTitles(list));
        }

        private static Rect BoxOf(Window window, Control control) =>
            new(control.TranslatePoint(new Point(0, 0), window)!.Value, control.Bounds.Size);

        private static Border HeaderBoxOf(Card card) =>
            card.GetVisualDescendants().OfType<Border>().First(b => b.Name == "mainBorder" && b.TemplatedParent is ToggleButton);

        private static void PressAndRelease(Window window, Point point, Action whilePressed)
        {
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            whilePressed();
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Cards_TwoCards_AreSpacingMDApart()
        {
            var (window, list) = Show(NewList());

            var upper = BoxOf(window, CardOf(list, "one"));
            var lower = BoxOf(window, CardOf(list, "two"));

            Assert.Equal(Tokens.Get<double>("SpacingMD"), lower.Top - upper.Bottom, 3);
        }

        [AvaloniaFact]
        public void AddButton_AboveTheFirstCard_IsSpacingMDAboveIt()
        {
            var (window, list) = Show(NewList());
            var toggle = AddToggleOf(list);

            var firstCard = BoxOf(window, CardOf(list, "one"));
            var add = BoxOf(window, toggle);

            Assert.Equal(Tokens.Get<double>("SpacingMD"), firstCard.Top - add.Bottom, 3);
        }

        [AvaloniaFact]
        public void Cards_TheHeaderBox_KeepsTheTopAndTheHeightOfTheCard()
        {
            var (window, list) = Show(NewList());
            var card = CardOf(list, "two");

            var header = BoxOf(window, HeaderBoxOf(card));
            var box = BoxOf(window, card);

            Assert.Equal(box.Top, header.Top, 3);
            Assert.Equal(Tokens.EntryHeight, header.Height, 3);
            Assert.Equal(Tokens.EntryHeight, box.Height, 3);
        }

        [AvaloniaFact]
        public void Press_InTheGapAboveACard_SelectsItAndSetsDragHandleIsPressed()
        {
            var (window, list) = Show(NewList());
            var card = CardOf(list, "two");
            var box = BoxOf(window, card);
            var pressed = false;

            PressAndRelease(window, new Point(box.Center.X, box.Top - 0.5), () => pressed = card.DragHandleIsPressed);

            Assert.True(pressed);
            Assert.Equal("two", list.SelectedItem);
        }

        [AvaloniaFact]
        public void Press_InTheGapBelowAClosedCard_SelectsIt()
        {
            var (window, list) = Show(NewList());
            var box = BoxOf(window, CardOf(list, "one"));

            PressAndRelease(window, new Point(box.Center.X, box.Bottom + 0.5), () => { });

            Assert.Equal("one", list.SelectedItem);
        }

        private sealed class SelectionHolder : ObservableObject
        {
            private object? selected;

            public object? Selected
            {
                get => selected;
                set => SetProperty(ref selected, value);
            }
        }
    }
}
