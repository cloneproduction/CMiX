// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The Preferences window: a title bar with the icon Settings, the text Preferences and a Close button, and the pages of Preferences.
public class WindowPreferencesTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (Preferences Preferences, WindowPreferences Window) Show()
    {
        var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();
        var owner = windows.Add(new Window { Width = 1000, Height = 800 });
        owner.Show();
        var window = windows.Add(new WindowPreferences { DataContext = preferences });
        window.Show(owner);
        TestServiceProviderFactory.Pump();
        return (preferences, window);
    }

    private static Border TitleBar(WindowPreferences window) =>
        window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "titleBar");

    private static bool ClosesOn(WindowPreferences window, Action action)
    {
        var closed = false;
        window.Closed += (_, _) => closed = true;
        action();
        Dispatcher.UIThread.RunJobs();
        return closed;
    }

    [AvaloniaFact]
    public void Show_TheTitleBar_ShowsTheIconSettingsAndTheTextPreferences()
    {
        var (_, window) = Show();

        var title = TitleBar(window).GetVisualDescendants().OfType<ContentIconName>().Single();
        var icon = title.GetVisualDescendants().OfType<AppIcon>().Single();
        var text = title.GetVisualDescendants().OfType<TextBlock>().Single();

        Assert.Equal("Settings", icon.IconKey);
        Assert.Equal("Preferences", text.Text);
        Assert.True(icon.Bounds.Right <= text.Bounds.Left);
        Assert.Equal("Preferences", window.Title);
    }

    [AvaloniaFact]
    public void Click_TheCloseButton_ClosesTheWindow()
    {
        var (_, window) = Show();
        var close = TitleBar(window).GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name == "closeWindowButton");

        Assert.Equal("Close", close.IconKey);
        Assert.True(ClosesOn(window, () => PopupMouse.ClickEntry(close)));
    }

    [AvaloniaFact]
    public void Escape_InTheWindow_ClosesTheWindow()
    {
        var (_, window) = Show();

        Assert.True(ClosesOn(window, () => window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None)));
    }

    [AvaloniaFact]
    public void Show_TheWindow_HoldsADialogPreferencesBoundToThePreferences()
    {
        var (preferences, window) = Show();

        var dialog = window.GetVisualDescendants().OfType<DialogPreferences>().Single();

        Assert.Same(preferences, dialog.DataContext);
    }

    [AvaloniaFact]
    public void Show_Preferences_HasItsOwnFirstSize()
    {
        var (_, window) = Show();

        var presenter = window.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(part => part.Name == "PART_ContentPresenter" && part.TemplatedParent == window);

        Assert.Equal((double)Application.Current!.FindResource("WindowPreferencesWidth")!, presenter.Bounds.Width);
        Assert.Equal((double)Application.Current!.FindResource("WindowPreferencesHeight")!, presenter.Bounds.Height);
    }

    [AvaloniaFact]
    public void Show_TheWindow_IsNotInTheTaskbar()
    {
        var (_, window) = Show();

        Assert.False(window.ShowInTaskbar);
    }

    [AvaloniaFact]
    public void OpenCommand_FromTheMainWindow_ShowsAWindowOwnedByTheMainWindow()
    {
        var (_, mainWindow, main) = windows.ShowMainWindow();

        main.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        var window = TestWindows.PreferencesOf(mainWindow);
        Assert.NotNull(window);
        Assert.True(window.IsVisible);
        Assert.Same(mainWindow, window.Owner);
        Assert.Same(main.Preferences, window.DataContext);
    }

    [AvaloniaFact]
    public void OpenCommand_ASecondTime_ActivatesTheSameWindow()
    {
        var (_, mainWindow, main) = windows.ShowMainWindow();
        main.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        var window = TestWindows.PreferencesOf(mainWindow)!;
        var activations = 0;
        window.Activated += (_, _) => activations++;

        main.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        Assert.Same(window, Assert.Single(mainWindow.OwnedWindows));
        Assert.Equal(1, activations);
    }

    [AvaloniaFact]
    public void OpenCommand_AfterAClose_ShowsANewWindow()
    {
        var (_, mainWindow, main) = windows.ShowMainWindow();
        main.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        var first = TestWindows.PreferencesOf(mainWindow)!;
        TestWindows.Close(first);
        TestServiceProviderFactory.Pump();

        main.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        var second = TestWindows.PreferencesOf(mainWindow);
        Assert.NotNull(second);
        Assert.NotSame(first, second);
        Assert.True(second.IsVisible);
    }

    [AvaloniaFact]
    public void Close_TheMainWindow_ClosesPreferences()
    {
        var (provider, mainWindow, main) = windows.ShowMainWindow();
        main.Preferences.OpenCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        var window = TestWindows.PreferencesOf(mainWindow)!;

        Assert.True(ClosesOn(window, () =>
        {
            provider.GetRequiredService<UnsavedChanges>().MarkSaved();
            mainWindow.Close();
        }));
    }
}
