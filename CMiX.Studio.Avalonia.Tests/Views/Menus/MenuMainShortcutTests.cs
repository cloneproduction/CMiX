using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Menus
{
    // An entry of the main menu shows the gesture of the shortcut map through InputGesture, with the shortcut look of every menu.
    public class MenuMainShortcutTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (TextBlock Gesture, CMiX.Studio.Avalonia.Windows.Main ViewModel) OpenAndFindGesture(string top, string entry)
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.Pump();
            var menuItem = MenuMainEntries.OpenEntry(window, top, entry);
            return (menuItem.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "PART_InputGestureText"), viewModel);
        }

        [AvaloniaTheory]
        [InlineData("Edit", "Undo", "Edit.Undo")]
        [InlineData("Edit", "Redo", "Edit.Redo")]
        [InlineData("File", "New", "File.New")]
        [InlineData("File", "Open", "File.Open")]
        [InlineData("File", "Save", "File.Save")]
        [InlineData("File", "Save As", "File.SaveAs")]
        public void Open_AMenuMainEntry_ShowsTheGestureOfTheShortcutMap(string top, string entry, string shortcut)
        {
            var (gesture, viewModel) = OpenAndFindGesture(top, entry);

            var expected = viewModel.Shortcuts[shortcut];
            Assert.True(gesture.IsEffectivelyVisible);
            Assert.Equal(expected!.ToString(), gesture.Inlines!.Text);
        }

        [AvaloniaFact]
        public void Open_TheUndoEntry_ShowsCtrlZInTheShortcutLook()
        {
            var (gesture, _) = OpenAndFindGesture("Edit", "Undo");

            var application = global::Avalonia.Application.Current!;
            var shortcut = gesture.Inlines!.OfType<Run>().Single();
            Assert.Equal("Ctrl+Z", shortcut.Text);
            Assert.Equal((FontFamily)application.FindResource("FontFamilyMono")!, shortcut.FontFamily);
            Assert.Equal(((ISolidColorBrush)application.FindResource("TextMutedBrush")!).Color, ((ISolidColorBrush)shortcut.Foreground!).Color);
        }
    }
}
