// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Keyboard;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Drag;

namespace CMiX.Studio.Avalonia.Views.Shell.Windows;

public partial class MainWindow : Window
{
    // The window takes Alt before Avalonia, so Alt alone does not open the main menu and the tree keys with Alt still run.
    static MainWindow()
    {
        static void TakeAlt(MainWindow _, KeyEventArgs e)
        {
            if (e.Key is Key.LeftAlt or Key.RightAlt)
                e.Handled = true;
        }

        KeyDownEvent.AddClassHandler<MainWindow>(TakeAlt, RoutingStrategies.Tunnel);
        KeyUpEvent.AddClassHandler<MainWindow>(TakeAlt, RoutingStrategies.Tunnel);
        KeyDownEvent.AddClassHandler<MainWindow>((window, e) => window.OnKeyDownAfterTextBox(e), RoutingStrategies.Bubble);
    }

    // A class handler runs before the Tab navigation, so a window gesture on Tab also works in a text box.
    private void OnKeyDownAfterTextBox(KeyEventArgs e)
    {
        textGuard.RunPausedBinding(e);
        previewKeys?.Run(e);
    }

    // Tree.Focus runs its command. The key bindings read it when the XAML loads.
    public PanelFocusCycle? PanelFocus { get; }

    // The buttons and the double click of the title bar run these commands.
    public WindowCommands WindowCommands { get; } = new();

    private readonly WindowCloseRules? closeRules;

    private readonly ClipboardErrorWatcher? clipboardErrors;

    private readonly PreviewKeyInput? previewKeys;

    public MainWindow(PanelFocusCycle panelFocus, SettingsFile<StudioSettings> settingsFile, WindowContext context, WindowCloseRules closeRules,
                      ProjectCopies copies, AutoSave autoSave, NetworkStatus networkStatus, ClipboardErrorWatcher clipboardErrors)
    {
        PanelFocus = panelFocus;
        this.closeRules = closeRules;
        this.clipboardErrors = clipboardErrors;
        previewKeys = new PreviewKeyInput(panelFocus, context.Shortcuts);
        textGuard = Build();
        WindowContext.SetContext(this, context);
        Closed += (_, _) =>
        {
            copies.WriteLastSession();
            autoSave.Detach();
            networkStatus.Detach();
            try
            {
                settingsFile.SaveCurrent();
            }
            catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
            {
                // A disk that refuses the write must not stop the close.
            }
        };
    }

    public MainWindow()
    {
        textGuard = Build();
    }

    // A text box gets Ctrl+Z first. A key that it does not handle still undoes or redoes the project (see OnKeyDownAfterTextBox).
    private KeyBindingTextGuard Build()
    {
        InitializeComponent();
        Closing += OnClosing;
        InstallToggleDrag();
        return KeyBindingTextGuard.Install(this);
    }

    private readonly KeyBindingTextGuard textGuard;

    // The window opens on the right edge of the screen, as high as the working area. A program can turn this off.
    public bool DockOnOpen { get; set; } = true;

    protected override void OnOpened(EventArgs e)
    {
        PanelFocus?.Attach(this);
        if (DockOnOpen)
            WindowDock.DockRight(this);
        base.OnOpened(e);
    }

    // A drag over the visibility or the mask buttons sets them all to one state. The whole drag is one undo step.
    private void InstallToggleDrag()
    {
        var toggleDrag = new ToggleDragBehavior();
        toggleDrag.BeginStroke = () => (DataContext as Main)?.BeginStrokeCapture();
        Interaction.GetBehaviors(this).Add(toggleDrag);
    }

    // The cross button, Alt+F4 and the close command all end here. With unsaved changes the close is
    // put off until the user has answered (see WindowCloseRules).
    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (closeRules is null || closeRules.ClosesNow())
            return;

        e.Cancel = true;
        if (await closeRules.AskToCloseAsync())
            Close();
    }

    private MainMenu? _menu;

    private Preferences? _preferences;

    // One Preferences window, owned by this window.
    private readonly WindowOwnedOpener preferencesWindow = new();

    private Log? _log;

    // One Log window, owned by this window.
    private readonly WindowOwnedOpener logWindow = new();

    // The Quit entry of the menu closes the window through OnClosing, so unsaved changes are asked about first.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_menu is not null)
            _menu.QuitRequested -= OnQuitRequested;
        if (_preferences is not null)
            _preferences.OpenRequested -= OnPreferencesOpenRequested;
        if (_log is not null)
            _log.ShowLogRequested -= OnShowLogRequested;
        _menu = (DataContext as Main)?.MainMenu;
        _preferences = (DataContext as Main)?.Preferences;
        _log = (DataContext as Main)?.Log;
        SetValue(PanelAdd.RecentAddsProperty, (DataContext as Main)?.RecentAdds);
        if (_menu is not null)
            _menu.QuitRequested += OnQuitRequested;
        if (_preferences is not null)
            _preferences.OpenRequested += OnPreferencesOpenRequested;
        if (_log is not null)
            _log.ShowLogRequested += OnShowLogRequested;
    }

    private void OnQuitRequested(object? sender, EventArgs e) => Close();

    private void OnPreferencesOpenRequested(object? sender, EventArgs e) => preferencesWindow.Open(this, CreatePreferences);

    private WindowOwned? CreatePreferences()
    {
        if (_preferences is null)
            return null;

        return WithClipboardErrors(new WindowPreferences { DataContext = _preferences });
    }

    private void OnShowLogRequested(object? sender, EventArgs e) => logWindow.Open(this, CreateLog);

    private WindowOwned? CreateLog()
    {
        if (_log is null)
            return null;

        return WithClipboardErrors(new WindowLog { DataContext = _log });
    }

    // An event of an owned window does not bubble to this window.
    private WindowOwned WithClipboardErrors(WindowOwned window)
    {
        clipboardErrors?.Attach(window);
        return window;
    }

    // A press moves the window. A double click maximizes it, or restores it.
    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not ILogical source || IsInMenuOrButtons(source))
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        // Quick clicks keep counting: the clicks 3 and 4 are a second double click.
        if (e.ClickCount % 2 == 0)
            WindowCommands.MaximizeWindow(this);
        else
            BeginMoveDrag(e);
    }

    // A press in an open menu comes here too: the popup is a logical child of the menu, or of the button that opens it.
    private static bool IsInMenuOrButtons(ILogical source) =>
        source.FindLogicalAncestorOfType<MenuMain>(true) is not null
        || source.FindLogicalAncestorOfType<Button>(true) is not null
        || source.FindLogicalAncestorOfType<ToolbarWindow>(true) is not null;
}
