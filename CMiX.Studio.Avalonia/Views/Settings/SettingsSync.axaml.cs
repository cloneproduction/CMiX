// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.Core.Networking;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views.Settings
{
    public partial class SettingsSync : UserControl
    {
        public SettingsSync()
        {
            InitializeComponent();
        }

        private SettingsSyncViewModel? _viewModel;

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (_viewModel != null)
                Unhook(_viewModel);
            _viewModel = DataContext as SettingsSyncViewModel;

            if (_viewModel == null) return;

            Hook(_viewModel);
            _viewModel.ShowEndpointCommand.Execute(null);
        }

        private void Hook(SettingsSyncViewModel viewModel)
        {
            viewModel.Peer.PropertyChanged += Peer_PropertyChanged;
            viewModel.ConnectionApplied += ViewModel_ConnectionApplied;
        }

        private void Unhook(SettingsSyncViewModel viewModel)
        {
            viewModel.Peer.PropertyChanged -= Peer_PropertyChanged;
            viewModel.ConnectionApplied -= ViewModel_ConnectionApplied;
        }

        private void Peer_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not SyncPeer peer) return;

            // The menu Resolve Sync acts on the store, so it must not outlive the connection.
            if (e.PropertyName == nameof(SyncPeer.IsConnected) && !peer.IsConnected)
                syncButton.Flyout?.Hide();
        }

        // The Connection section closes after a connect and after Cancel. It loads the fields of the peer each time it opens.
        private void ViewModel_ConnectionApplied(object? sender, EventArgs e) => connectionExpander.IsExpanded = false;

        private void ConnectionExpander_Expanded(object? sender, RoutedEventArgs e) => _viewModel?.LoadConnectionCommand.Execute(null);

        private void CancelConnection_Click(object sender, RoutedEventArgs e) => connectionExpander.IsExpanded = false;
    }
}
