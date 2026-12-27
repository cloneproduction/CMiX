// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Modes;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input;

// The attached property TogglePopup: the popup is open while its toggle is checked, it opens under the toggle, it closes when
// the pointer goes away, it has a least width, and a value in edit mode keeps it open.
public class TogglePopupTests
{
    private static (Window Window, ToggleButton Toggle, Popup Popup) Show(Control? content = null, Action<Popup>? configure = null, double toggleWidth = 120)
    {
        var toggle = new ToggleButton { Content = "Open", Width = toggleWidth, HorizontalAlignment = HorizontalAlignment.Left };
        var popup = new Popup { Child = new DropdownFrame { Content = content ?? new TextBlock { Text = "Content" } } };
        TogglePopup.SetToggle(popup, toggle);
        configure?.Invoke(popup);
        return (ShowInPanel(toggle, popup), toggle, popup);
    }

    private static Window ShowInPanel(params Control[] children)
    {
        var panel = new StackPanel { Margin = new Thickness(20, 100, 0, 0) };
        panel.Children.AddRange(children);
        return TestWindow.Show(panel, 1200, 800);
    }

    // Checks the toggle and puts the pointer on it, as a click on the toggle does.
    private static void Open(Window window, ToggleButton toggle)
    {
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        PointerInput.Move(window, PointerInput.CenterOf(window, toggle));
    }

    private static (Window Window, ToggleButton Toggle, Popup Popup) ShowOpen(Control? content = null, Action<Popup>? configure = null, double toggleWidth = 120)
    {
        var (window, toggle, popup) = Show(content, configure, toggleWidth);
        Open(window, toggle);
        Assert.True(popup.IsOpen);
        return (window, toggle, popup);
    }

