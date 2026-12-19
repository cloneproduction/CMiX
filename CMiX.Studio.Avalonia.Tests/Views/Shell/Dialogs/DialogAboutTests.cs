// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Dialogs;

// The About screen opens in the middle of the main window. A press outside, Escape or Close closes it.
public class DialogAboutTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (Window Window, Flyout Flyout, DialogAbout Dialog) ShowAbout()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        var menu = window.GetVisualDescendants().OfType<MenuMain>().Single();
        var flyout = Assert.IsType<Flyout>(FlyoutBase.GetAttachedFlyout(menu));

        viewModel.MainMenu.ShowAboutCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        return (window, flyout, Assert.IsType<DialogAbout>(flyout.Content));
    }

    private static string TextOf(TextBlock block)
    {
        if (block.Inlines is { Count: > 0 } inlines)
            return string.Concat(inlines.OfType<Run>().Select(run => run.Text));

        return block.Text ?? string.Empty;
    }

    private static string ExpectedVersion() => "v" + typeof(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow).Assembly.GetName().Version!.ToString(3);

    private static Button CloseButton(DialogAbout dialog) =>
        dialog.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "CloseButton");

    [AvaloniaFact]
    public void ShowAboutCommand_Execute_OpensTheAboutAtTheMiddleOfTheWindow()
    {
        var (_, flyout, _) = ShowAbout();

        Assert.True(flyout.IsOpen);
        Assert.Equal(PopupPlace.CenterOfWindow, PopupAnchoring.GetPlace(flyout));
        Assert.False(PopupClose.GetClosesOnPointerAway(flyout));
    }

    [AvaloniaFact]
    public void Show_TheAbout_ShowsTheFiveLinesAndTheInfoIcon()
    {
        var (_, _, dialog) = ShowAbout();

        var lines = dialog.GetVisualDescendants().OfType<DialogFrame>().Single().Lines.OfType<TextBlock>().Select(TextOf).ToList();

        Assert.Equal(new[]
        {
            "CMiX " + ExpectedVersion(),
            "Created by CloneProduction",
            "Additional development: bjorn",
            "Sponsored by Refik Anadol Studio",
            "© 2026 CloneProduction Shanghai Company Limited"
        }, lines);
        Assert.Equal("Info", dialog.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IsVisible).IconKey);
    }

    [AvaloniaFact]
    public void Show_TheAbout_ShowsTheVersionOfTheAssembly()
    {
        var (_, _, dialog) = ShowAbout();

        var title = dialog.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "titleText");
        var version = title.Inlines!.OfType<Run>().Single(run => run.Name == "versionRun");

        Assert.Equal(ExpectedVersion(), version.Text);
        Assert.Equal(ExpectedVersion(), DialogAbout.VersionOf(typeof(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow).Assembly));
    }

    [AvaloniaFact]
    public void Click_TheCloseButton_ClosesTheAbout()
    {
        var (_, flyout, dialog) = ShowAbout();

        CloseButton(dialog).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestServiceProviderFactory.Pump();

        Assert.False(flyout.IsOpen);
    }

    [AvaloniaFact]
    public void Press_OutsideTheAbout_ClosesItAndClicksNothingElse()
    {
        var (window, flyout, _) = ShowAbout();
        var outside = new Point(window.Bounds.Width / 2, window.Bounds.Height - 20);

        window.MouseMove(outside);
        window.MouseDown(outside, MouseButton.Left);
        window.MouseUp(outside, MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.False(flyout.IsOpen);
        Assert.False(MenuMainEntries.TopItem(window, "File").IsSubMenuOpen);
    }

    [AvaloniaFact]
    public void Show_NoTitle_ShowsNoTitleRow()
    {
        var (_, flyout, dialog) = ShowAbout();

        Assert.Null(dialog.GetVisualDescendants().OfType<DialogFrame>().Single().Title);
        Assert.DoesNotContain(dialog.GetVisualDescendants().OfType<Control>(), part => part.Name == "PART_Title" && part.IsEffectivelyVisible);
        flyout.Hide();
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Drag_AnAboutWithNoTitle_MovesNothing()
    {
        var (window, flyout, dialog) = ShowAbout();
        Assert.DoesNotContain(dialog.GetVisualAncestors().Concat(dialog.GetVisualDescendants()).OfType<Control>(),
            part => part.Name == "PART_Title" && part.IsEffectivelyVisible);
        var before = dialog.TranslatePoint(default, window)!.Value;
        var at = dialog.TranslatePoint(new Point(dialog.Bounds.Width / 2, 4), window)!.Value;

        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Vector(20, 0), RawInputModifiers.LeftMouseButton);
        window.MouseMove(at + new Vector(40, 30), RawInputModifiers.LeftMouseButton);
        window.MouseUp(at + new Vector(40, 30), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.True(flyout.IsOpen);
        Assert.Equal(before, dialog.TranslatePoint(default, window)!.Value);
    }

    [AvaloniaFact]
    public void Move_ThePointerAway_KeepsTheAboutOpen()
    {
        var (window, flyout, _) = ShowAbout();

        window.MouseMove(new Point(2, 2));
        window.MouseMove(new Point(window.Bounds.Width - 2, window.Bounds.Height - 2));
        TestServiceProviderFactory.Pump();

        Assert.True(flyout.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_InTheAbout_ClosesIt()
    {
        var (_, flyout, dialog) = ShowAbout();
        var close = CloseButton(dialog);
        Assert.True(close.IsFocused);

        TopLevel.GetTopLevel(close)!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        Assert.False(flyout.IsOpen);
    }
}
