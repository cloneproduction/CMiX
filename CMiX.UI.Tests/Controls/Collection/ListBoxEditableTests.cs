using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Drag;
using CMiX.UI.Positioning;
using CMiX.UI.Entries;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection
{
    // ListBoxEditable shows its items with the template of the application, and a button only when
    // the command of that button is set.
    public class ListBoxEditableTests
    {
        private sealed class RecordingCommand : ICommand
        {
            public event EventHandler? CanExecuteChanged { add { } remove { } }

            public bool CanExecute(object? parameter) => true;

            public void Execute(object? parameter) { }
        }

        private sealed class FakeReorder : IReorderTarget
        {
            public bool DragHandleIsPressed { get; set; }
            public bool CanDrop(int sourceIndex, int insertIndex) => true;
            public void Dropped(int sourceIndex, int insertIndex) { }
        }

        private static ListBoxEditable NewList(params string[] items) => new()
        {
            ItemsSource = new ObservableCollection<string>(items),
            ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = text }),
        };

        private static void Show(ListBoxEditable list) => TestWindow.Show(list, 400, 500);

        private static ListBoxEditable ShowNameList()
        {
            var list = new ListBoxEditable
            {
                ItemsSource = new ObservableCollection<string>(new[] { "a", "b" }),
                ItemTemplate = new FuncDataTemplate<string>((text, _) => new CMiX.UI.Controls.Texts.TextBoxEditable { Text = text }),
            };
            Show(list);
            return list;
        }

        private static ListBoxItem FirstEntry(ListBoxEditable list) => list.GetVisualDescendants().OfType<ListBoxItem>().First();

        private static Color NameColorOf(ListBoxItem entry) =>
            ((ISolidColorBrush)entry.GetVisualDescendants().OfType<CMiX.UI.Controls.Texts.TextBlockHighlighted>().Single().Foreground!).Color;

        // A name in an entry has the text colors of an entry of the tree.
        [AvaloniaFact]
        public void Show_ANameInAnEntryAtRest_HasTheQuietText()
        {
            var entry = FirstEntry(ShowNameList());

            Assert.Equal(Tokens.Color("TextQuietBrush"), NameColorOf(entry));
        }

        [AvaloniaFact]
        public void Hover_ANameInAnEntry_HasTheForegroundText()
        {
            var entry = FirstEntry(ShowNameList());

            PseudoClassInput.Set(entry, ":pointerover");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("ForegroundBrush"), NameColorOf(entry));
        }

        [AvaloniaFact]
        public void Select_ANameInAnEntry_HasTheWhiteTextAlsoUnderThePointer()
        {
            var entry = FirstEntry(ShowNameList());

            entry.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            var selected = NameColorOf(entry);
            PseudoClassInput.Set(entry, ":pointerover");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), selected);
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), NameColorOf(entry));
        }

        // The add button has the icon Add ("+"), the remove button has the icon Remove ("-").
        private static Button ButtonWith(ListBoxEditable list, string? content) =>
            list.GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonIcon>().First(b => b.IconKey == (content == "+" ? "Add" : "Remove"));

        private static IEnumerable<Button> ArrowButtons(ListBoxEditable list) =>
            list.GetVisualDescendants().OfType<Button>()
                .Where(b => b is CMiX.UI.Controls.Buttons.ButtonIcon { IconKey: "ArrowUp" or "ArrowDown" });

        private static IEnumerable<Button> DragHandles(ListBoxEditable list) =>
            list.GetVisualDescendants().OfType<Button>()
                .Where(b => b is CMiX.UI.Controls.Buttons.ButtonIcon { IconKey: "DragHandle" });

        private static Point Position(Visual visual, Visual relativeTo) =>
            visual.TranslatePoint(new Point(0, 0), relativeTo)!.Value;

        [AvaloniaFact]
        public void Show_TheItems_UsesTheTemplate()
        {
            var list = NewList("one", "two", "three");

            Show(list);

            var texts = list.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains("one", texts);
            Assert.Contains("two", texts);
            Assert.Contains("three", texts);
        }

        [AvaloniaFact]
        public void Show_AButton_AppearsOnlyWhenItsCommandIsSet()
        {
            var list = NewList("one");
            Show(list);

            Assert.False(ButtonWith(list, "+").IsVisible);
            Assert.False(ButtonWith(list, "-").IsVisible);
            Assert.All(ArrowButtons(list), b => Assert.False(b.IsVisible));

            list.AddCommand = new RecordingCommand();
            list.RemoveCommand = new RecordingCommand();
            list.MoveUpCommand = new RecordingCommand();
            list.MoveDownCommand = new RecordingCommand();
            Dispatcher.UIThread.RunJobs();

            Assert.True(ButtonWith(list, "+").IsVisible);
            Assert.True(ButtonWith(list, "-").IsVisible);
            Assert.Equal(2, ArrowButtons(list).Count());
            Assert.All(ArrowButtons(list), b => Assert.True(b.IsVisible));
        }

        [AvaloniaFact]
        public void AddButton_ACommand_GetsItsCommandAndItsParameter()
        {
            var list = NewList("one");
            var add = new RecordingCommand();
            list.AddCommand = add;
            list.AddCommandParameter = typeof(string);
            Show(list);

            var button = ButtonWith(list, "+");
            Assert.Same(add, button.Command);
            Assert.Equal(typeof(string), button.CommandParameter);
        }

        [AvaloniaFact]
        public void RemoveButton_ACommand_GetsItsCommandAndTheSelectedItem()
        {
            var list = NewList("one", "two");
            var remove = new RecordingCommand();
            list.RemoveCommand = remove;
            Show(list);

            list.SelectedItem = "two";
            Dispatcher.UIThread.RunJobs();

            var button = ButtonWith(list, "-");
            Assert.Same(remove, button.Command);
            Assert.Equal("two", button.CommandParameter);
        }

        [AvaloniaFact]
        public void Show_TheButtons_AreInAColumnOnTheRightOfTheList()
        {
            var list = NewList("one");
            list.AddCommand = new RecordingCommand();
            list.RemoveCommand = new RecordingCommand();
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();

            var add = Position(ButtonWith(list, "+"), list);
            var remove = Position(ButtonWith(list, "-"), list);

            Assert.True(add.X >= box.Bounds.Right - 1);
            Assert.Equal(add.X, remove.X);
            Assert.True(remove.Y > add.Y);
        }

        private static CornerRadius CornersOfPlace(ControlPosition position) =>
            ControlPositionRules.CornersOf(position, false, ControlPosition.All, Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft, CornerSide.All);

        private static CornerRadius CornersOf(Button button) =>
            button.GetVisualDescendants().OfType<Border>().First(b => b.Name == "border").CornerRadius;

        [AvaloniaFact]
        public void Show_TheButtons_AreRoundedAtTheEndsOfTheirGroup()
        {
            var list = NewList("one");
            list.AddCommand = new RecordingCommand();
            list.RemoveCommand = new RecordingCommand();
            list.MoveUpCommand = new RecordingCommand();
            list.MoveDownCommand = new RecordingCommand();
            Show(list);

            var add = ButtonWith(list, "+");
            var remove = ButtonWith(list, "-");
            var up = ArrowButtons(list).First(b => b is CMiX.UI.Controls.Buttons.ButtonIcon { IconKey: "ArrowUp" });
            var down = ArrowButtons(list).First(b => b is CMiX.UI.Controls.Buttons.ButtonIcon { IconKey: "ArrowDown" });

            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(add));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(remove));
            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(up));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(down));

            Assert.Equal(CornersOfPlace(ControlPosition.Top), CornersOf(add));
            Assert.Equal(CornersOfPlace(ControlPosition.Bottom), CornersOf(remove));
            Assert.Equal(CornersOfPlace(ControlPosition.Top), CornersOf(up));
            Assert.Equal(CornersOfPlace(ControlPosition.Bottom), CornersOf(down));
        }

        [AvaloniaFact]
        public void ALoneButton_IsRoundedAllAround_AndAnEmptyGroupKeepsNoSpace()
        {
            var list = NewList("one");
            list.AddCommand = new RecordingCommand();
            Show(list);

            var add = ButtonWith(list, "+");
            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(add));
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), CornersOf(add));
            Assert.False(ButtonWith(list, "-").IsVisible);
            Assert.All(ArrowButtons(list), b => Assert.False(b.IsVisible));

            // The remove button joins the add button: the corners follow.
            list.RemoveCommand = new RecordingCommand();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(add));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(ButtonWith(list, "-")));
        }

        [AvaloniaFact]
        public void SelectedItem_Bound_IsTwoWay()
        {
            var list = NewList("one", "two", "three");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();

            box.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("two", list.SelectedItem);

            list.SelectedItem = "three";
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, box.SelectedIndex);
        }

        [AvaloniaFact]
        public void ReorderTarget_Set_ShowsADragHandleOnEachEntry()
        {
            var list = NewList("one", "two");
            Show(list);

            Assert.All(DragHandles(list), h => Assert.False(h.IsVisible));

            list.ReorderTarget = new FakeReorder();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, DragHandles(list).Count());
            Assert.All(DragHandles(list), h => Assert.True(h.IsVisible));
        }

        [AvaloniaFact]
        public void ReorderTarget_Set_GivesItToTheReorderOfTheList()
        {
            var list = NewList("one", "two");
            var reorder = new FakeReorder();
            list.ReorderTarget = reorder;
            Show(list);

            var box = list.GetVisualDescendants().OfType<ListBox>().Single();

            Assert.Same(reorder, ListBoxReorder.GetTarget(box));
        }

        [AvaloniaFact]
        public void ReorderTarget_PressOnTheDragHandle_SetsDragHandleIsPressed()
        {
            var list = NewList("one");
            var reorder = new FakeReorder();
            list.ReorderTarget = reorder;
            Show(list);

            DragHandle.SetIsPressed(DragHandles(list).Single(), true);

            Assert.True(reorder.DragHandleIsPressed);
        }

        [AvaloniaFact]
        public void TheList_IsDark_AndHasNoScrollViewer()
        {
            var list = NewList("one", "two");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();
            var dark = Tokens.Brush("SurfaceSubBandBrush");

            var background = (ISolidColorBrush)box.GetVisualChildren().OfType<Border>().Single().Background!;

            // A black with an alpha below 255 is darker than any panel behind it.
            Assert.Equal(dark.Color, background.Color);
            Assert.InRange(background.Color.A, 1, 254);
            Assert.Empty(list.GetVisualDescendants().OfType<ScrollViewer>());
        }

        [AvaloniaFact]
        public void AnEntry_IsTransparent_AndHasTheSelectedSurfaceWhenItIsSelected()
        {
            var list = NewList("one", "two");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();
            var selected = Tokens.Brush("SurfaceSelectedBrush");

            var entries = box.GetVisualDescendants().OfType<ListBoxItem>().OrderBy(r => r.Bounds.Y).ToList();
            ISolidColorBrush? EntryBackground(ListBoxItem entry) =>
                entry.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Bd").Background as ISolidColorBrush;

            Assert.True(EntryBackground(entries[0]) is null or { Color.A: 0 });

            box.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(selected.Color, EntryBackground(entries[1])!.Color);
            Assert.True(EntryBackground(entries[0]) is null or { Color.A: 0 });
        }

        [AvaloniaFact]
        public void TheEntries_AreTwoApart_AndTheHighlightHasTheSizeOfTheContent()
        {
            var list = NewList("one", "two");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();
            var entries = box.GetVisualDescendants().OfType<ListBoxItem>().OrderBy(r => r.Bounds.Y).ToList();
            var text = entries[0].GetVisualDescendants().OfType<TextBlock>().Single();

            Assert.Equal(Tokens.Get<double>("SpacingItem"), entries[1].Bounds.Y - entries[0].Bounds.Bottom, 0.5);
            Assert.Equal(text.Bounds.Height, entries[0].Bounds.Height, 0.5);
        }

        [AvaloniaFact]
        public void TheList_HasItsPadding_AndRoomForTheEntriesOfTheTokenEvenWhenItIsEmpty()
        {
            var list = NewList("one");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();
            var entry = box.GetVisualDescendants().OfType<ListBoxItem>().Single();
            var padding = Tokens.Get<Thickness>("ListEditablePadding");
            var entries = Tokens.Get<int>("ListEditableVisibleItems");
            var room = entries * Tokens.EntryHeight + (entries - 1) * Tokens.Get<double>("SpacingItem") + padding.Top + padding.Bottom;

            Assert.Equal(padding.Left, Position(entry, box).X, 0.5);
            Assert.Equal(padding.Top, Position(entry, box).Y, 0.5);
            Assert.True(box.Bounds.Height >= room - 0.5);

            ((ObservableCollection<string>)list.ItemsSource!).Clear();
            Dispatcher.UIThread.RunJobs();

            Assert.True(box.Bounds.Height >= room - 0.5);
        }

        private static double RoomForEntries(int entries)
        {
            var padding = Tokens.Get<Thickness>("ListEditablePadding");
            return entries * Tokens.EntryHeight + (entries - 1) * Tokens.Get<double>("SpacingItem") + padding.Top + padding.Bottom;
        }

        [AvaloniaFact]
        public void MinItemCount_SetsTheLeastNumberOfEntries_AndZeroTakesTheToken()
        {
            var list = NewList("one");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();

            Assert.Equal(0, list.MinItemCount);
            Assert.Equal(RoomForEntries(Tokens.Get<int>("ListEditableVisibleItems")), box.MinHeight, 0.5);

            list.MinItemCount = 7;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(RoomForEntries(7), box.MinHeight, 0.5);

            list.MinItemCount = 0;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(RoomForEntries(Tokens.Get<int>("ListEditableVisibleItems")), box.MinHeight, 0.5);
        }

        [AvaloniaFact]
        public void Show_MoreItems_MakeTheListGrow()
        {
            var list = NewList("one");
            // Entries of the height of a CMiX control, as a DragValue has.
            list.ItemTemplate = new FuncDataTemplate<string>((text, _) => new Border { Height = Tokens.EntryHeight });
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();
            var before = box.Bounds.Height;

            // Four entries fit in the minimum height, so it grows only after the fourth.
            var items = (ObservableCollection<string>)list.ItemsSource!;
            foreach (var name in new[] { "two", "three", "four", "five", "six", "seven" })
                items.Add(name);
            Dispatcher.UIThread.RunJobs();
            box.UpdateLayout();

            Assert.True(box.Bounds.Height > before);
        }

        [AvaloniaFact]
        public void EachEntry_KnowsItsNumber_AlsoAfterAMove()
        {
            var list = NewList("one", "two", "three");
            Show(list);
            var box = list.GetVisualDescendants().OfType<ListBox>().Single();

            void AssertNumbers()
            {
                var entries = box.GetVisualDescendants().OfType<ListBoxItem>().ToList();
                Assert.Equal(3, entries.Count);
                Assert.All(entries, entry => Assert.Equal(box.IndexFromContainer(entry) + 1, EntryNumber.GetValue(entry)));
            }

            AssertNumbers();

            ((ObservableCollection<string>)list.ItemsSource!).Move(0, 2);
            Dispatcher.UIThread.RunJobs();

            AssertNumbers();
        }

        [AvaloniaFact]
        public void Show_TheDragHandle_IsAtTheEndOfTheEntry()
        {
            var list = NewList("one");
            list.ReorderTarget = new FakeReorder();
            Show(list);

            var handle = DragHandles(list).Single();
            var text = list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "one");

            Assert.True(Position(handle, list).X > Position(text, list).X);
        }
    }
}
