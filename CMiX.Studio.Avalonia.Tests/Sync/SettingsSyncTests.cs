using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Networking;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using CMiX.UI.Popups;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Sync
{
    public class SettingsSyncTests
    {
        [AvaloniaFact]
        public void Show_TheCredentialNameAndToggle_DisableUserAndPassword()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SettingsSyncViewModel>() };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var connection = view.FindControl<ExpanderIndented>("connectionExpander")!;
            connection.IsExpanded = true;
            TestServiceProviderFactory.Pump();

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

        // The peer is not connected, so the button reads Not in sync. Push is disabled then, and it is still the row under the pointer.
        [AvaloniaFact]
        public void Press_TheSyncButton_OpensResolveSyncWithPushUnderThePointer()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SettingsSyncViewModel>() };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var button = view.FindControl<Button>("syncButton")!;
            var press = PointerInput.CenterOf(window, button);

            PointerInput.Press(window, button, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.Flyout!.IsOpen);
            var presenter = window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single();
            var rows = presenter.GetVisualDescendants().OfType<MenuItem>().ToList();
            Assert.Equal("Resolve Sync", PopupTitle.GetText(presenter));
            Assert.Equal(new object[] { "Push", "Pull" }, rows.Select(row => row.Header));
            var push = rows[0];
            var pushTop = push.PointToScreen(default).Y;
            var pushBottom = push.PointToScreen(new Point(0, push.Bounds.Height)).Y;
            var pointer = window.PointToScreen(press).Y;
            Assert.True(pointer >= pushTop && pointer < pushBottom, $"The pointer {pointer} is not on the row Push {pushTop} to {pushBottom}.");

            button.Flyout.Hide();
            peer.Dispose();
            window.Close();
        }

        [AvaloniaFact]
        public void Press_EscapeInResolveSync_ClosesTheMenu()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SettingsSyncViewModel>() };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var button = view.FindControl<Button>("syncButton")!;
            button.Flyout!.ShowAt(button);
            TestServiceProviderFactory.Pump();
            Assert.True(button.Flyout.IsOpen);

            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            TestServiceProviderFactory.Pump();

            Assert.False(button.Flyout.IsOpen);
            peer.Dispose();
            window.Close();
        }

        [AvaloniaFact]
        public void Connect_ABadPort_ShowsTheErrorText()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var viewModel = provider.GetRequiredService<SettingsSyncViewModel>();
            var view = new SettingsSync { DataContext = viewModel };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var connection = view.FindControl<ExpanderIndented>("connectionExpander")!;
            connection.IsExpanded = true;
            TestServiceProviderFactory.Pump();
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
            var viewModel = provider.GetRequiredService<SettingsSyncViewModel>();
            var view = new SettingsSync { DataContext = viewModel };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var connection = view.FindControl<ExpanderIndented>("connectionExpander")!;
            connection.IsExpanded = true;
            TestServiceProviderFactory.Pump();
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
