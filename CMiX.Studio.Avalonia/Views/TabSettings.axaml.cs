// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views
{
    // The settings of the app. It opens its Shortcuts section when the MainViewModel asks for it.
    public partial class TabSettings : UserControl
    {
        private MainViewModel? watched;

        public TabSettings()
        {
            InitializeComponent();
        }

        // The Shortcuts section opens. It comes into view after the layout, when the panel and the section have their size.
        public void ShowShortcuts()
        {
            shortcutsExpander.IsExpanded = true;
            Dispatcher.UIThread.Post(() => shortcutsExpander.BringIntoView(), DispatcherPriority.Background);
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
                watched.PropertyChanged -= OnViewModelChanged;

            watched = viewModel;
            if (watched == null)
                return;

            watched.PropertyChanged += OnViewModelChanged;
            ShowRequestedShortcuts();
        }

        private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.IsShortcutsSectionRequested))
                ShowRequestedShortcuts();
        }

        // The request can come before this panel exists: a new TabSettings reads it when it is attached.
        private void ShowRequestedShortcuts()
        {
            if (watched is not { IsShortcutsSectionRequested: true })
                return;

            ShowShortcuts();
            watched.IsShortcutsSectionRequested = false;
        }
    }
}
