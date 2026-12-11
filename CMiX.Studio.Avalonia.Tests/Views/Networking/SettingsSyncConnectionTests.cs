// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Networking;
using CMiX.Studio.Avalonia.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Networking;
using CMiX.UI.Controls.Toggles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Networking
{
    public class SettingsSyncConnectionTests
    {
        [AvaloniaFact]
        public void Show_TheCredentialNameAndToggle_DisableUserAndPassword()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var view = new SettingsSyncConnection { DataContext = provider.GetRequiredService<SyncSetup>() };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var toggle = view.FindControl<ToggleButtonCaptioned>("useCredentialManagerBox");
            var nameBox = view.FindControl<TextBox>("credentialNameBox");
            var userBox = view.FindControl<TextBox>("userBox");
            var passwordBox = view.FindControl<TextBox>("passwordBox");
            Assert.NotNull(toggle);
            Assert.NotNull(nameBox);
            Assert.NotNull(userBox);
            Assert.NotNull(passwordBox);

            toggle!.IsChecked = true;
            nameBox!.Text = "MyRedis";
            TestServiceProviderFactory.Pump();
            Assert.False(userBox!.IsEnabled);
            Assert.False(passwordBox!.IsEnabled);

            nameBox.Text = "";
            TestServiceProviderFactory.Pump();
            Assert.True(userBox.IsEnabled);
            Assert.True(passwordBox.IsEnabled);

            nameBox.Text = "MyRedis";
            toggle.IsChecked = false;
            TestServiceProviderFactory.Pump();
            Assert.True(userBox.IsEnabled);
            Assert.True(passwordBox.IsEnabled);

            peer.Dispose();
            window.Close();
        }

        [AvaloniaFact]
        public void Connect_ABadPort_ShowsTheErrorText()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var viewModel = provider.GetRequiredService<SyncSetup>();
            var view = new SettingsSyncConnection { DataContext = viewModel };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var errorText = view.FindControl<TextBlock>("errorText")!;

            viewModel.Port = "abc";
            viewModel.ConnectCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.True(errorText.IsEffectivelyVisible);
            Assert.Equal("The port must be a whole number above zero.", errorText.Text);

            peer.Dispose();
            window.Close();
        }

        [AvaloniaFact]
        public void LoadConnection_AfterAnError_ClearsTheErrorText()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var viewModel = provider.GetRequiredService<SyncSetup>();
            var view = new SettingsSyncConnection { DataContext = viewModel };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var errorText = view.FindControl<TextBlock>("errorText")!;
            var errorPanel = (StackPanel)errorText.Parent!;
            viewModel.Port = "abc";
            viewModel.ConnectCommand.Execute(null);
            TestServiceProviderFactory.Pump();
            Assert.NotEmpty(errorText.Text!);

            viewModel.LoadConnectionCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Empty(errorText.Text!);
            Assert.True(errorPanel.Bounds.Height >= 40);

            peer.Dispose();
            window.Close();
        }
    }
}
