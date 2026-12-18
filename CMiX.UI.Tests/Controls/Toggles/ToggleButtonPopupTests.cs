// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Toggles
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // A button that opens a popup with any content, in a DropdownFrame under the button.
    public class ToggleButtonPopupTests
    {
        // The offset of an attached dropdown from the bottom of its toggle.
        private static double SpacingStitched => (double)Application.Current!.FindResource("SpacingStitched")!;

        private sealed record Shown(Window Window, ToggleButtonPopup Button, Popup Popup);

        private static Shown Show(Control? content = null, double width = 300, Action<ToggleButtonPopup>? configure = null)
        {
            var button = new ToggleButtonPopup
            {
                Content = "Add",
                PopupContent = content ?? new TextBlock { Text = "Short" },
                Width = width,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(100, 40, 0, 0)
            };
            configure?.Invoke(button);
            var window = TestWindow.Show(button, 1200, 800);
            return new Shown(window, button, button.GetLogicalDescendants().OfType<Popup>().Single());
        }

        private static Shown ShowOpen(Control? content = null, double width = 300, Action<ToggleButtonPopup>? configure = null)
        {
            var shown = Show(content, width, configure);
            Open(shown.Button);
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

        [AvaloniaFact]
        public void Show_AContentAndAPopupContent_KeepsThePopupContentInTheLogicalTreeOfTheToggle()
        {
            var content = new TextBlock { Text = "choice" };

            var shown = Show(content, width: 200);

            Assert.Equal("Add", shown.Button.Content);
            Assert.Same(shown.Button, ((ILogical)content).LogicalParent);
        }

        [AvaloniaFact]
        public void Show_ThePopup_IsALogicalChildOfTheToggle()
        {
            var shown = Show();

            Assert.Same(shown.Button, ((ILogical)shown.Popup).LogicalParent);
            Assert.True(((ILogical)shown.Popup).IsAttachedToLogicalTree);
        }

        [AvaloniaFact]
        public void Show_WithoutATheme_HasTheStyleOfAToggleButton()
        {
            var shown = Show();

            Assert.Equal(typeof(ToggleButton), shown.Button.StyleKey);
        }

        [AvaloniaFact]
        public void Open_ThePopupContent_ShowsInTheFrame()
        {
            var content = new TextBlock { Text = "choice" };

            var shown = ShowOpen(content);

            Assert.Same(shown.Popup.Child, content.FindAncestorOfType<DropdownFrame>());
        }

        [AvaloniaFact]
        public void Click_InThePopupContent_ReachesTheToggleAndTheWindow()
        {
            var inside = new Button { Content = "inside" };
            var shown = ShowOpen(inside);
            var atToggle = 0;
            var atWindow = 0;
            shown.Button.AddHandler(Button.ClickEvent, (_, _) => atToggle++);
            shown.Window.AddHandler(Button.ClickEvent, (_, _) => atWindow++);

            inside.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, inside));

            Assert.Equal(1, atToggle);
            Assert.Equal(1, atWindow);
        }

        [AvaloniaFact]
        public void Click_OnAPlainPartOfThePopupContent_KeepsThePopupOpen()
        {
            var plain = new Border { Height = 60, Background = Brushes.Gray };
            var shown = ShowOpen(plain);

            PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, plain));

            Assert.True(shown.Popup.IsOpen);
            Assert.True(shown.Button.IsChecked);
        }

        [AvaloniaFact]
        public void Check_TheToggle_OpensAndClosesThePopup()
        {
            var shown = Show();
            Assert.False(shown.Popup.IsOpen);

            shown.Button.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(shown.Popup.IsOpen);

            shown.Button.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(shown.Popup.IsOpen);
        }

        [AvaloniaTheory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void ClosesOnPointerAway_EachValue_GoesToThePopup(bool closesOnPointerAway, bool expectedOpen)
        {
            var shown = ShowOpen(configure: button => PopupClose.SetClosesOnPointerAway(button, closesOnPointerAway));
            PointerInput.Move(shown.Window, PointerInput.CenterOf(shown.Window, shown.Button));

            PointerInput.Move(shown.Window, PointerInput.Away(shown.Window, shown.Button, 600));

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
            Assert.DoesNotContain(shown.Popup.Child!.GetVisualDescendants().OfType<Border>(), border => border.Effect is not null);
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
            shown.Button.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            Open(shown.Button);

            Assert.Equal(first, OnScreen(PanelOf(shown.Popup)));
        }

        [AvaloniaFact]
        public void Open_ThePanel_StartsTheOffsetOfAnAttachedDropdownUnderTheToggle()
        {
            var shown = ShowOpen();

            var target = OnScreen(shown.Button);
            Assert.Equal(target.Top + shown.Button.Bounds.Height + SpacingStitched, OnScreen(PanelOf(shown.Popup)).Top);
        }

        [AvaloniaFact]
        public void Open_ThePanel_StartsAtTheLeftEdgeOfTheToggleAndIsAsWide()
        {
            var shown = ShowOpen();

            var panel = OnScreen(PanelOf(shown.Popup));
            var target = OnScreen(shown.Button);
            Assert.Equal(target.Left, panel.Left);
            Assert.Equal(target.Width, panel.Width);
        }

        [AvaloniaFact]
        public void Open_WithRoomBelow_JoinsThePanelAtTheBottomOfTheToggle()
        {
            var shown = ShowOpen();

            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(shown.Popup.Child!));
            Assert.Contains(TogglePopup.DropdownClass, shown.Button.Classes);
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, shown.Button.Classes);
        }

        [AvaloniaFact]
        public void Open_WithNoRoomBelow_JoinsThePanelAboveTheToggle()
        {
            var toggle = new ToggleButtonPopup
            {
                Content = "Add",
                PopupContent = new Border { Height = 200 },
                Width = 300,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(100, 0, 0, 0)
            };
            TestWindow.Show(toggle, 1200, 1280);
            var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();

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

            Assert.Same(shown.Button, TogglePopup.GetToggle(shown.Popup));
            Assert.Equal(320, PanelOf(shown.Popup).Bounds.Width);
        }

        // XAML sets the place after the constructor of the toggle, so the hook of the popup already exists.
        private static void UnderCursor(ToggleButtonPopup toggle) => PopupAnchoring.SetPlace(toggle, PopupPlace.UnderCursor);

        private static Rect RectIn(Window window, Control control) =>
            new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

        private static void Close(Shown shown)
        {
            shown.Button.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
        }

        // The headless mouse of the window presses the toggle at a point and opens its popup.
        private static Point PressTheToggle(Shown shown)
        {
            var press = new Point(300, PointerInput.CenterOf(shown.Window, shown.Button).Y);
            shown.Window.MouseMove(press);
            shown.Window.MouseDown(press, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            return press;
        }

        private static void Render(TopLevel root)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            root.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Open_AToggleUnderCursor_GivesTheCardTheWidthOfItsContent()
        {
            var content = new Border { Width = 250, Height = 40 };
            var shown = ShowOpen(content, configure: UnderCursor);

            var padding = Tokens.Get<Thickness>("PaddingPopup");
            var outline = Tokens.Get<Thickness>("OutlineThickness");
            var width = 250 + padding.Left + padding.Right + outline.Left + outline.Right;
            Assert.Equal(width, PanelOf(shown.Popup).Bounds.Width);
            Close(shown);
        }

        [AvaloniaFact]
        public void Open_AToggleUnderCursor_KeepsAllTheCornersOfTheToggleAndTheCard()
        {
            var shown = ShowOpen(configure: UnderCursor);

            Assert.DoesNotContain(TogglePopup.DropdownClass, shown.Button.Classes);
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, shown.Button.Classes);
            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(shown.Popup.Child!));
            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(PanelOf(shown.Popup)));
            Close(shown);
        }

        [AvaloniaFact]
        public void Open_AToggleUnderCursor_OpensAtThePress()
        {
            var shown = Show(new Border { Width = 250, Height = 40 }, configure: UnderCursor);

            var press = PressTheToggle(shown);

            Assert.True(shown.Popup.IsOpen);
            var card = RectIn(shown.Window, PanelOf(shown.Popup));
            Assert.Equal(press.X, card.Center.X, 0.51);
            Assert.Equal(press.Y, card.Center.Y, 0.51);
            shown.Window.MouseUp(press, MouseButton.Left);
            Close(shown);
        }

        [AvaloniaFact]
        public void Open_AToggleWithNoPlace_StaysADropdownUnderTheToggle()
        {
            var shown = ShowOpen();

            Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(shown.Popup));
            Assert.Contains(TogglePopup.DropdownClass, shown.Button.Classes);
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(shown.Popup.Child!));
            var toggle = OnScreen(shown.Button);
            var panel = OnScreen(PanelOf(shown.Popup));
            Assert.Equal(toggle.Left, panel.Left);
            Assert.Equal(toggle.Width, panel.Width);
            Assert.Equal(toggle.Top + shown.Button.Bounds.Height + SpacingStitched, panel.Top);
        }

        [AvaloniaFact]
        public void Drag_TheTitleOfAToggleUnderCursor_MovesThePopup()
        {
            var shown = Show(new Border { Width = 250, Height = 40 }, configure: toggle =>
            {
                UnderCursor(toggle);
                PopupTitle.SetText(toggle, "Add Modifier");
            });
            var press = PressTheToggle(shown);
            shown.Window.MouseUp(press, MouseButton.Left);
            Render(shown.Window);
            var text = shown.Popup.Child!.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "PART_TitleText" && part.IsEffectivelyVisible);
            var before = PanelOf(shown.Popup).PointToScreen(default);
            var at = text.TranslatePoint(new Point(text.Padding.Left + 8, text.Bounds.Height / 2), shown.Window)!.Value;
            var distance = new Vector(40, 30);

            shown.Window.MouseMove(at);
            Render(shown.Window);
            shown.Window.MouseDown(at, MouseButton.Left);
            Render(shown.Window);
            shown.Window.MouseMove(at + distance / 4, RawInputModifiers.LeftMouseButton);
            Render(shown.Window);
            shown.Window.MouseMove(at + distance, RawInputModifiers.LeftMouseButton);
            Render(shown.Window);
            shown.Window.MouseUp(at + distance, MouseButton.Left);
            Render(shown.Window);

            Assert.True(shown.Popup.IsOpen);
            Assert.Equal(before + new PixelVector((int)distance.X, (int)distance.Y), PanelOf(shown.Popup).PointToScreen(default));
            Close(shown);
        }

        [AvaloniaFact]
        public void Change_ThePlaceOfAToggleAfterItsHook_UsesTheNewPlace()
        {
            var shown = Show();

            UnderCursor(shown.Button);

            Assert.Equal(PopupPlace.UnderCursor, PopupAnchoring.GetPlace(shown.Popup));
            Assert.DoesNotContain(TogglePopup.DropdownClass, shown.Button.Classes);
            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(shown.Popup.Child!));

            shown.Button.ClearValue(PopupAnchoring.PlaceProperty);

            Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(shown.Popup));
            Assert.Contains(TogglePopup.DropdownClass, shown.Button.Classes);
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(shown.Popup.Child!));
        }

        [AvaloniaFact]
        public void Wheel_OverAPopupThatDoesNotScroll_LeavesThePanelBehindInPlace()
        {
            var content = new TextBlock { Text = "Short" };
            var button = new ToggleButtonPopup { Content = "Add", PopupContent = content };
            var tall = new StackPanel { Height = 2000 };
            tall.Children.Add(button);
            var panel = new ScrollViewer { Content = tall };
            TestWindow.Show(panel, 400, 400);
            Open(button);

            RaiseWheel(content);

            Assert.Equal(0, panel.Offset.Y);
            button.IsChecked = false;
        }

        [AvaloniaFact]
        public void Wheel_OverAScrollViewerInAPopup_ScrollsTheList()
        {
            var entry = new TextBlock { Text = "Entry", Height = 2000 };
            var list = new ScrollViewer { Content = entry, Height = 100 };
            var shown = ShowOpen(list);

            RaiseWheel(entry);

            Assert.True(list.Offset.Y > 0);
            Close(shown);
        }

        private static void RaiseWheel(Control control)
        {
            control.RaiseEvent(new PointerWheelEventArgs(
                control, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(control)!,
                new Point(5, 5), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                KeyModifiers.None, new Vector(0, -1))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            Dispatcher.UIThread.RunJobs();
        }
    }
}
