using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Drag;
using CMiX.UI.Entries;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // Card is an item of a list. It reads only its own properties, and its default theme
    // is the collapsible look with an eye and a close button. A press on the header follows EntryPressRules.
    public class CardTests
    {
        private static (Window window, Card item) Show(Card? item = null)
        {
            item ??= new Card { Title = "Grid", Content = new TextBlock { Text = "body" } };
            return (TestWindow.Show(new StackPanel { Children = { item } }, 400, 300), item);
        }

        private static Expander ExpanderOf(Card item) => item.GetVisualDescendants().OfType<Expander>().Single();

        private static Button ButtonWithIcon(Card item, string iconKey) =>
            item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey == iconKey).GetVisualAncestors().OfType<Button>().First();

        private static ToggleButton EyeOf(Card item) =>
            item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey is "Visible" or "NotVisible")
                .GetVisualAncestors().OfType<ToggleButton>().First();

        private static double LeftOf(Control control, Control relativeTo) => control.TranslatePoint(new Point(0, 0), relativeTo)!.Value.X;

        [AvaloniaFact]
        public void Show_ATitle_ShowsItInTheHeader()
        {
            var (_, item) = Show();

            Assert.Contains(item.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Grid");
        }

        [AvaloniaFact]
        public void IsExpanded_OnAndOff_ShowsAndHidesTheBody()
        {
            var (_, item) = Show();
            bool BodyIsVisible() => item.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "body" && t.IsEffectivelyVisible);

            Assert.False(BodyIsVisible());

            item.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(BodyIsVisible());
        }

        [AvaloniaFact]
        public void TheExpander_AndThePanel_FollowEachOther()
        {
            var (_, item) = Show();

            ExpanderOf(item).IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(item.IsExpanded);

            item.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(ExpanderOf(item).IsExpanded);
        }

        [AvaloniaFact]
        public void TheEye_FollowsIsChecked_AndWritesIt()
        {
            var (window, item) = Show();
            var eye = EyeOf(item);

            item.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(eye.IsChecked);

            PointerInput.Click(window, eye, MouseButton.Left);
            Assert.False(item.IsChecked);
        }

        [AvaloniaFact]
        public void CloseButton_Click_RunsTheCommandWithItsParameter()
        {
            object? received = null;
            var item = new Card
            {
                Title = "Grid",
                CloseCommand = new RelayCommand<object?>(p => received = p),
                CloseCommandParameter = "the item"
            };
            var (window, _) = Show(item);

            PointerInput.Click(window, ButtonWithIcon(item, "Close"), MouseButton.Left);

            Assert.Equal("the item", received);
        }

        [AvaloniaFact]
        public void Show_TheDefaultTheme_HasNoDragHandle()
        {
            var (_, item) = Show();

            Assert.DoesNotContain(item.GetVisualDescendants().OfType<AppIcon>(), icon => icon.IconKey == "DragHandle");
        }

        [AvaloniaFact]
        public void TheHeaderButtons_AreInTheOldOrder_EyeThenClose()
        {
            var (_, item) = Show();

            var eye = LeftOf(EyeOf(item), item);
            var close = LeftOf(ButtonWithIcon(item, "Close"), item);

            Assert.True(eye < close, $"eye {eye}, close {close}");
        }

        private static ToggleButton HeaderOf(Card item) =>
            item.GetVisualDescendants().OfType<ToggleButton>().Single(t => t.Name == "PART_toggle");

        private static TextBlock NameOf(Card item) =>
            item.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == item.Title);

        [AvaloniaFact]
        public void IsInHeader_TheNameTheEyeAndTheBody_IsTrueOnlyInTheHeader()
        {
            var (_, item) = Show();
            item.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            var body = item.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "body");

            Assert.True(item.IsInHeader(HeaderOf(item)));
            Assert.True(item.IsInHeader(NameOf(item)));
            Assert.True(item.IsInHeader(EyeOf(item)));
            Assert.False(item.IsInHeader(body));
            Assert.False(item.IsInHeader(item));
        }

        [AvaloniaFact]
        public void TheHeader_IsAnEntryContent_ChevronTitleEyeClose()
        {
            var (_, item) = Show();
            var header = HeaderOf(item);
            var entry = Assert.IsType<EntryContent>(header.Content);
            var buttons = Assert.IsType<StackPanelIcons>(entry.Toggles);
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single(found => found.IsVisible);

            Assert.True(entry.IsReadOnly);
            Assert.Equal(item.Title, entry.NameBox!.Text);
            Assert.Equal(new Control[] { EyeOf(item), ButtonWithIcon(item, "Close") }, buttons.Children);
            Assert.Equal(2, header.GetVisualDescendants().OfType<Button>().Count());
            var lefts = new Control[] { chevron, NameOf(item), EyeOf(item), ButtonWithIcon(item, "Close") }
                .Select(control => LeftOf(control, header)).ToList();
            Assert.Equal(lefts.OrderBy(left => left), lefts);
            Assert.Equal(lefts.Count, lefts.Distinct().Count());
        }

        [AvaloniaFact]
        public void IconKey_Set_ShowsTheIconWithTheBrushInTheHeader()
        {
            var item = new Card { Title = "Grid", IconKey = "Close", IconBrush = Brushes.Crimson };
            Show(item);
            var icon = Parts.Find<AppIcon>(HeaderOf(item), "PART_KindIcon");

            Assert.True(icon.IsEffectivelyVisible);
            Assert.Equal("Close", icon.IconKey);
            Assert.Same(Brushes.Crimson, icon.Foreground);
        }

        private static EntryContent ShowCard(Card item)
        {
            item.Title = "Grid";
            item.IconKey = "Close";
            item.IconBrush = Brushes.Crimson;
            Show(item);
            return Parts.Find<EntryContent>(item, "PART_Header");
        }

        [AvaloniaFact]
        public void IsChecked_AVisibleCard_HasTheKindIconAndTheTextOfTheHeader()
        {
            var entry = ShowCard(new Card { IsChecked = false });
            var icon = Parts.Find<AppIcon>(entry, "PART_KindIcon");

            Assert.False(IconState.GetIsMuted(icon));
            Assert.Same(Brushes.Crimson, icon.Foreground);
            Assert.Same(entry.Foreground, entry.NameBox!.Foreground);
            Assert.NotEqual(Tokens.Color("TextMutedBrush"), ((ISolidColorBrush)entry.NameBox.Foreground!).Color);
        }

        [AvaloniaFact]
        public void IsChecked_AHiddenCard_HasTheMutedNameAndTheMutedIcon()
        {
            var entry = ShowCard(new Card { IsChecked = true });
            var icon = Parts.Find<AppIcon>(entry, "PART_KindIcon");

            Assert.True(IconState.GetIsMuted(icon));
            Assert.Equal(Tokens.Color("IconMutedBrush"), ((ISolidColorBrush)icon.Foreground!).Color);
            Assert.Equal(Tokens.Color("TextMutedBrush"), ((ISolidColorBrush)entry.NameBox!.Foreground!).Color);
        }

        [AvaloniaFact]
        public void IsListHidden_AVisibleCardInAHiddenList_HasTheMutedNameAndKeepsItsEye()
        {
            var item = new Card { IsChecked = false, IsListHidden = true };
            var entry = ShowCard(item);
            var icon = Parts.Find<AppIcon>(entry, "PART_KindIcon");
            var eye = Parts.Find<StackPanelIcons>(entry, "PART_Toggles").GetVisualDescendants().OfType<ToggleButton>().Single();

            Assert.True(IconState.GetIsMuted(icon));
            Assert.Equal(Tokens.Color("TextMutedBrush"), ((ISolidColorBrush)entry.NameBox!.Foreground!).Color);
            Assert.False(eye.IsChecked);
            Assert.False(item.IsChecked);
        }

        [AvaloniaFact]
        public void IsListHidden_True_FadesTheEyeAlsoUnderThePointerAndTheEyeStillWorks()
        {
            var item = new Card { Title = "Grid", IsListHidden = true, CloseCommand = new RelayCommand(() => { }) };
            var (window, _) = Show(item);
            var eye = EyeOf(item);
            var eyeIcon = Parts.Find<AppIcon>(eye, "icon");

            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), eyeIcon.Opacity);

            window.MouseMove(CenterIn(window, eye));
            Dispatcher.UIThread.RunJobs();
            Assert.True(eye.IsPointerOver);
            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), eyeIcon.Opacity);

            PointerInput.Click(window, CenterIn(window, eye));
            Assert.True(item.IsChecked);
            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), eyeIcon.Opacity);
            Assert.NotEqual(Tokens.Get<double>("OpacityDisabled"), item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey == "Close").Opacity);
        }

        [AvaloniaFact]
        public void IsListHidden_False_KeepsTheNormalOpacityOfTheEye()
        {
            var (_, item) = Show(new Card { Title = "Grid", IsListHidden = false });

            Assert.Equal(Tokens.Get<double>("OpacityIconAction"), Parts.Find<AppIcon>(EyeOf(item), "icon").Opacity);
        }

        [AvaloniaFact]
        public void Show_NoIconKey_HidesTheKindIconAndKeepsTheChevronBox()
        {
            var (_, item) = Show();

            Assert.False(Parts.Find<AppIcon>(HeaderOf(item), "PART_KindIcon").IsVisible);
            Assert.True(Parts.Find<Panel>(HeaderOf(item), "PART_Disclosure").IsVisible);
        }

        [AvaloniaFact]
        public void IsNameEditable_False_KeepsTheNameReadOnly()
        {
            var (_, item) = Show();
            var header = Parts.Find<EntryContent>(item, "PART_Header");

            header.StartRename();
            Dispatcher.UIThread.RunJobs();

            Assert.True(header.IsReadOnly);
            Assert.False(header.NameBox!.IsEditing);
        }

        [AvaloniaFact]
        public void IsNameEditable_True_LetsTheNameRename()
        {
            var (_, item) = Show(new Card { Title = "Grid", IsNameEditable = true });
            var header = Parts.Find<EntryContent>(item, "PART_Header");

            header.StartRename();
            Dispatcher.UIThread.RunJobs();

            Assert.False(header.IsReadOnly);
            Assert.True(header.NameBox!.IsEditing);
        }

        [AvaloniaFact]
        public void Title_AnEditInTheNameBox_WritesTheTitle()
        {
            var (_, item) = Show();
            var header = Parts.Find<EntryContent>(item, "PART_Header");

            header.NameBox!.Text = "Renamed";
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Renamed", item.Title);
        }

        private static (Window window, Card selected, Card other) ShowTwo()
        {
            var selected = new Card { Title = "Blur", IsSelected = true };
            var other = new Card { Title = "Grid" };
            var window = TestWindow.Show(new StackPanel { Margin = new Thickness(10), Children = { selected, other } }, 400, 300);
            return (window, selected, other);
        }

        [AvaloniaFact]
        public void IsSelected_OnOneItem_SetsTheSelectedPseudoClassOnlyOnThatItem()
        {
            var (_, selected, other) = ShowTwo();

            Assert.True(selected.Classes.Contains(":selected"));
            Assert.False(other.Classes.Contains(":selected"));

            other.IsSelected = true;
            selected.IsSelected = false;
            Dispatcher.UIThread.RunJobs();

            Assert.False(selected.Classes.Contains(":selected"));
            Assert.True(other.Classes.Contains(":selected"));
        }

        [AvaloniaFact]
        public void IsSelected_TheEye_KeepsTheColourOfAnItemThatIsNotSelected()
        {
            var (_, selected, other) = ShowTwo();
            Color Eye(Card item) => ((ISolidColorBrush)EyeOf(item).Foreground!).Color;

            Assert.Equal(Eye(other), Eye(selected));
        }

        private static Color HeaderFill(Card item) =>
            Assert.IsAssignableFrom<ISolidColorBrush>(
                HeaderOf(item).GetVisualDescendants().OfType<BorderPositioned>().Single(part => part.Name == "mainBorder").Background).Color;

        [AvaloniaFact]
        public void IsSelected_AClosedCard_FillsTheHeaderWithTheSelectedFill()
        {
            var (_, selected, other) = ShowTwo();

            Assert.Equal(Tokens.Color("EntrySelectedBrush"), HeaderFill(selected));
            Assert.Equal(Colors.Transparent, HeaderFill(other));
        }

        [AvaloniaFact]
        public void IsSelected_AnOpenCard_FillsOnlyTheHeader()
        {
            var (_, selected, _) = ShowTwo();
            selected.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("EntrySelectedBrush"), HeaderFill(selected));
            Assert.Single(selected.GetVisualDescendants().OfType<BorderPositioned>(), part => part.Name == "mainBorder" && part.Background is ISolidColorBrush { Color: var color } && color == Tokens.Color("EntrySelectedBrush"));
        }

        private static List<object?> HeaderClicks(params Card[] items)
        {
            var sources = new List<object?>();
            foreach (var item in items)
            {
                item.HeaderClicked += (_, e) =>
                {
                    if (ReferenceEquals(e.Source, item))
                        sources.Add(item.Title);
                };
            }
            return sources;
        }

        private static Point CenterIn(Window window, Control control) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

        private static Point OnTheName(Window window, Card item) => NameOf(item).TranslatePoint(new Point(2, NameOf(item).Bounds.Height / 2), window)!.Value;

        // A point of the header between the end of the title and the eye.
        private static Point OnTheEmptyArea(Window window, Card item)
        {
            var header = HeaderOf(item);
            var eye = EyeOf(item).TranslatePoint(new Point(0, 0), header)!.Value.X;
            return header.TranslatePoint(new Point(eye - 10, header.Bounds.Height / 2), window)!.Value;
        }

        private static Point OnTheTriangle(Window window, Card item) => CenterIn(window, HeaderOf(item).GetVisualDescendants().OfType<Chevron>().Single(chevron => chevron.IsVisible));

        [AvaloniaFact]
        public void Click_TheName_RaisesHeaderClickedAndKeepsTheCardClosed()
        {
            var item = new Card { Title = "Grid" };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, OnTheName(window, item));

            Assert.Equal(new object?[] { "Grid" }, clicks);
            Assert.False(item.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheNameOfAnOpenCard_KeepsItOpen()
        {
            var item = new Card { Title = "Grid", IsExpanded = true };
            var (window, _) = Show(item);

            PointerInput.Click(window, OnTheName(window, item));

            Assert.True(item.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheEmptyArea_RaisesHeaderClickedAndOpensAndClosesTheCard()
        {
            var item = new Card { Title = "Grid" };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, OnTheEmptyArea(window, item));
            Assert.True(item.IsExpanded);

            PointerInput.Click(window, OnTheEmptyArea(window, item));

            Assert.False(item.IsExpanded);
            Assert.Equal(new object?[] { "Grid", "Grid" }, clicks);
        }

        [AvaloniaFact]
        public void Click_TheTriangle_OpensAndClosesTheCardAndRaisesNoHeaderClicked()
        {
            var item = new Card { Title = "Grid" };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, OnTheTriangle(window, item));
            Assert.True(item.IsExpanded);

            PointerInput.Click(window, OnTheTriangle(window, item));

            Assert.False(item.IsExpanded);
            Assert.Empty(clicks);
        }

        [AvaloniaFact]
        public void Click_TheNameThenTheEye_TheEyeStillWorks()
        {
            var item = new Card { Title = "Grid", IsChecked = true };
            var (window, _) = Show(item);

            PointerInput.Click(window, OnTheName(window, item));
            PointerInput.Click(window, CenterIn(window, EyeOf(item)));

            Assert.False(item.IsChecked);
        }

        [AvaloniaFact]
        public void Press_TheNameOrTheEmptyArea_SetsDragHandleIsPressedUntilTheRelease()
        {
            var item = new Card { Title = "Grid" };
            var (window, _) = Show(item);

            foreach (var point in new[] { OnTheName(window, item), OnTheEmptyArea(window, item) })
            {
                window.MouseMove(point);
                window.MouseDown(point, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                Assert.True(item.DragHandleIsPressed);

                window.MouseUp(point, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                Assert.False(item.DragHandleIsPressed);
            }
        }

        [AvaloniaFact]
        public void Press_TheTriangleTheEyeOrTheClose_LeavesDragHandleIsPressedOff()
        {
            var item = new Card { Title = "Grid", CloseCommand = new RelayCommand(() => { }) };
            var (window, _) = Show(item);

            foreach (var point in new[] { OnTheTriangle(window, item), CenterIn(window, EyeOf(item)), CenterIn(window, ButtonWithIcon(item, "Close")) })
            {
                window.MouseMove(point);
                window.MouseDown(point, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                Assert.False(item.DragHandleIsPressed);

                window.MouseUp(point, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }
        }

        [AvaloniaFact]
        public void Click_TheEyeTheCloseOrTheBody_RaisesNoHeaderClicked()
        {
            var body = new Button { Content = "body" };
            var item = new Card { Title = "Grid", IsExpanded = true, Content = body };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, EyeOf(item), MouseButton.Left);
            PointerInput.Click(window, ButtonWithIcon(item, "Close"), MouseButton.Left);
            PointerInput.Click(window, body, MouseButton.Left);

            Assert.Empty(clicks);
            Assert.True(item.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheNameOfAnItemInTheBody_RaisesHeaderClickedOnlyFromThatItem()
        {
            var inner = new Card { Title = "Inner" };
            var outer = new Card { Title = "Outer", IsExpanded = true, Content = inner };
            var clicks = HeaderClicks(inner, outer);
            var (window, _) = Show(outer);

            PointerInput.Click(window, NameOf(inner).TranslatePoint(new Point(2, 2), window)!.Value);

            Assert.Equal(new object?[] { "Inner" }, clicks);
        }

        [AvaloniaFact]
        public void PanelBackground_NotSet_ShowsTheThemeBackground()
        {
            var (_, item) = Show();
            var theme = Tokens.Color("EntryRestBandBrush");

            Assert.Equal(theme, ((ISolidColorBrush)ExpanderOf(item).Background!).Color);
        }

        [AvaloniaFact]
        public void PanelBackground_Set_ReplacesTheThemeBackground()
        {
            var (_, item) = Show();

            item.PanelBackground = Brushes.Crimson;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Colors.Crimson, ((ISolidColorBrush)ExpanderOf(item).Background!).Color);
        }

        [AvaloniaFact]
        public void IsHovered_PointerInAndOut_FollowsThePointer()
        {
            var (window, item) = Show();
            var inside = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;

            window.MouseMove(inside);
            Dispatcher.UIThread.RunJobs();
            Assert.True(item.IsHovered);

            window.MouseMove(new Point(390, 290));
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.IsHovered);
        }

        private sealed class FakeReorder : IReorderTarget
        {
            public bool DragHandleIsPressed { get; set; }
            public bool CanDrop(int sourceIndex, int insertIndex) => true;
            public void Dropped(int sourceIndex, int insertIndex) { }
        }

        // One open card in a list that can move its items. The body holds a gray box.
        private static (Window window, Card item) ShowInAList(ContextMenu? menu)
        {
            var list = new ItemsControl
            {
                ItemsSource = new[] { "Grid" },
                ItemTemplate = new FuncDataTemplate<string>((text, _) =>
                {
                    var card = new Card
                    {
                        Title = text,
                        IsExpanded = true,
                        Content = new Border { Height = 40, Background = Brushes.Gray },
                    };
                    if (menu is not null)
                        ContextMenuOpener.Attach(card, () => menu);
                    return card;
                }),
            };
            ListBoxReorder.SetTarget(list, new FakeReorder());
            var window = TestWindow.Show(list, 400, 300);
            TestWindow.Render();
            return (window, list.GetVisualDescendants().OfType<Card>().Single());
        }

        private static void MoveOver(Window window, Control part)
        {
            window.MouseMove(part.TranslatePoint(new Point(part.Bounds.Width / 2, part.Bounds.Height / 2), window)!.Value);
            Dispatcher.UIThread.RunJobs();
        }

        private static string[] WordsAt(Window window, Point at)
        {
            window.MouseMove(at);
            Dispatcher.UIThread.RunJobs();
            return KeyHintPointer.GetContent(window)!.Hints.Select(hint => hint.Words).ToArray();
        }

        [AvaloniaFact]
        public void Move_OverTheEmptyAreaOfACard_ShowsSelectAndOpenAndMove()
        {
            var (window, item) = ShowInAList(null);

            Assert.Equal(new[] { "select and open", "move" }, WordsAt(window, OnTheEmptyArea(window, item)));
        }

        [AvaloniaFact]
        public void Move_OverTheEmptyAreaOfACardWithAMenu_AddsTheMenu()
        {
            var (window, item) = ShowInAList(new ContextMenu());

            Assert.Equal(new[] { "select and open", "move", "menu" }, WordsAt(window, OnTheEmptyArea(window, item)));
        }

        [AvaloniaFact]
        public void Move_OverTheNameOfACard_ShowsSelectAndMove()
        {
            var (window, item) = ShowInAList(null);

            Assert.Equal(new[] { "select", "move" }, WordsAt(window, OnTheName(window, item)));
        }

        [AvaloniaFact]
        public void Move_OverTheTriangleOfACard_ShowsOpen()
        {
            var (window, item) = ShowInAList(null);

            Assert.Equal(new[] { "open" }, WordsAt(window, OnTheTriangle(window, item)));
        }

        [AvaloniaFact]
        public void Move_OverTheEyeOfAHiddenItem_ShowsTheShowHint()
        {
            var (window, item) = Show(new Card { Title = "Grid", IsChecked = true });

            MoveOver(window, EyeOf(item));

            Assert.Same(EntryKeyHints.Show, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Click_TheEye_ChangesTheHintFromHideToShow()
        {
            var (window, item) = Show();
            MoveOver(window, EyeOf(item));
            Assert.Same(EntryKeyHints.Hide, KeyHintPointer.GetContent(window)?.Hints);

            window.MouseDown(CenterIn(window, EyeOf(item)), MouseButton.Left);
            window.MouseUp(CenterIn(window, EyeOf(item)), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(item.IsChecked);
            Assert.Same(EntryKeyHints.Show, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Rename_TheTitleOfACard_ShowsTheConfirmAndCancelHints()
        {
            var (window, item) = Show(new Card { Title = "Grid", IsNameEditable = true, Content = new Border { Height = 40, Background = Brushes.Gray } });
            item.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Parts.Find<EntryContent>(item, "PART_Header").StartRename();
            Dispatcher.UIThread.RunJobs();
            MoveOver(window, item.GetVisualDescendants().OfType<Border>().Single(border => border.Background == Brushes.Gray));

            Assert.Same(TextBoxEditable.EditingHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Move_OverTheCross_ShowsTheRemoveHint()
        {
            var (window, item) = Show(new Card { Title = "Grid", CloseCommand = new RelayCommand(() => { }) });

            MoveOver(window, ButtonWithIcon(item, "Close"));

            Assert.Same(EntryKeyHints.Remove, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Move_OverTheBodyOfACard_ShowsNoCardHints()
        {
            var (window, item) = ShowInAList(null);

            MoveOver(window, item.GetVisualDescendants().OfType<Border>().Single(border => border.Background == Brushes.Gray));

            Assert.Null(KeyHintPointer.GetContent(window));
        }

        [AvaloniaFact]
        public void Move_OverTheEmptyAreaOfACardOutsideAList_ShowsNoMove()
        {
            var (window, item) = Show();

            Assert.Equal(new[] { "select and open" }, WordsAt(window, OnTheEmptyArea(window, item)));
        }
    }
}
