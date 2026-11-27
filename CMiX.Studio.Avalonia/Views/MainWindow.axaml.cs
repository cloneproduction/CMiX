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
using CMiX.UI.Behaviors;
using Avalonia.LogicalTree;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views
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

        private readonly PanelFocusCycle? panelFocus;
        private readonly StatusNotice? notifications;

        public MainWindow(PanelFocusCycle panelFocus, StatusNotice notifications, StudioSettingsFile settingsFile) : this()
        {
            this.panelFocus = panelFocus;
            this.notifications = notifications;
            Closed += (_, _) => settingsFile.SaveCurrent();
        }

        public MainWindow()
        {
            InitializeComponent();
            Closing += OnClosing;
            splitterPanels.DragCompleted += OnSplitterPanelsDragCompleted;
            InstallToggleDrag();
            // A text box gets Ctrl+Z first. A key that it does not handle still undoes or redoes the project (see OnKeyDownAfterTextBox).
            textGuard = KeyBindingTextGuard.Install(this);
        }

        private readonly KeyBindingTextGuard textGuard;

        // The window opens on the right edge of the screen, as high as the working area. A program can turn this off.
        public bool DockOnOpen { get; set; } = true;

        protected override void OnOpened(EventArgs e)
        {
            panelFocus?.Attach(this);
            notifications?.Attach(panelNotification);
            if (DockOnOpen)
                WindowDock.DockRight(this);
            base.OnOpened(e);
        }

        // A drag over the visibility or the mask buttons sets them all to one state. The whole drag is one undo step.
        private void InstallToggleDrag()
        {
            var toggleDrag = new ToggleDragBehavior();
            toggleDrag.BeginStroke = () => (DataContext as MainViewModel)?.BeginUndoCapture();
            Interaction.GetBehaviors(this).Add(toggleDrag);
        }

        // The cross button, Alt+F4 and the close command all end here. With unsaved changes the close is
        // put off until the user has answered. The window then closes for good, without asking again.
        private bool closing;

        private async void OnClosing(object? sender, WindowClosingEventArgs e)
        {
            // A close while the prompt is open does not ask again.
            if (closing)
            {
                e.Cancel = true;
                return;
            }

            if (DataContext is not MainViewModel { ProjectFile.HasUnsavedChanges: true } viewModel)
                return;

            e.Cancel = true;

            closing = true;
            if (!await viewModel.ProjectFile.AskToDiscardAsync())
            {
                closing = false;
                return;
            }

            Closing -= OnClosing;
            Close();
        }

        private MainMenuViewModel? _menu;

        // The Quit row of the menu closes the window through OnClosing, so unsaved changes are asked about first.
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_menu != null)
                _menu.QuitRequested -= OnQuitRequested;
            _menu = (DataContext as MainViewModel)?.MainMenu;
            if (_menu != null)
                _menu.QuitRequested += OnQuitRequested;
            if (DataContext is MainViewModel viewModel)
                ApplyColumnShare(viewModel.Interface.LeftColumnShare);
        }

        // The columns keep the share in star units, so the share stays the same when the window changes its size.
        private void ApplyColumnShare(double leftShare)
        {
            var columns = gridPanels.ColumnDefinitions;
            columns[0].Width = new GridLength(leftShare, GridUnitType.Star);
            columns[2].Width = new GridLength(1 - leftShare, GridUnitType.Star);
        }

        // The share is saved once, when the drag of the splitter ends.
        private void OnSplitterPanelsDragCompleted(object? sender, VectorEventArgs e)
        {
            if (DataContext is not MainViewModel viewModel)
                return;

            var columns = gridPanels.ColumnDefinitions;
            var total = columns[0].ActualWidth + columns[2].ActualWidth;
            var leftShare = columns[0].ActualWidth / total;
            if (!InterfaceState.IsShare(leftShare))
                return;

            ApplyColumnShare(leftShare);
            viewModel.Interface.LeftColumnShare = leftShare;
        }

        private void OnQuitRequested(object? sender, EventArgs e) => Close();

        private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.Source is ILogical source &&
                source.FindLogicalAncestorOfType<Windows.MainWindowController>(true) != null)
                return;

            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                BeginMoveDrag(e);
        }
    }
}
