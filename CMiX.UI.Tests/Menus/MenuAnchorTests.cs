using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Menus
{
    // A menu that opens at the pointer puts the entry that was used last under the pointer, as in Blender.
    public class MenuAnchorTests
    {
        private static DragValue Box(bool withResetAll = false) => new()
        {
            Caption = "Position X",
            ResetCommand = new RelayCommand(() => { }),
            ResetAllCommand = withResetAll ? new RelayCommand(() => { }) : null
        };

        private static Window ShowIn(params Control[] editors)
        {
            var panel = new StackPanel();
            foreach (var editor in editors)
                panel.Children.Add(editor);

            var window = new Window { Content = panel, Width = 600, Height = 400 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        // The menu opens through a context request, as it does for the user. Each request builds a new menu.
        private static PopupFrame Open(Control editor) =>
            ContextMenuRequest.Open(editor)!.GetVisualDescendants().OfType<PopupFrame>().Single();

        private static void Use(Control editor, string header)
        {
            var entry = editor.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));
            entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        private static MenuItem EntryOf(Control editor, string header) =>
            editor.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

        [AvaloniaFact]
        public void Open_TheFirstTime_PutsCopyUnderThePointer()
        {
            var box = Box();
            ShowIn(box);

            var frame = Open(box);

            Assert.Same(EntryOf(box, "Copy"), MenuAnchor.EntryIn(frame));
        }

        [AvaloniaFact]
        public void TheEntryUsedLast_IsUnderThePointer_OnAnotherEditorOfTheWindow()
        {
            var first = Box();
            var second = Box();
            ShowIn(first, second);
            Open(first);

            Use(first, "Reset");
            var frame = Open(second);

            Assert.Same(EntryOf(second, "Reset"), MenuAnchor.EntryIn(frame));
        }

        [AvaloniaFact]
        public void Use_ResetAll_IsNotRememberedAndTheMenuOpensOnCopy()
        {
            var withAll = Box(withResetAll: true);
            var window = ShowIn(withAll);
            Open(withAll);

            Use(withAll, "Reset All");
            var frame = Open(withAll);

            Assert.Null(MenuAnchor.GetLastUsed(window, "value"));
            Assert.False(MenuAnchor.GetIsAnchor(EntryOf(withAll, "Reset All")));
            Assert.Same(EntryOf(withAll, "Copy"), MenuAnchor.EntryIn(frame));
        }

        [AvaloniaFact]
        public void Open_InAnotherWindow_HasItsOwnMemory()
        {
            var first = Box();
            var second = Box();
            ShowIn(first);
            var otherWindow = new Window { Content = second, Width = 300, Height = 200 };
            otherWindow.Show();
            Dispatcher.UIThread.RunJobs();
            Open(first);
            Use(first, "Paste");

            var frame = Open(second);

            Assert.Same(EntryOf(second, "Copy"), MenuAnchor.EntryIn(frame));
        }

        [AvaloniaFact]
        public void Open_AfterANewLabel_FindsTheEntryByItsId()
        {
            var first = Box();
            var second = Box();
            ShowIn(first, second);
            Open(first);

            // The label of the entry used last is not the same as in the other menu, as in a translation.
            EntryOf(first, "Reset").Header = "Réinitialiser";
            Use(first, "Réinitialiser");
            var frame = Open(second);

            Assert.Same(EntryOf(second, "Reset"), MenuAnchor.EntryIn(frame));
        }

        [AvaloniaFact]
        public void Open_AfterANewLabelOfResetAll_FindsItByItsId()
        {
            var box = Box(withResetAll: true);
            ShowIn(box);
            Open(box);
            EntryOf(box, "Reset All").Header = "Tout réinitialiser";

            box.ResetAllCommand = null;
            Dispatcher.UIThread.RunJobs();
            Open(box);

            Assert.DoesNotContain(box.ContextMenu!.Items.OfType<MenuItem>(), item => MenuAnchor.GetId(item) == "value.reset-all");
        }

        [AvaloniaFact]
        public void EntryIn_WithoutAnAnchor_IsNull()
        {
            var frame = new PopupFrame { Content = new TextBlock { Text = "Item" } };
            TestWindow.Show(frame, 300, 200);

            Assert.Null(MenuAnchor.EntryIn(frame));
        }
    }
}
