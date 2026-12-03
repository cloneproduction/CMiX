using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Menus;
using CMiX.UI.Popups;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests
{
    // A menu that opens at the pointer puts the row that was used last under the pointer, as in Blender.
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

        // The menu opens through a context request, as it does for the user. A call to Open does not raise Opening.
        private static PopupFrame Open(Control editor)
        {
            editor.ContextMenu!.Close();
            ContextMenuInput.Request(editor);
            return editor.ContextMenu.GetVisualDescendants().OfType<PopupFrame>().Single();
        }

        private static void Use(Control editor, string header)
        {
            var row = editor.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));
            row.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        private static MenuItem RowOf(Control editor, string header) =>
            editor.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

        [AvaloniaFact]
        public void Open_TheFirstTime_PutsCopyUnderThePointer()
        {
            var box = Box();
            ShowIn(box);

            var frame = Open(box);

            Assert.Same(RowOf(box, "Copy"), MenuAnchor.RowIn(frame));
        }

        [AvaloniaFact]
        public void TheRowUsedLast_IsUnderThePointer_OnAnotherEditorOfTheWindow()
        {
            var first = Box();
            var second = Box();
            ShowIn(first, second);
            Open(first);

            Use(first, "Reset");
            var frame = Open(second);

            Assert.Same(RowOf(second, "Reset"), MenuAnchor.RowIn(frame));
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
            Assert.False(MenuAnchor.GetIsAnchor(RowOf(withAll, "Reset All")));
            Assert.Same(RowOf(withAll, "Copy"), MenuAnchor.RowIn(frame));
        }

        private sealed record Choice(string Label, bool IsAssigned);

        // The rows of a flyout of data items: a style binds IsCurrent to the value of the row.
        [AvaloniaFact]
        public void RowIn_ADataRowThatIsCurrent_IsThatRowOverTheAnchorRow()
        {
            var rows = new ItemsControl
            {
                ItemsSource = new[] { new Choice("One", false), new Choice("Two", true), new Choice("Three", false) },
                ItemTemplate = new FuncDataTemplate<Choice>((choice, _) => new TextBlock { Text = choice.Label, Height = 24 }),
                Styles =
                {
                    new Style(x => x.OfType<ContentPresenter>())
                    {
                        Setters = { new Setter(MenuAnchor.IsCurrentProperty, new Binding(nameof(Choice.IsAssigned))) }
                    }
                }
            };
            var frame = new PopupFrame { Content = rows };
            TestWindow.Show(frame, 300, 200);
            var containers = rows.GetRealizedContainers().ToList();
            MenuAnchor.SetIsAnchor(containers[0], true);
            frame.UpdateLayout();

            var current = containers[1];
            Assert.True(MenuAnchor.GetIsCurrent(current));
            Assert.Same(current, MenuAnchor.RowIn(frame));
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

            Assert.Same(RowOf(second, "Copy"), MenuAnchor.RowIn(frame));
        }

        [AvaloniaFact]
        public void Open_AfterANewLabel_FindsTheRowByItsId()
        {
            var first = Box();
            var second = Box();
            ShowIn(first, second);
            Open(first);
            Use(first, "Reset");

            // The label of the row in the other menu is not the same, as in a translation.
            RowOf(second, "Reset").Header = "Réinitialiser";
            var frame = Open(second);

            Assert.Same(RowOf(second, "Réinitialiser"), MenuAnchor.RowIn(frame));
        }

        [AvaloniaFact]
        public void Open_AfterANewLabelOfResetAll_FindsItByItsId()
        {
            var box = Box(withResetAll: true);
            ShowIn(box);
            var resetAllRow = RowOf(box, "Reset All");
            resetAllRow.Header = "Tout réinitialiser";

            box.ResetAllCommand = null;
            Dispatcher.UIThread.RunJobs();

            Assert.DoesNotContain(resetAllRow, box.ContextMenu!.Items.OfType<MenuItem>());
        }

        [AvaloniaFact]
        public void RowIn_WithoutAnAnchor_IsNull()
        {
            var frame = new PopupFrame { Content = new TextBlock { Text = "Item" } };
            TestWindow.Show(frame, 300, 200);

            Assert.Null(MenuAnchor.RowIn(frame));
        }
    }
}
