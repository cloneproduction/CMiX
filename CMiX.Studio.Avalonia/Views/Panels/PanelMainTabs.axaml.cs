// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views
{
    // The tabs of the app with the master beat under them.
    public partial class PanelMainTabs : UserControl
    {
        private MainViewModel? watched;

        public PanelMainTabs()
        {
            InitializeComponent();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Watch(DataContext as MainViewModel);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            Watch(null);
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (this.IsAttachedToVisualTree())
                Watch(DataContext as MainViewModel);
        }

        private void Watch(MainViewModel? viewModel)
        {
            if (watched != null)
            {
                watched.SettingsShowRequested -= OnSettingsShowRequested;
                watched.ShortcutsShowRequested -= OnShortcutsShowRequested;
            }

            watched = viewModel;
            if (watched != null)
            {
                watched.SettingsShowRequested += OnSettingsShowRequested;
                watched.ShortcutsShowRequested += OnShortcutsShowRequested;
            }
        }

        // Only the tabs of the side panel at the requested place answer.
        private bool IsAt(PanelSidePosition position) => this.FindAncestorOfType<PanelSide>()?.Position == position;

        private void OnSettingsShowRequested(object? sender, PanelSidePosition position)
        {
            if (IsAt(position))
                mainTabs.SelectedItem = settingsTab;
        }

        private void OnShortcutsShowRequested(object? sender, PanelSidePosition position)
        {
            if (!IsAt(position))
                return;

            mainTabs.SelectedItem = settingsTab;
            settingsPanel.ShowShortcuts();
        }
    }
}
