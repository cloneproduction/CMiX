// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using System.Linq;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Keyboard;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Drag;

namespace CMiX.Studio.Avalonia.Views.Windows
{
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

        // A class handler runs before the Tab navigation, so Ctrl+Tab in a text box moves the focus to the next panel.
        private void OnKeyDownAfterTextBox(KeyEventArgs e) => textGuard.RunPausedBinding(e);

        // The panel keys of the window (Window.*, Tree.Focus) run its commands. The key bindings read it when the XAML loads.
        public PanelFocusCycle? PanelFocus { get; }

        private readonly WindowCloseRules? closeRules;

        public MainWindow(PanelFocusCycle panelFocus, StudioSettingsFile settingsFile, WindowContext context, WindowCloseRules closeRules)
        {
            PanelFocus = panelFocus;
            this.closeRules = closeRules;
            textGuard = Build();
            WindowContext.SetContext(this, context);
            Closed += (_, _) => settingsFile.SaveCurrent();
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
            if (closeRules == null || closeRules.ClosesNow())
                return;

            e.Cancel = true;
            if (await closeRules.AskToCloseAsync())
                Close();
        }

        private MainMenu? _menu;

        private Preferences? _preferences;

        private WindowPreferences? preferencesWindow;

        // The Quit entry of the menu closes the window through OnClosing, so unsaved changes are asked about first.
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_menu != null)
                _menu.QuitRequested -= OnQuitRequested;
            if (_preferences != null)
                _preferences.OpenRequested -= OnPreferencesOpenRequested;
            _menu = (DataContext as Main)?.MainMenu;
            _preferences = (DataContext as Main)?.Preferences;
            if (_menu != null)
                _menu.QuitRequested += OnQuitRequested;
            if (_preferences != null)
                _preferences.OpenRequested += OnPreferencesOpenRequested;
        }

        private void OnQuitRequested(object? sender, EventArgs e) => Close();

        // Posted after the close of the menu, so the menu does not take the focus back from the Preferences window.
        private void OnPreferencesOpenRequested(object? sender, EventArgs e) =>
            Dispatcher.UIThread.Post(ShowPreferences, DispatcherPriority.Background);

        // One Preferences window, owned by this window. When it is open, it comes to the front.
        private void ShowPreferences()
        {
            if (preferencesWindow != null)
            {
                preferencesWindow.Activate();
                return;
            }

            if (_preferences == null)
                return;

            preferencesWindow = new WindowPreferences { DataContext = _preferences };
            preferencesWindow.Closed += OnPreferencesClosed;
            preferencesWindow.Show(this);
        }

        private void OnPreferencesClosed(object? sender, EventArgs e)
        {
            if (preferencesWindow != null)
                preferencesWindow.Closed -= OnPreferencesClosed;
            preferencesWindow = null;
        }

        private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.Source is ILogical source &&
                source.FindLogicalAncestorOfType<Windows.ToolbarWindow>(true) != null)
                return;

            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                BeginMoveDrag(e);
        }
    }
}
