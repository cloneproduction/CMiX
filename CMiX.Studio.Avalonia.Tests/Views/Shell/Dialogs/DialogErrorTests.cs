// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Logs;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Dialogs;

// An error of a user action opens a popup in the middle of the main window: the title Error, the error icon and the full text.
// A press outside or Escape closes it.
public class DialogErrorTests : IDisposable
{
    private const string LongText = "Open Project: Pouet2.cmix: The JSON value could not be converted to CMiX.Foundation.BaseControls.GenericValueModel`1[System.String]. Path: $.PresetName | LineNumber: 0 | BytePositionInLine: 1234.";

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (MainWindow Window, Main ViewModel, Flyout Flyout) ShowWindow()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        var panel = window.GetVisualDescendants().OfType<PanelLog>().Single();
        return (window, viewModel, Assert.IsType<Flyout>(FlyoutBase.GetAttachedFlyout(panel)));
    }

    private (MainWindow Window, Main ViewModel, Flyout Flyout, DialogError Dialog) ShowError(string text)
    {
        var (window, viewModel, flyout) = ShowWindow();
        viewModel.Log.ErrorOfAction(text);
        window.Settle();
        return (window, viewModel, flyout, Assert.IsType<DialogError>(flyout.Content));
    }

    private static TextBlock MessageOf(DialogError dialog) =>
        dialog.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "messageText");

    private static Control TitleOf(DialogError dialog) =>
        dialog.GetVisualDescendants().OfType<Control>().Single(part => part.Name == "PART_Title" && part.IsEffectivelyVisible);

    private static Point CenterOf(Visual visual, Visual window) =>
        visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), window)!.Value;

    private static void Close(Flyout flyout)
    {
        flyout.Hide();
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void ErrorOfAction_AText_OpensThePopupInTheMiddleOfTheWindow()
    {
        var (window, _, flyout, dialog) = ShowError("Save Project: Pouet.cmix: access denied.");

        Assert.True(flyout.IsOpen);
        Assert.Equal(PopupPlace.CenterOfWindow, PopupAnchoring.GetPlace(flyout));
        Assert.False(PopupClose.GetClosesOnPointerAway(flyout));
        var center = CenterOf(dialog, window);
        Assert.Equal(window.Bounds.Width / 2, center.X, 1.0);
        Assert.Equal(window.Bounds.Height / 2, center.Y, 1.0);
        Close(flyout);
    }

    [AvaloniaFact]
    public void ErrorOfAction_AText_ShowsTheTitleAndTheFullText()
    {
        var (window, _, flyout, dialog) = ShowError(LongText);

        var title = TitleOf(dialog).GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_TitleText");
        Assert.Equal("Error", title.Text);
        var message = MessageOf(dialog);
        Assert.Equal(LongText, message.Text);
        Assert.Equal(TextWrapping.Wrap, message.TextWrapping);
        Assert.Equal((double)window.FindResource("DialogTextMaxWidth")!, message.MaxWidth);
        Assert.True(message.Bounds.Height > message.FontSize * 2, "The long text wraps on more than one line.");

        var icon = dialog.GetVisualDescendants().OfType<AppIcon>().Single(part => part.IsVisible && part.Classes.Contains("level"));
        Assert.Equal("Error", icon.IconKey);
        Assert.Equal(((ISolidColorBrush)window.FindResource("StatusDangerBrush")!).Color, ((ISolidColorBrush)icon.Foreground!).Color);
        Close(flyout);
    }

    [AvaloniaFact]
    public void Error_AText_OpensNoPopup()
    {
        var (window, viewModel, flyout) = ShowWindow();

        viewModel.Log.Error("The LUT file is broken.");
        window.Settle();

        Assert.False(flyout.IsOpen);
    }

    [AvaloniaFact]
    public void Press_Outside_ClosesThePopupAndDoesNothingElse()
    {
        var (window, _, flyout, _) = ShowError("Save Project: Pouet.cmix: access denied.");
        var entry = window.GetVisualDescendants().OfType<PanelLog>().Single().FindControl<Button>("latestEntry")!;
        var outside = CenterOf(entry, window);

        window.MouseMove(outside);
        window.MouseDown(outside, MouseButton.Left);
        window.MouseUp(outside, MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.False(flyout.IsOpen);
        Assert.Empty(window.OwnedWindows.OfType<WindowLog>());
    }

    [AvaloniaFact]
    public void Escape_InThePopup_ClosesIt()
    {
        var (_, _, flyout, dialog) = ShowError("Save Project: Pouet.cmix: access denied.");
        Assert.True(dialog.IsKeyboardFocusWithin);

        TopLevel.GetTopLevel(dialog)!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        Assert.False(flyout.IsOpen);
    }

    [AvaloniaFact]
    public void Show_TheError_HasNoButton()
    {
        var (_, _, flyout, dialog) = ShowError("Save Project: Pouet.cmix: access denied.");

        Assert.Empty(dialog.GetVisualDescendants().OfType<Button>());
        Close(flyout);
    }

    [AvaloniaFact]
    public void Close_TheError_GivesTheFocusBackToTheMainWindow()
    {
        var (window, _, flyout, dialog) = ShowError("Save Project: Pouet.cmix: access denied.");

        TopLevel.GetTopLevel(dialog)!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        Assert.False(flyout.IsOpen);
        Assert.True(window.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Drag_TheTitleOfTheError_MovesIt()
    {
        var (window, _, flyout, dialog) = ShowError("Save Project: Pouet.cmix: access denied.");
        var before = dialog.TranslatePoint(default, window)!.Value;
        var at = CenterOf(TitleOf(dialog), window);
        var distance = new Vector(40, 30);

        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Vector(20, 0), RawInputModifiers.LeftMouseButton);
        window.MouseMove(at + distance, RawInputModifiers.LeftMouseButton);
        window.MouseUp(at + distance, MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.True(flyout.IsOpen);
        var after = dialog.TranslatePoint(default, window)!.Value;
        Assert.Equal(before.X + distance.X, after.X, 1.0);
        Assert.Equal(before.Y + distance.Y, after.Y, 1.0);
        Close(flyout);
    }

    [AvaloniaFact]
    public void ErrorOfAction_WhileOpen_ReplacesTheText()
    {
        var (window, viewModel, flyout, dialog) = ShowError("Save Project: Pouet.cmix: access denied.");

        viewModel.Log.ErrorOfAction(LongText);
        window.Settle();

        Assert.True(flyout.IsOpen);
        Assert.Same(dialog, flyout.Content);
        Assert.Equal(LongText, MessageOf(dialog).Text);
        Close(flyout);
    }

    [AvaloniaFact]
    public void ErrorOfAction_WhileAboutIsOpen_OpensOnTopAndClosesNothing()
    {
        var (window, viewModel, error) = ShowWindow();
        var menu = window.GetVisualDescendants().OfType<MenuMain>().Single();
        var about = Assert.IsType<Flyout>(FlyoutBase.GetAttachedFlyout(menu));
        viewModel.MainMenu.ShowAboutCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.True(about.IsOpen);

        viewModel.Log.ErrorOfAction("Save Project: Pouet.cmix: access denied.");
        window.Settle();

        Assert.True(about.IsOpen);
        Assert.True(error.IsOpen);
        Close(error);
        Close(about);
    }
}