    // A slider in edit mode in an open popup.
    private static (Window Window, ToggleButton Toggle, Popup Popup, SliderCMiX Slider) ShowEditing()
    {
        var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.25, Width = 200, Height = 25 };
        var (window, toggle, popup) = ShowOpen(slider);
        slider.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        return (window, toggle, popup, slider);
    }

    // The pointer comes back into the content of the popup: the content gets PointerEntered.
    private static void Enter(Window window, Control target)
    {
        target.RaiseEvent(new PointerEventArgs(InputElement.PointerEnteredEvent, target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true),
            window, new Point(), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other), KeyModifiers.None));
        Dispatcher.UIThread.RunJobs();
    }

    private static TextBox TextBoxOf(Control editor) =>
        editor.GetVisualDescendants().OfType<TextBox>().First(candidate => candidate.Name == "PART_TextBox");

    private static NumericInput NumericInputOf(Control editor) =>
        editor.GetVisualDescendants().OfType<NumericInput>().First();

    // The panel that the user sees, without the room of the shadow around it.
    private static double PanelWidth(Popup popup) =>
        Parts.Find<Border>(popup.Child!, "PART_Surface").Bounds.Width;

    // The toggle opens and closes the popup, and the popup checks and unchecks the toggle.

    [AvaloniaFact]
    public void Check_TheToggle_OpensAndClosesThePopup()
    {
        var (_, toggle, popup) = Show();
        Assert.False(popup.IsOpen);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(popup.IsOpen);

        toggle.IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void SetToggle_AToggle_SetsOpensOnTheToggle()
    {
        var (_, toggle, _) = Show();

        Assert.True(PopupPressDrag.GetOpens(toggle));
        Assert.Equal(ClickMode.Press, toggle.ClickMode);
    }

    [AvaloniaFact]
    public void Open_ThePopup_ChecksAndUnchecksTheToggle()
    {
        var (_, toggle, popup) = Show();

        popup.IsOpen = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(toggle.IsChecked);

        popup.IsOpen = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void SetToggle_APopup_PlacesItUnderTheToggleWithPopupCloseAndNoLightDismiss()
    {
        var (_, toggle, popup) = Show();

        Assert.Same(toggle, popup.PlacementTarget);
        Assert.False(popup.IsLightDismissEnabled);
        Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
        Assert.NotNull(PopupAnchoring.RuleOf(popup));
    }

    [AvaloniaFact]
    public void SetToggle_Null_ClearsThePlace()
    {
        var (_, _, popup) = Show();

        TogglePopup.SetToggle(popup, null);

        Assert.Null(PopupAnchoring.GetPlace(popup));
        Assert.Null(PopupAnchoring.RuleOf(popup));
    }

    [AvaloniaFact]
    public void SetToggle_ThenNull_AddsAndRemovesTheDropdownClass()
    {
        var (_, toggle, popup) = Show();
        Assert.Contains(TogglePopup.DropdownClass, toggle.Classes);

        TogglePopup.SetToggle(popup, null);

        Assert.DoesNotContain(TogglePopup.DropdownClass, toggle.Classes);
    }

    [AvaloniaFact]
    public void SetToggle_TheSameToggleAgain_KeepsThePlace()
    {
        var (_, toggle, popup) = Show();

        TogglePopup.SetToggle(popup, null);
        TogglePopup.SetToggle(popup, toggle);

        Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
        Assert.NotNull(PopupAnchoring.RuleOf(popup));
    }

    [AvaloniaFact]
    public void SetToggle_ANewToggle_TakesTheControlFromTheOldToggle()
    {
        var (_, oldToggle, popup) = Show();
        var newToggle = new ToggleButton();

        TogglePopup.SetToggle(popup, newToggle);
        oldToggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.False(popup.IsOpen);

        newToggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(popup.IsOpen);
    }

    // DropdownOf builds the popup of a toggle, and the popup takes the options that the toggle sets.

    [AvaloniaFact]
    public void DropdownOf_AToggle_PlacesADropdownFrameUnderTheToggle()
    {
        var toggle = new ToggleButton();

        var popup = TogglePopup.DropdownOf(toggle);

        Assert.Same(toggle, TogglePopup.GetToggle(popup));
        Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
        Assert.IsType<DropdownFrame>(popup.Child);
    }

    [AvaloniaFact]
    public void DropdownOf_TheWidthOptionOfTheToggle_GoesToThePopup()
    {
        var toggle = new ToggleButton();
        var popup = TogglePopup.DropdownOf(toggle);

        PopupWidth.SetMatchesButton(toggle, true);
        Assert.True(PopupWidth.GetMatchesButton(popup));

        PopupWidth.SetMatchesButton(toggle, false);
        Assert.False(PopupWidth.GetMatchesButton(popup));
    }

    [AvaloniaFact]
    public void DropdownOf_TheAlignmentOfTheToggle_GoesToThePopup()
    {
        var toggle = new ToggleButton();
        var popup = TogglePopup.DropdownOf(toggle);

        PopupAnchoring.SetAlignment(toggle, PopupAlignment.End);

        Assert.Equal(PopupAlignment.End, PopupAnchoring.GetAlignment(popup));
    }

    [AvaloniaFact]
    public void DropdownOf_TheCloseRuleOfTheToggle_GoesToThePopup()
    {
        var toggle = new ToggleButton();
        var popup = TogglePopup.DropdownOf(toggle);

        PopupClose.SetClosesOnPointerAway(toggle, false);
        PopupClose.SetPointerAwayDistance(toggle, 300);

        Assert.False(PopupClose.GetClosesOnPointerAway(popup));
        Assert.Equal(300, PopupClose.GetPointerAwayDistance(popup));
    }

    // Shows the toggle and opens its popup.
    private static void ShowOpenToggle(ToggleButtonPopup toggle)
    {
        ShowInPanel(toggle);
        toggle.Open();
        Dispatcher.UIThread.RunJobs();
        Assert.True(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void ClickOfAButton_InAToggleWithoutClosesOnClick_KeepsThePopupOpen()
    {
        var button = new Button { Content = "Run" };
        var toggle = new ToggleButtonPopup { Content = "Open", PopupContent = button };
        PopupClose.SetClosesOnClick(toggle, false);
        ShowOpenToggle(toggle);

        button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.True(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void ClickOfAButton_InAToggleByDefault_ClosesThePopup()
    {
        var button = new Button { Content = "Run" };
        var toggle = new ToggleButtonPopup { Content = "Open", PopupContent = button };
        ShowOpenToggle(toggle);

        button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.False(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void DropdownOf_TheTitleOfTheToggle_GoesToTheFrame()
    {
        var toggle = new ToggleButton();
        var popup = TogglePopup.DropdownOf(toggle);

        PopupTitle.SetText(toggle, "Add");

        Assert.Equal("Add", PopupTitle.GetText(popup.Child!));
    }

    // Each popup chooses how it closes when the pointer goes away: ClosesOnPointerAway and PointerAwayDistance.

    [AvaloniaFact]
    public void PointerAway_ByDefault_ClosesThePopup()
    {
        var (window, toggle, popup) = ShowOpen();

        PointerInput.Move(window, PointerInput.Away(window, toggle, 200));

        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void PointerAway_WithoutClosesOnPointerAway_KeepsThePopupOpen()
    {
        var (window, toggle, popup) = ShowOpen(configure: p => PopupClose.SetClosesOnPointerAway(p, false));

        PointerInput.Move(window, PointerInput.Away(window, toggle, 600));

        Assert.True(popup.IsOpen);
    }

    [AvaloniaFact]
    public void PressOutside_WithoutClosesOnPointerAway_ClosesThePopup()
    {
        var (window, toggle, popup) = ShowOpen(configure: p => PopupClose.SetClosesOnPointerAway(p, false));

        PointerInput.Click(window, PointerInput.Away(window, toggle, 600));

        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void PointerAway_ABiggerDistance_KeepsThePopupOpenFartherAway()
    {
        var (window, toggle, popup) = ShowOpen(configure: p => PopupClose.SetPointerAwayDistance(p, 400));

        PointerInput.Move(window, PointerInput.Away(window, toggle, 300));
        Assert.True(popup.IsOpen);

        PointerInput.Move(window, PointerInput.Away(window, toggle, 700));
        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void SetClosesOnPointerAway_WhileThePopupIsOpen_TakesEffect()
    {
        var (window, toggle, popup) = ShowOpen();

        PopupClose.SetClosesOnPointerAway(popup, false);
        PointerInput.Move(window, PointerInput.Away(window, toggle, 600));

        Assert.True(popup.IsOpen);
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void AddClosesOnPointerAway_OnAListCard_GoesToItsAddPopup(bool closesOnPointerAway, bool expectedOpen)
    {
        var list = new ListCard
        {
            AddCaption = "Add",
            AddContent = new TextBlock { Text = "Short" },
            AddClosesOnPointerAway = closesOnPointerAway,
            Width = 300,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        var window = ShowInPanel(list);
        var toggle = list.FindControl<ToggleButtonPopup>("addToggle")!;
        Open(window, toggle);

        PointerInput.Move(window, PointerInput.Away(window, toggle, 600));

        Assert.Equal(expectedOpen, list.GetLogicalDescendants().OfType<Popup>().Single().IsOpen);
    }

    // The width: at least PopupMinWidth, or as wide as the toggle when PopupWidth.MatchesButton is set.

    [AvaloniaFact]
    public void Open_ShortContent_IsAtLeastTheMinimumWidth()
    {
        var (_, _, popup) = ShowOpen(new TextBlock { Text = "Short" });

        Assert.Equal(Tokens.Get<double>("PopupMinWidth"), PanelWidth(popup));
    }

    [AvaloniaFact]
    public void Open_AToggleWiderThanTheContent_GivesThePopupTheMinimumWidth()
    {
        var (_, _, popup) = ShowOpen(new TextBlock { Text = "Short" }, toggleWidth: 500);

        Assert.Equal(Tokens.Get<double>("PopupMinWidth"), PanelWidth(popup));
    }

    [AvaloniaFact]
    public void Open_WideContent_MakesThePopupWiderThanTheMinimum()
    {
        var (_, _, popup) = ShowOpen(new Border { Width = 350, Height = 20 });

        Assert.True(PanelWidth(popup) > 350);
    }

    [AvaloniaFact]
    public void MatchesButton_ShortContent_MakesThePopupAsWideAsTheToggle()
    {
        var (_, toggle, popup) = ShowOpen(new TextBlock { Text = "Short" }, p => PopupWidth.SetMatchesButton(p, true));

        Assert.Equal(toggle.Bounds.Width, PanelWidth(popup));
        Assert.True(double.IsNaN(popup.Width));
    }

    [AvaloniaFact]
    public void MatchesButton_ANewToggleWidth_ResizesThePopupOnTheNextOpen()
    {
        var (window, toggle, popup) = ShowOpen(new TextBlock { Text = "Short" }, p => PopupWidth.SetMatchesButton(p, true), toggleWidth: 120);
        toggle.IsChecked = false;
        Dispatcher.UIThread.RunJobs();

        toggle.Width = 300;
        Dispatcher.UIThread.RunJobs();
        Open(window, toggle);

        Assert.Equal(300, PanelWidth(popup));
    }

    // The place: under the toggle and joined to it, above it when there is no room below.

    [AvaloniaFact]
    public void Open_WithRoomBelow_JoinsThePanelUnderTheToggle()
    {
        var (_, toggle, popup) = ShowOpen();

        var panel = Parts.Find<Border>(popup.Child!, "PART_Surface");
        Assert.Equal(toggle.PointToScreen(new Point(0, toggle.Bounds.Height)).Y + Tokens.Get<double>("SpacingStitched"), panel.PointToScreen(default).Y);
        Assert.Equal(toggle.PointToScreen(default).X, panel.PointToScreen(default).X);
        Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(popup.Child!));
        Assert.DoesNotContain(TogglePopup.DropdownUpClass, toggle.Classes);
    }

    [AvaloniaFact]
    public void Open_WithNoRoomBelow_JoinsThePanelAboveTheToggle()
    {
        var toggle = new ToggleButton { Content = "Open", Width = 120, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom };
        var popup = new Popup { Child = new DropdownFrame { Content = new Border { Height = 200 } } };
        TogglePopup.SetToggle(popup, toggle);
        var window = TestWindow.Show(new Panel { Children = { toggle, popup } }, 600, 1280);

        Open(window, toggle);

        var panel = Parts.Find<Border>(popup.Child!, "PART_Surface");
        Assert.Equal(toggle.PointToScreen(default).Y - Tokens.Get<double>("SpacingStitched"), panel.PointToScreen(new Point(0, panel.Bounds.Height)).Y, 0.51);
        Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(popup.Child!));
        Assert.Contains(TogglePopup.DropdownClass, toggle.Classes);
        Assert.Contains(TogglePopup.DropdownUpClass, toggle.Classes);
    }

    // The tip: a toggle with PopupTip.Shows does not join its popup. The card floats under the toggle and the tip points at it.

    private static Popup PopupOf(ToggleButtonPopup toggle) => toggle.GetLogicalDescendants().OfType<Popup>().Single();

    private static PopupTip TipOf(Popup popup) => popup.Child!.GetVisualDescendants().OfType<PopupTip>().Single();

    private static ToggleButtonPopup ToggleWithShortContent() =>
        new() { Content = "Open", PopupContent = new TextBlock { Text = "Content" }, HorizontalAlignment = HorizontalAlignment.Left };

    // The space between the bottom of the toggle and the top of the card.
    private static double GapUnder(ToggleButton toggle, Popup popup) =>
        Parts.Find<Border>(popup.Child!, "PART_Surface").PointToScreen(default).Y - toggle.PointToScreen(new Point(0, toggle.Bounds.Height)).Y;

    private static void AssertFloatsWithATip(ToggleButtonPopup toggle)
    {
        var popup = PopupOf(toggle);
        Assert.True(popup.IsOpen);
        Assert.True(TipOf(popup).IsVisible);
        Assert.Equal(PopupSide.Top, TipOf(popup).Edge);
        Assert.Equal(PopupTip.Depth, GapUnder(toggle, popup), 0.51);
        Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(popup.Child!));
        Assert.Null(PopupAnchoring.GetJoinedSide(popup.Child!));
        Assert.DoesNotContain(TogglePopup.DropdownClass, toggle.Classes);
    }

    private static void AssertJoinedWithNoTip(ToggleButtonPopup toggle)
    {
        var popup = PopupOf(toggle);
        Assert.True(popup.IsOpen);
        Assert.False(TipOf(popup).IsVisible);
        Assert.Equal(Tokens.Get<double>("SpacingStitched"), GapUnder(toggle, popup), 0.51);
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(popup.Child!));
        Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(popup.Child!));
        Assert.Contains(TogglePopup.DropdownClass, toggle.Classes);
    }

    private static void CloseAndOpen(ToggleButtonPopup toggle)
    {
        toggle.IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        toggle.Open();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Open_AToggleWithATip_FloatsTheCardWithItsTipOnEachOpen()
    {
        var toggle = ToggleWithShortContent();
        PopupTip.SetShows(toggle, true);

        ShowOpenToggle(toggle);
        AssertFloatsWithATip(toggle);

        CloseAndOpen(toggle);
        AssertFloatsWithATip(toggle);
    }

    [AvaloniaFact]
    public void Open_AToggleWithNoTip_JoinsTheCardAndHidesTheTipOnEachOpen()
    {
        var toggle = ToggleWithShortContent();

        ShowOpenToggle(toggle);
        AssertJoinedWithNoTip(toggle);

        CloseAndOpen(toggle);
        AssertJoinedWithNoTip(toggle);
    }

    [AvaloniaFact]
    public void SetShows_AfterTheBuild_ChangesTheNextOpen()
    {
        var toggle = ToggleWithShortContent();
        ShowOpenToggle(toggle);

        PopupTip.SetShows(toggle, true);
        CloseAndOpen(toggle);
        AssertFloatsWithATip(toggle);

        PopupTip.SetShows(toggle, false);
        CloseAndOpen(toggle);
        AssertJoinedWithNoTip(toggle);
    }

    [AvaloniaFact]
    public void Open_TheAddPanelOfAListCard_HasTheWidthOfItsContent()
    {
        var list = new ListCard { AddCaption = "Add", AddContent = new TextBlock { Text = "Short" }, Width = 400, HorizontalAlignment = HorizontalAlignment.Left };
        TestWindow.Show(list, 900, 500);

        var addPopup = list.FindControl<ToggleButtonPopup>("addToggle")!;
        addPopup.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var popup = addPopup.GetLogicalDescendants().OfType<Popup>().Single();
        Assert.Equal(Tokens.Get<double>("PopupMinWidth"), PanelWidth(popup));
    }

    // A value in edit mode keeps the popup open. A press outside ends the edit and the popup stays open.
    // Then only a press outside closes it, until the pointer is back in the popup.

    [AvaloniaFact]
    public void PointerAway_WhileAValueIsEdited_KeepsThePopupOpen()
    {
        var (window, toggle, popup, slider) = ShowEditing();

        PointerInput.Move(window, PointerInput.Away(window, toggle, 400));

        Assert.True(popup.IsOpen);
        Assert.True(slider.IsEditing);
    }

    [AvaloniaFact]
    public void PressOutside_WhileAValueIsEdited_EndsTheEditAndKeepsTheValue()
    {
        var (window, toggle, popup, slider) = ShowEditing();
        var box = TextBoxOf(slider);
        box.Text = "0.75";
        // In the application a popup is a window of its own, and the click in the main window does not reach the
        // editor. The pointer in the text box takes the click handler of the editor away, as the window does.
        Enter(window, box);

        PointerInput.Click(window, PointerInput.Away(window, toggle, 400));

        Assert.False(slider.IsEditing);
        Assert.Equal(0.75, slider.Value, 3);
        Assert.True(popup.IsOpen);
    }

    [AvaloniaFact]
    public void RightPressOutside_WhileADragValueIsEdited_CancelsTheTextAndOpensNoMenu()
    {
        var other = new Border
        {
            Width = 100,
            Height = 30,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = Avalonia.Media.Brushes.Gray,
            ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Other" } } },
        };
        var drag = new DragValue { Minimum = 0, Maximum = 10, Value = 1, Width = 200, Height = 25 };
        var toggle = new ToggleButton { Content = "Open", Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        var popup = new Popup { Child = new Border { Child = drag } };
        TogglePopup.SetToggle(popup, toggle);
        var window = ShowInPanel(other, toggle, popup);
        Open(window, toggle);
        drag.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        TextBoxOf(drag).Text = "7";

        PointerInput.Click(window, other, MouseButton.Right);

        Assert.False(drag.IsEditing);
        Assert.Equal(1, drag.Value, 3);
        Assert.True(popup.IsOpen);
        Assert.False(other.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void PointerAway_AfterAnEdit_ClosesOnlyOnAPressOutside()
    {
        var (window, toggle, popup, _) = ShowEditing();
        PointerInput.Click(window, PointerInput.Away(window, toggle, 400));

        PointerInput.Move(window, PointerInput.Away(window, toggle, 500));
        Assert.True(popup.IsOpen);

        PointerInput.Click(window, PointerInput.Away(window, toggle, 600));
        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void PointerAway_AfterThePointerCameBack_ClosesThePopup()
    {
        var (window, toggle, popup, _) = ShowEditing();
        PointerInput.Click(window, PointerInput.Away(window, toggle, 400));

        Enter(window, popup.Child!);
        PointerInput.Move(window, PointerInput.Away(window, toggle, 500));

        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void PointerAway_WithoutAnEdit_ClosesThePopup()
    {
        var (window, toggle, popup, slider) = ShowEditing();
        slider.IsEditing = false;
        Dispatcher.UIThread.RunJobs();

        PointerInput.Move(window, PointerInput.Away(window, toggle, 400));

        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void CommitMode_ASlider_KeepsTheTypedValue()
    {
        var (_, _, _, slider) = ShowEditing();
        TextBoxOf(slider).Text = "0.5";

        ((IModeTemporary)NumericInputOf(slider)).CommitMode();

        Assert.False(slider.IsEditing);
        Assert.Equal(0.5, slider.Value, 3);
    }

    [AvaloniaFact]
    public void CommitMode_ADragValue_KeepsTheTypedValue()
    {
        var drag = new DragValue { Minimum = 0, Maximum = 10, Value = 1, Width = 200, Height = 25 };
        TestWindow.Show(drag, 400, 200);
        drag.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        TextBoxOf(drag).Text = "7";

        ((IModeTemporary)NumericInputOf(drag)).CommitMode();

        Assert.False(drag.IsEditing);
        Assert.Equal(7, drag.Value, 3);
    }
}
