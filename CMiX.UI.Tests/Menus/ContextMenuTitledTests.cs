// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Menus
{
    // A menu of ContextMenuTitled asks the controls around its owner for more entries each time it opens.
    public class ContextMenuTitledTests
    {
        private sealed class Shown
        {
            public Shown(Window window, Border owner, ContextMenu menu)
            {
                Window = window;
                Owner = owner;
                Menu = menu;
            }

            public Window Window { get; }

            public Border Owner { get; }

            public ContextMenu Menu { get; }

            public int Requests { get; set; }

            public string[] Headers() => Menu.ItemsSource!.OfType<MenuItem>().Select(entry => entry.Header?.ToString() ?? string.Empty).ToArray();
        }

        // The parent of the owner adds a line and the entry Extra at each opening.
        private static Shown Show()
        {
            var owner = new Border();
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            builder.Action("test.one", "One", () => { });
            var menu = builder.Build();
            ContextMenuOpener.Attach(owner, () => menu);
            var parent = new StackPanel { Children = { owner } };
            var window = new Window { Content = parent, Width = 400, Height = 300 };
            var shown = new Shown(window, owner, menu);
            parent.AddHandler(ContextMenuTitled.EntriesRequestedEvent, (_, e) =>
            {
                shown.Requests++;
                e.AddLine();
                e.Add(new MenuItem { Header = "Extra" });
            });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return shown;
        }

        private static void OpenAndClose(Shown shown)
        {
            shown.Menu.Open(shown.Owner);
            Dispatcher.UIThread.RunJobs();
            shown.Menu.Close();
            Dispatcher.UIThread.RunJobs();
        }

        private static (Window Window, ContextMenu Menu, MenuItem First) OpenTitled(string title)
        {
            var owner = new Border();
            var window = TestWindow.Show(owner);
            var builder = new ContextMenuTitled(owner, "test", () => title);
            var first = builder.Action("test.one", "One", () => { });
            builder.Action("test.two", "Two", () => { });
            var menu = builder.Build();
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            return (window, menu, first);
        }

        private static Thickness Token(string key) => Tokens.Get<Thickness>(key);

        // The top left of the content of the frame: the room of the shadow, the outline and the padding.
        private static Point ContentStart() => new(
            Token("ShadowMargin").Left + Token("OutlineThickness").Left + Token("PaddingPopup").Left,
            Token("ShadowMargin").Top + Token("OutlineThickness").Top + Token("PaddingPopup").Top);

        [AvaloniaFact]
        public void Open_ATitle_PutsTheTitleTheLineAndTheFirstEntryWhereTheEntriesOfTheMenuPutThem()
        {
            var (window, menu, first) = OpenTitled("Owner");

            var frame = menu.GetVisualDescendants().OfType<PopupFrame>().Single();
            var text = frame.GetVisualDescendants().OfType<TextBlock>().Single(block => block.IsEffectivelyVisible && block.Text == "Owner");
            var line = frame.GetVisualDescendants().OfType<Separator>().First(separator => separator.IsEffectivelyVisible);
            var start = ContentStart();
            var textStart = text.TranslatePoint(new Point(text.Padding.Left, text.Bounds.Height / 2), frame)!.Value;
            var lineTop = line.TranslatePoint(default, frame)!.Value.Y;
            var entryTop = first.TranslatePoint(default, frame)!.Value.Y;

            var textLeft = start.X + Token("GapEndMD").Left + Token("IconCellMargin").Left;
            var expectedLineTop = start.Y + Tokens.EntryHeight + Tokens.SpacingItem + Token("PaddingRule").Top;
            Assert.Equal(textLeft, textStart.X, 0.5);
            Assert.Equal(start.Y + Tokens.EntryHeight / 2, textStart.Y, 0.5);
            Assert.Equal(expectedLineTop, lineTop, 0.5);
            Assert.Equal(lineTop + line.Bounds.Height + Token("PaddingRule").Bottom + Tokens.SpacingItem, entryTop, 0.5);
            Assert.Equal(Tokens.Color("TextMutedBrush"), ((ISolidColorBrush)text.Foreground!).Color);
            Assert.Equal(FontWeight.Medium, text.FontWeight);
            menu.Close();
            window.Close();
        }

        [AvaloniaFact]
        public void Open_ATitle_StartsTheTitleTextAtTheLeftOfTheIconCellOfTheFirstEntry()
        {
            var (window, menu, first) = OpenTitled("Owner");

            var frame = menu.GetVisualDescendants().OfType<PopupFrame>().Single();
            var text = frame.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_TitleText");
            var icon = first.GetVisualDescendants().OfType<ContentControl>().Single(control => control.Name == "PART_IconPresenter");

            Assert.Equal(icon.TranslatePoint(default, frame)!.Value.X, text.TranslatePoint(new Point(text.Padding.Left, 0), frame)!.Value.X, 0.5);
            menu.Close();
            window.Close();
        }

        [AvaloniaFact]
        public void Open_AnEmptyTitle_ShowsNoTitleRowAndPutsTheFirstEntryAtTheTop()
        {
            var (window, menu, first) = OpenTitled(string.Empty);

            var frame = menu.GetVisualDescendants().OfType<PopupFrame>().Single();

            Assert.DoesNotContain(frame.GetVisualDescendants().OfType<Separator>(), separator => separator.IsEffectivelyVisible);
            Assert.Equal(ContentStart().Y, first.TranslatePoint(default, frame)!.Value.Y, 0.5);
            menu.Close();
            window.Close();
        }

        [AvaloniaFact]
        public void Down_InAnOpenTitledMenu_SelectsTheFirstEntry()
        {
            var (window, menu, first) = OpenTitled("Owner");

            KeyInput.PressOnFocus(menu, Key.Down);

            Assert.True(first.IsSelected);
            menu.Close();
            window.Close();
        }

        [AvaloniaFact]
        public void Open_Twice_RaisesTheEventOnTheOwnerAtEachOpeningAndKeepsOneCopyOfTheAddedEntries()
        {
            var shown = Show();

            OpenAndClose(shown);
            OpenAndClose(shown);

            Assert.Equal(2, shown.Requests);
            Assert.Equal("Owner", PopupTitle.GetText(shown.Menu));
            Assert.Equal(new[] { "One", "-", "Extra" }, shown.Headers());
            shown.Window.Close();
        }

        [AvaloniaFact]
        public void ContextRequest_Once_RaisesTheEventOnce()
        {
            var shown = Show();

            ContextMenuInput.Request(shown.Owner);

            Assert.True(shown.Menu.IsOpen);
            Assert.Equal(1, shown.Requests);
            Assert.Equal(new[] { "One", "-", "Extra" }, shown.Headers());
            shown.Menu.Close();
            shown.Window.Close();
        }

        [AvaloniaFact]
        public void Open_WithTheOwner_PutsTheEntryUsedLastUnderThePointer()
        {
            var owner = new Border();
            var window = TestWindow.Show(owner);
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            var one = builder.Action("test.one", "One", () => { });
            var two = builder.Action("test.two", "Two", () => { });
            var menu = builder.Build();
            MenuAnchor.SetLastUsed(window, "test", "test.two");

            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            Assert.True(MenuAnchor.GetIsAnchor(two));
            Assert.False(MenuAnchor.GetIsAnchor(one));
            var frame = menu.GetVisualDescendants().OfType<PopupFrame>().Single();
            Assert.Same(two, MenuAnchor.EntryIn(frame));
            menu.Close();
            window.Close();
        }

        [AvaloniaFact]
        public void Click_AnEntryThatReplacesData_IsNotRememberedAndTheMenuOpensOnTheNextEntry()
        {
            var owner = new Border();
            var window = TestWindow.Show(owner);
            var builder = new ContextMenuTitled(owner, "test", () => "Owner", "test.replace");
            var replace = builder.Action("test.replace", "Replace", () => { });
            MenuAnchor.SetReplacesData(replace, true);
            var keep = builder.Action("test.keep", "Keep", () => { });
            var menu = builder.Build();

            replace.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(MenuAnchor.GetLastUsed(window, "test"));
            Assert.False(MenuAnchor.GetIsAnchor(replace));
            Assert.True(MenuAnchor.GetIsAnchor(keep));
            menu.Close();
            window.Close();
        }

        [AvaloniaFact]
        public void Open_AfterAPickInAMenuOfAnotherKey_KeepsItsOwnEntryUsedLast()
        {
            var owner = new Border();
            var other = new Border();
            var window = TestWindow.Show(new StackPanel { Children = { owner, other } });
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            var one = builder.Action("test.one", "One", () => { });
            var two = builder.Action("test.two", "Two", () => { });
            var menu = builder.Build();
            var otherBuilder = new ContextMenuTitled(other, "other", () => "Other");
            var otherEntry = otherBuilder.Action("other.one", "One", () => { });
            otherBuilder.Build();

            two.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            otherEntry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("test.two", MenuAnchor.GetLastUsed(window, "test"));
            Assert.Equal("other.one", MenuAnchor.GetLastUsed(window, "other"));
            Assert.True(MenuAnchor.GetIsAnchor(two));
            Assert.False(MenuAnchor.GetIsAnchor(one));
            menu.Close();
            window.Close();
        }

        // The headless screen is 1920 wide. The owner fills a window of that width.
        private const double ScreenWidth = 1920;

        private static (Window Window, Border Owner) ShowWideOwner()
        {
            var owner = new Border { Background = Brushes.Transparent, Focusable = true };
            return (TestWindow.Show(owner, ScreenWidth, 400), owner);
        }

        // A right press at the point, in the coordinates of the window.
        private static void RequestAt(Window window, Control owner, Point point)
        {
            window.MouseMove(point);
            var press = new PointerPressedEventArgs(owner, PointerInput.NewPointer(), window, point, 1,
                new PointerPointProperties(RawInputModifiers.RightMouseButton, PointerUpdateKind.RightButtonPressed), KeyModifiers.None);
            owner.RaiseEvent(new ContextRequestedEventArgs(press));
            Dispatcher.UIThread.RunJobs();
        }

        private static Rect RectIn(Window window, Control control) =>
            new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

        private static Rect CardOf(Window window, ContextMenu menu) => RectIn(window, menu).Deflate(PopupFrame.ShadowMargin);

        private static void Close(ContextMenu menu)
        {
            menu.Close();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void ContextRequest_AMenu600WideNearTheRightEdgeOfTheScreen_HasThePointerInsideItsCard()
        {
            var (window, owner) = ShowWideOwner();
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            builder.Action("test.wide", new MenuItem { Header = "Wide", Width = 600 });
            var menu = builder.Build();
            ContextMenuOpener.Attach(owner, () => menu);
            var point = new Point(PopupAnchoring.WorkingAreaOf(owner).Right - 20, 200);

            RequestAt(window, owner, point);

            Assert.True(menu.IsOpen);
            Assert.True(CardOf(window, menu).Contains(point));
            Close(menu);
            window.Close();
        }

        [AvaloniaFact]
        public void ContextRequest_AfterAPick_PutsTheEntryUsedLastAtTheHeightOfThePointer()
        {
            var (window, owner) = ShowWideOwner();
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            builder.Action("test.one", "One", () => { });
            var two = builder.Action("test.two", "Two", () => { });
            var menu = builder.Build();
            ContextMenuOpener.Attach(owner, () => menu);
            RequestAt(window, owner, new Point(300, 150));
            two.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Close(menu);
            var point = new Point(600, 250);

            RequestAt(window, owner, point);

            Assert.Equal(point.Y, RectIn(window, two).Center.Y, 0.51);
            Assert.True(CardOf(window, menu).Contains(point));
            Close(menu);
            window.Close();
        }

        [AvaloniaFact]
        public void ContextRequest_ADefaultEntryThatReplacesData_PutsTheNextEntryUnderThePointer()
        {
            var (window, owner) = ShowWideOwner();
            var builder = new ContextMenuTitled(owner, "test", () => "Owner", "test.replace");
            var replace = builder.Action("test.replace", "Replace", () => { });
            MenuAnchor.SetReplacesData(replace, true);
            var keep = builder.Action("test.keep", "Keep", () => { });
            var menu = builder.Build();
            ContextMenuOpener.Attach(owner, () => menu);
            var point = new Point(600, 200);

            RequestAt(window, owner, point);

            Assert.Equal(point.Y, RectIn(window, keep).Center.Y, 0.51);
            Assert.False(RectIn(window, replace).Contains(point));
            Close(menu);
            window.Close();
        }

        [AvaloniaFact]
        public void ContextRequest_FromAKey_PutsTheAnchorEntryOnTheMiddleOfTheFocusedControl()
        {
            var (window, owner) = ShowWideOwner();
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            var one = builder.Action("test.one", "One", () => { });
            var menu = builder.Build();
            ContextMenuOpener.Attach(owner, () => menu);
            owner.Focus();
            Dispatcher.UIThread.RunJobs();
            var point = CursorPoint.OfFocus(owner, owner);

            ContextMenuInput.Request(owner);

            Assert.True(menu.IsOpen);
            Assert.Equal(point.Y, RectIn(window, one).Center.Y, 0.51);
            Assert.True(CardOf(window, menu).Contains(point));
            Close(menu);
            window.Close();
        }

        // An open menu with one entry that runs a command. The command can run only when CanRun is true.
        private sealed class CommandShown
        {
            public CommandShown()
            {
                Command = new RelayCommand(() => Runs++, () => CanRun);
                var owner = new Border();
                var builder = new ContextMenuTitled(owner, "command", () => "Owner");
                Entry = builder.Action("command.one", new MenuItem { Header = "One", Command = Command });
                Menu = builder.Build();
                owner.ContextMenu = Menu;
                Window = new Window { Content = owner, Width = 400, Height = 300 };
            }

            public Window Window { get; }

            public ContextMenu Menu { get; }

            public MenuItem Entry { get; }

            public RelayCommand Command { get; }

            public bool CanRun { get; set; }

            public int Runs { get; set; }

            public void Open()
            {
                Window.Show();
                Menu.Open((Control)Window.Content!);
                Dispatcher.UIThread.RunJobs();
            }

            public void Close()
            {
                Menu.Close();
                Window.Close();
            }
        }

        private static CommandShown OpenWithCommand()
        {
            var shown = new CommandShown();
            shown.Open();
            return shown;
        }

        [AvaloniaFact]
        public void Open_AnEntryWithACommandThatCannotRun_GreysTheEntryAndKeepsIsEnabled()
        {
            var shown = OpenWithCommand();

            Assert.False(shown.Entry.IsEffectivelyEnabled);
            Assert.True(shown.Entry.IsEnabled);
            shown.Close();
        }

        [AvaloniaFact]
        public void NotifyCanExecuteChanged_ACommandThatCanRun_EnablesTheEntry()
        {
            var shown = OpenWithCommand();

            shown.CanRun = true;
            shown.Command.NotifyCanExecuteChanged();
            Dispatcher.UIThread.RunJobs();

            Assert.True(shown.Entry.IsEffectivelyEnabled);
            shown.Close();
        }

        [AvaloniaFact]
        public void Click_AnEntryWithACommandThatCanRun_RunsTheCommandAndRemembersTheEntry()
        {
            var shown = OpenWithCommand();
            shown.CanRun = true;
            shown.Command.NotifyCanExecuteChanged();

            shown.Entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, shown.Runs);
            Assert.Equal("command.one", MenuAnchor.GetLastUsed(shown.Window, "command"));
            shown.Close();
        }

        [AvaloniaFact]
        public void Add_AnAction_GivesTheEntryTheIdTheLabelTheIconAndTheGesture()
        {
            var builder = new ContextMenuTitled(new Border(), "test", () => "Owner");
            var gesture = new KeyGesture(Key.D, KeyModifiers.Control);

            var entry = builder.Add(new MenuAction("test.one", "One", "Copy", () => { }) { Gesture = gesture });

            Assert.Equal("test.one", MenuAnchor.GetId(entry));
            Assert.Equal("One", entry.Header);
            Assert.Equal("Copy", Assert.IsType<AppIcon>(entry.Icon).IconKey);
            Assert.Equal(gesture, entry.InputGesture);
            Assert.True(entry.IsEnabled);
            Assert.False(MenuAnchor.GetReplacesData(entry));
        }

        [AvaloniaFact]
        public void Add_AnActionThatCannotRun_GreysTheEntry()
        {
            var builder = new ContextMenuTitled(new Border(), "test", () => "Owner");

            var entry = builder.Add(new MenuAction("test.one", "One", "Copy", () => { }) { CanRun = false });

            Assert.False(entry.IsEnabled);
        }

        [AvaloniaFact]
        public void Add_AnActionThatReplacesData_MarksTheEntry()
        {
            var builder = new ContextMenuTitled(new Border(), "test", () => "Owner");

            var entry = builder.Add(new MenuAction("test.one", "One", "Copy", () => { }) { ReplacesData = true });

            Assert.True(MenuAnchor.GetReplacesData(entry));
        }

        [AvaloniaFact]
        public void Click_AnAddedAction_RunsItAfterTheClickAndRemembersTheEntry()
        {
            var owner = new Border();
            var window = TestWindow.Show(owner);
            var builder = new ContextMenuTitled(owner, "test", () => "Owner");
            var runs = 0;
            var entry = builder.Add(new MenuAction("test.one", "One", "Copy", () => runs++));
            builder.Build();

            entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var runsDuringTheClick = runs;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, runsDuringTheClick);
            Assert.Equal(1, runs);
            Assert.Equal("test.one", MenuAnchor.GetLastUsed(window, "test"));
            window.Close();
        }
    }
}
