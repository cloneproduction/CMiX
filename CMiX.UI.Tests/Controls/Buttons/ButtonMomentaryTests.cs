using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Buttons
{
    // ButtonMomentary is a real Button. Its Value is true only while the pointer holds it down.
    public class ButtonMomentaryTests
    {
        [AvaloniaFact]
        public void Create_TheMomentaryButton_IsAButton()
        {
            Assert.IsAssignableFrom<Button>(new ButtonMomentary());
        }

        [AvaloniaFact]
        public void Press_SetsTheValueTrue_AndReleaseSetsItFalse()
        {
            var button = new ButtonMomentary();
            var window = TestWindow.Show(button, 300, 100);

            PointerInput.Press(window, button, MouseButton.Left);
            Assert.True(button.Value);

            PointerInput.Release(window, button, MouseButton.Left);
            Assert.False(button.Value);
        }

        [AvaloniaFact]
        public void Value_SetFromOutside_ShowsTheHeldState()
        {
            var button = new ButtonMomentary();
            TestWindow.Show(button, 300, 100);
            var border = button.GetVisualDescendants().OfType<Border>().First(b => b.Name == "border");
            Color Current() => ((ISolidColorBrush)border.Background!).Color;

            button.Value = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Get<ISolidColorBrush>("AccentBrush").Color, Current());

            button.Value = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Get<ISolidColorBrush>("SurfaceRaisedBrush").Color, Current());
        }

        [AvaloniaFact]
        public void Button_WithoutResetCommand_HasNoMenu()
        {
            var button = new ButtonMomentary();
            TestWindow.Show(button, 300, 100);

            Assert.False(ContextMenuOpener.HasMenu(button));
        }

        [AvaloniaFact]
        public void Button_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var button = new ButtonMomentary { ResetCommand = new RelayCommand(() => ran = true) };
            TestWindow.Show(button, 300, 100);

            MenuEntries.Click(ContextMenuRequest.Open(button)!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")));

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void ContextRequest_FromAPopupBelowTheButton_OpensNoMenu()
        {
            var inside = new Border { Width = 20, Height = 20 };
            var popup = new Popup { Child = inside };
            var button = new ButtonMomentary { Content = popup, ResetCommand = new RelayCommand(() => { }) };
            TestWindow.Show(button, 300, 100);
            popup.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            inside.RaiseEvent(new ContextRequestedEventArgs { Source = inside });
            Dispatcher.UIThread.RunJobs();

            Assert.Null(button.ContextMenu);
        }

        [AvaloniaFact]
        public void Show_IconKeyAndCaption_PutsTheIconAtPaddingContentAndCentersTheCaptionInTheRest()
        {
            var button = new ButtonMomentary { Content = "Seek", Width = 200 };
            ContentIconLead.SetIconKey(button, "Play");
            TestWindow.Show(button, 300, 100);
            var icon = button.GetVisualDescendants().OfType<AppIcon>().Single(i => i.Name == "PART_Icon");
            var caption = button.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Seek");
            var padding = Tokens.Get<Thickness>("PaddingContent");
            var iconLeft = icon.TranslatePoint(new Point(0, 0), button)!.Value.X;
            var restLeft = icon.TranslatePoint(new Point(icon.Bounds.Width, 0), button)!.Value.X + Tokens.Get<double>("SpacingContent");
            var captionCenter = caption.TranslatePoint(new Point(caption.Bounds.Width / 2, 0), button)!.Value.X;

            Assert.True(icon.IsVisible);
            Assert.Equal(padding.Left, iconLeft, 3);
            Assert.Equal((restLeft + button.Bounds.Width - padding.Right) / 2, captionCenter, 3);
        }
    }
}
