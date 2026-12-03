// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls;
using CMiX.UI.Popups;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A button that opens a popup with any content, in a DropdownFrame under the button.
    public class ButtonPopupTests
    {
        // The offset of an attached dropdown from the bottom of its toggle.
        private static double SpacingStitched => (double)Application.Current!.FindResource("SpacingStitched")!;

        private sealed record Shown(Window Window, ButtonPopup Button, ToggleButton Toggle, Popup Popup);

        private static Shown Show(Control? content = null, double width = 300, Action<ButtonPopup>? configure = null)
        {
            var button = new ButtonPopup
            {
                Caption = "Add",
                PopupContent = content ?? new TextBlock { Text = "Short" },
                Width = width,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(100, 40, 0, 0)
            };
            configure?.Invoke(button);
            var window = TestWindow.Show(button, 1200, 800);
            return new Shown(window, button, button.FindControl<ToggleButton>("popupToggle")!, button.GetLogicalDescendants().OfType<Popup>().Single());
        }

        private static Shown ShowOpen(Control? content = null, double width = 300, Action<ButtonPopup>? configure = null)
        {
            var shown = Show(content, width, configure);
            Open(shown.Toggle);
            return shown;
        }

        private static void Open(ToggleButton toggle)
        {
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
        }

        // The panel that the user sees, without the room of the shadow around it.
        private static Border PanelOf(Popup popup) => Parts.Find<Border>(popup.Child!, "PART_Surface");

        // Where a control is on the screen.
        private static (double Left, double Width, double Top) OnScreen(Control control)
        {
            var point = control.PointToScreen(new Point(0, 0));
            return (point.X, control.Bounds.Width, point.Y);
        }

        private static Point Middle(Window window, Control control) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

        // A point to the right of the toggle, "away" pixels from its right edge.
        private static Point Away(Window window, Control toggle, double away)
        {
            var left = toggle.TranslatePoint(new Point(0, 0), window)!.Value;
            return new Point(left.X + toggle.Bounds.Width + away, left.Y + 5);
        }

        [AvaloniaFact]
        public void Show_ACaptionAndAContent_ShowsTheCaptionAndKeepsTheContentInTheLogicalTree()
        {
            var content = new TextBlock { Text = "choice" };

            var shown = Show(content, width: 200);

            Assert.Equal("Add", shown.Toggle.Content);
            Assert.Same(shown.Button, ((ILogical)content).LogicalParent);
        }

        [AvaloniaFact]
        public void ToggleTheme_Set_GivesTheToggleThatTheme()
        {
            var theme = Tokens.Theme("ToggleButtonPopup");

            var shown = Show(configure: button => button.ToggleTheme = theme);

            Assert.Same(theme, shown.Toggle.Theme);
        }

        [AvaloniaFact]
        public void Check_TheToggle_OpensAndClosesThePopup()
        {
            var shown = Show();
            Assert.False(shown.Popup.IsOpen);

            shown.Toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(shown.Popup.IsOpen);

            shown.Toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(shown.Popup.IsOpen);
        }

        [AvaloniaTheory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void ClosesOnPointerAway_EachValue_GoesToThePopup(bool closesOnPointerAway, bool expectedOpen)
        {
            var shown = ShowOpen(configure: button => button.ClosesOnPointerAway = closesOnPointerAway);
            PointerInput.Move(shown.Window, Middle(shown.Window, shown.Toggle));

            PointerInput.Move(shown.Window, Away(shown.Window, shown.Toggle, 600));

            Assert.Equal(expectedOpen, shown.Popup.IsOpen);
        }

        [AvaloniaFact]
        public void Open_ThePopup_HoldsADropdownFrame()
        {
            var shown = ShowOpen();

            Assert.IsType<DropdownFrame>(shown.Popup.Child);
        }

        [AvaloniaFact]
        public void Open_ThePanel_HasThePopupBackground()
        {
            var shown = ShowOpen();

            Assert.Equal(Tokens.Color("SurfacePopupBrush"), ((ISolidColorBrush)PanelOf(shown.Popup).Background!).Color);
        }

        [AvaloniaFact]
        public void Open_TheFrame_HasThePopupOutlineAndNoShadow()
        {
            var shown = ShowOpen();

            Assert.Equal(Tokens.Get<Thickness>("OutlineThickness"), PanelOf(shown.Popup).BorderThickness);
            Assert.Equal(Tokens.Color("OutlinePopupBrush"), ((ISolidColorBrush)PanelOf(shown.Popup).BorderBrush!).Color);
            Assert.DoesNotContain(shown.Popup.Child!.GetVisualDescendants().OfType<Border>(), border => border.Effect != null);
        }

        [AvaloniaFact]
        public void Open_ThePopup_IsUnderTheButtonAsWideAsTheToggleWithoutAnOffset()
        {
            var shown = ShowOpen();

            Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(shown.Popup));
            Assert.True(PopupWidth.GetMatchesButton(shown.Popup));
            Assert.Equal(0, shown.Popup.HorizontalOffset);
            Assert.Equal(0, shown.Popup.VerticalOffset);
            Assert.Equal(300, PanelOf(shown.Popup).Bounds.Width);
        }

        [AvaloniaFact]
        public void Open_ASecondTime_KeepsThePlace()
        {
            var shown = ShowOpen();
            var first = OnScreen(PanelOf(shown.Popup));
            shown.Toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Open(shown.Toggle);

            Assert.Equal(first, OnScreen(PanelOf(shown.Popup)));
        }

        [AvaloniaFact]
        public void Open_ThePanel_StartsTheOffsetOfAnAttachedDropdownUnderTheToggle()
        {
            var shown = ShowOpen();

            var target = OnScreen(shown.Toggle);
            Assert.Equal(target.Top + shown.Toggle.Bounds.Height + SpacingStitched, OnScreen(PanelOf(shown.Popup)).Top);
        }

        [AvaloniaFact]
        public void Open_ThePanel_StartsAtTheLeftEdgeOfTheToggleAndIsAsWide()
        {
            var shown = ShowOpen();

            var panel = OnScreen(PanelOf(shown.Popup));
            var target = OnScreen(shown.Toggle);
            Assert.Equal(target.Left, panel.Left);
            Assert.Equal(target.Width, panel.Width);
        }

        [AvaloniaFact]
        public void Open_WithRoomBelow_JoinsThePanelAtTheBottomOfTheToggle()
        {
            var shown = ShowOpen();

            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(shown.Popup.Child!));
            Assert.Contains(TogglePopup.DropdownClass, shown.Toggle.Classes);
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, shown.Toggle.Classes);
        }

        [AvaloniaFact]
        public void Open_WithNoRoomBelow_JoinsThePanelAboveTheToggle()
        {
            var button = new ButtonPopup
            {
                Caption = "Add",
                PopupContent = new Border { Height = 200 },
                Width = 300,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(100, 0, 0, 0)
            };
            TestWindow.Show(button, 1200, 1280);
            var toggle = button.FindControl<ToggleButton>("popupToggle")!;
            var popup = button.GetLogicalDescendants().OfType<Popup>().Single();

            Open(toggle);

            var panel = PanelOf(popup);
            Assert.Equal(OnScreen(toggle).Top - SpacingStitched, panel.PointToScreen(new Point(0, panel.Bounds.Height)).Y, 0.51);
            Assert.Equal(OnScreen(toggle).Left, OnScreen(panel).Left);
            Assert.Equal(300, panel.Bounds.Width);
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(popup.Child!));
            Assert.Contains(TogglePopup.DropdownUpClass, toggle.Classes);
        }

        [AvaloniaFact]
        public void Open_AWiderButton_MakesThePanelAsWideAsTheToggle()
        {
            var shown = ShowOpen(width: 320);

            Assert.Same(shown.Toggle, TogglePopup.GetToggle(shown.Popup));
            Assert.Equal(320, PanelOf(shown.Popup).Bounds.Width);
        }
    }
}
