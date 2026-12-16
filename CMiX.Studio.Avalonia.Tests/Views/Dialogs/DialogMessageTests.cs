using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Dialogs;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Frames;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Dialogs
{
    // The one message window of the app: the frame of the menus, an icon, a text and a row of buttons.
    public class DialogMessageTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static readonly DialogMessageOptions ThreeButtons = new(
            "Three buttons.",
            "Info",
            new[]
            {
                new DialogMessageButton("Save", DialogMessageResult.Save, IsDefault: true),
                new DialogMessageButton("Don't Save", DialogMessageResult.DontSave),
                new DialogMessageButton("Cancel", DialogMessageResult.Cancel, IsCancel: true)
            });

        private Window Owner()
        {
            var owner = windows.Add(new Window { Width = 600, Height = 400 });
            owner.Show();
            Dispatcher.UIThread.RunJobs();
            return owner;
        }

        private (DialogMessage Dialog, Task<DialogMessageResult> Result) Show(DialogMessageOptions options)
        {
            var dialog = new DialogMessage(options);
            var result = dialog.ShowDialog<DialogMessageResult>(Owner());
            Dispatcher.UIThread.RunJobs();
            return (dialog, result);
        }

        private static List<Button> Buttons(Control dialog) => dialog.GetVisualDescendants().OfType<Button>().ToList();

        private static void Press(DialogMessage dialog, Key key)
        {
            dialog.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, Source = dialog });
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Show_ThreeButtons_HasTheTextTheIconAndTheButtons()
        {
            var (dialog, _) = Show(ThreeButtons);

            var texts = dialog.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text);

            Assert.Contains("Three buttons.", texts);
            Assert.Equal(new[] { "SaveButton", "DontSaveButton", "CancelButton" }, Buttons(dialog).Select(button => button.Name));
            Assert.Equal("Info", dialog.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IsVisible).IconKey);
        }

        [AvaloniaFact]
        public async Task Press_Enter_RunsTheDefaultButton()
        {
            var (dialog, result) = Show(ThreeButtons);

            Press(dialog, Key.Enter);

            Assert.Equal(DialogMessageResult.Save, await result);
        }

        [AvaloniaFact]
        public async Task Press_Escape_RunsTheCancelButton()
        {
            var (dialog, result) = Show(ThreeButtons);

            Press(dialog, Key.Escape);

            Assert.Equal(DialogMessageResult.Cancel, await result);
        }

        [AvaloniaTheory]
        [InlineData(0, DialogMessageResult.Save)]
        [InlineData(1, DialogMessageResult.DontSave)]
        [InlineData(2, DialogMessageResult.Cancel)]
        public async Task Buttons_ThreeButtons_GiveTheirResults(int index, DialogMessageResult expected)
        {
            var (dialog, result) = Show(ThreeButtons);

            Buttons(dialog)[index].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, await result);
        }

        [AvaloniaFact]
        public void Show_TheDialog_UsesThePopupFrame()
        {
            var (dialog, _) = Show(ThreeButtons);

            var frame = Assert.Single(dialog.GetVisualDescendants().OfType<PopupFrame>());

            Assert.Equal(380, frame.PanelMinWidth);
            Assert.True(frame.Bounds.Width >= 380, $"The frame is {frame.Bounds.Width} wide.");
        }
    }
}
