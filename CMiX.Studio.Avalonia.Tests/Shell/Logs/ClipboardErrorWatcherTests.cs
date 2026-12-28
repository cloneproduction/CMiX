// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Input;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Logs;

// A clipboard that fails writes its error to the footer, from the main window, its popups and the windows that it owns.
public class ClipboardErrorWatcherTests : IDisposable
{
    private const string BusyText = "The clipboard is busy: no answer";

    private readonly TestWindows windows = new();
    private readonly FakeClipboard clipboard = new() { Error = new TimeoutException("no answer") };

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Copy_InTheMainWindowTwice_AddsOneErrorWithTheCountTwo()
    {
        var (log, window, _) = Show();
        var value = Value();
        AddOnTop(window, value);

        ClickCopy(value);
        ClickCopy(value);

        AssertBusy(log, 2);
    }

    // The headless platform opens a popup in the overlay layer of the window.
    [AvaloniaFact]
    public void Copy_InAPopup_ReachesTheMainWindow()
    {
        var (log, window, _) = Show();
        var value = Value();
        var toggle = new ToggleButtonPopup { Content = "Open", PopupContent = value };
        PopupClose.SetClosesOnClick(toggle, false);
        AddOnTop(window, toggle);
        toggle.Open();
        Dispatcher.UIThread.RunJobs();

        ClickCopy(value);

        AssertBusy(log, 1);
    }

    // The Studio on Windows opens a popup in its own PopupRoot. The Popup is the logical parent of the root, as Popup.Open does.
    [AvaloniaFact]
    public void Copy_InAPopupRoot_ReachesTheMainWindow()
    {
        var (log, window, _) = Show();
        using var root = ShowPopupRoot(window, out var value);

        Write(value);

        AssertBusy(log, 1);
    }

    // A popup that closes takes its content and its logical parent away, as Popup.Close does.
    [AvaloniaFact]
    public void Copy_InAPopupRootThatClosesBeforeTheFailure_ReachesTheMainWindow()
    {
        var (log, window, _) = Show();
        using var root = ShowPopupRoot(window, out var value);
        var answer = new TaskCompletionSource();
        clipboard.Answer = answer.Task;
        Write(value);
        root.Content = null;
        root.Hide();
        ((ISetLogicalParent)root).SetParent(null);
        Dispatcher.UIThread.RunJobs();

        answer.SetResult();
        Dispatcher.UIThread.RunJobs();

        AssertBusy(log, 1);
    }

    [AvaloniaFact]
    public void Paste_InTheIpBoxOfThePreferencesWindowTwice_ReachesTheLogAndKeepsTheAddress()
    {
        var (log, window, viewModel) = Show();
        var preferences = OpenPreferences(window, viewModel);
        var address = AddressOf(preferences);
        var before = address.Text;

        Paste(address);
        Paste(address);

        AssertBusy(log, 2);
        Assert.Equal(before, address.Text);
    }

    [AvaloniaFact]
    public void Paste_InAPreferencesWindowThatClosesBeforeTheFailure_ReachesTheLog()
    {
        var (log, window, viewModel) = Show();
        var preferences = OpenPreferences(window, viewModel);
        var answer = new TaskCompletionSource();
        clipboard.Answer = answer.Task;
        Paste(AddressOf(preferences));
        TestWindows.Close(preferences);
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(window.OwnedWindows);

        answer.SetResult();
        Dispatcher.UIThread.RunJobs();

        AssertBusy(log, 1);
    }

    [AvaloniaFact]
    public void Copy_InTheLogWindowTwice_ReachesTheLog()
    {
        var (log, window, _) = Show();
        log.Warning("The file is missing.");
        log.ShowLogCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        var logWindow = Assert.Single(window.OwnedWindows.OfType<WindowLog>());
        ClipboardText.SetClipboard(logWindow, clipboard);
        var copy = logWindow.GetVisualDescendants().OfType<ButtonIcon>()
            .Single(button => button.DataContext is LogEntry { Level: LogLevel.Warning });

        for (var call = 1; call <= 2; call++)
        {
            Run(() => copy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
            AssertBusy(log, call);
        }
    }

    private (Log Log, MainWindow Window, Main ViewModel) Show()
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();
        ClipboardText.SetClipboard(window, clipboard);
        return (provider.GetRequiredService<Log>(), window, viewModel);
    }

    private WindowPreferences OpenPreferences(MainWindow window, Main viewModel)
    {
        viewModel.Preferences.Page = PreferencesPage.Sync;
        viewModel.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        var preferences = TestWindows.PreferencesOf(window)!;
        ClipboardText.SetClipboard(preferences, clipboard);
        return preferences;
    }

    private static TextBox AddressOf(WindowPreferences preferences) =>
        preferences.GetVisualDescendants().OfType<TextBoxIP>().Single().GetVisualDescendants().OfType<TextBox>().Single();

    private static DragValue Value() => new() { Value = 4, Minimum = 0, Maximum = 10, ResetCommand = new RelayCommand(() => { }) };

    // The headless platform gives no PopupRoot, so the test makes one.
    private static PopupRoot ShowPopupRoot(Window window, out DragValue value)
    {
        var popup = new Popup();
        AddOnTop(window, popup);
        var root = TestPopupRoot.Of(window);
        ((ISetLogicalParent)root).SetParent(popup);
        value = Value();
        root.Content = value;
        root.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(root, value.GetVisualRoot());
        return root;
    }

    private static void AddOnTop(Window window, Control control)
    {
        DockPanel.SetDock(control, Dock.Top);
        ((DockPanel)window.Content!).Children.Insert(0, control);
        Dispatcher.UIThread.RunJobs();
    }

    // An error of an async void reaches the dispatcher only when a job of the dispatcher starts it.
    private static void Run(Action action)
    {
        Dispatcher.UIThread.Post(action);
        Dispatcher.UIThread.RunJobs();
    }

    private static void ClickCopy(Control value)
    {
        var copy = MenuEntries.ById(ContextMenuRequest.Open(value)!.Items, "value.copy");
        Run(() => copy.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));
        value.ContextMenu!.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private static void Write(Control value) => Run(async () => await ClipboardText.WriteAsync(value, "4"));

    private static void Paste(TextBox address) => Run(address.Paste);

    private static void AssertBusy(Log log, int count)
    {
        var entry = Assert.Single(log.All, e => e.Level == LogLevel.Error);
        Assert.Equal(BusyText, entry.Text);
        Assert.Equal(count, entry.Count);
    }
}
