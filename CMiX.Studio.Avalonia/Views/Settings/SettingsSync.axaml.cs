// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia.Controls;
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
        }

        private void Unhook(SettingsSyncViewModel viewModel)
        {
            viewModel.Peer.PropertyChanged -= Peer_PropertyChanged;
        }

        private void Peer_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not SyncPeer peer) return;

            // The menu Resolve Sync acts on the store, so it must not outlive the connection.
            if (e.PropertyName == nameof(SyncPeer.IsConnected) && !peer.IsConnected)
                syncButton.Flyout?.Hide();
        }
    }
}
