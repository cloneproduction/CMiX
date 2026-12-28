using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Status;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

public class SettingsSyncTests
{
    // The peer is not connected, so the button reads Not in sync. Push is disabled then, and it is still the entry under the pointer.
    [AvaloniaFact]
    public void Press_TheSyncButton_OpensResolveSyncWithPushUnderThePointer()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        // The room above the view keeps the edge of the screen from stopping the menu, so the test does not depend on the place of the button.
        var view = new SettingsSync { DataContext = provider.GetRequiredService<SyncSetup>(), Margin = new Thickness(0, 200, 0, 0) };
        var window = new Window { Content = view, Width = 400, Height = 600 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var button = view.FindControl<Button>("syncButton")!;
        var press = PointerInput.CenterOf(window, button);

        PointerInput.Press(window, button, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.True(button.Flyout!.IsOpen);
        var presenter = window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single();
        var entries = presenter.GetVisualDescendants().OfType<MenuItem>().ToList();
        Assert.Equal("Resolve Sync", PopupTitle.GetText(presenter));
        Assert.Equal(["Send to engine", "Load from engine"], entries.Select(entry => entry.Header));
        var push = entries[0];
        var pushTop = push.PointToScreen(default).Y;
        var pushBottom = push.PointToScreen(new Point(0, push.Bounds.Height)).Y;
        var pointer = window.PointToScreen(press).Y;
        Assert.True(pointer >= pushTop && pointer < pushBottom, $"The pointer {pointer} is not on the entry Send to engine {pushTop} to {pushBottom}.");

        button.Flyout.Hide();
        peer.Dispose();
        window.Close();
    }

    // The detail of another error is technical and stays as it is, also when it holds a | or is a word of CMiX.
    [AvaloniaTheory]
    [InlineData(SyncPhaseText.OlderStoreOfWriter, SyncPhaseText.OlderStoreOfWriter, "Redis 中的数据来自旧版 CMiX。\"发送到渲染引擎\"会用当前打开的项目替换它。")]
    [InlineData(StoreBehindException.Text, StoreBehindException.Text, "Redis 中的数据较旧。")]
    [InlineData("No connection to 10.0.0.1:6379", "Sync error: No connection to 10.0.0.1:6379", "同步出错：No connection to 10.0.0.1:6379")]
    [InlineData("Timeout | inst: 0 | mgr: 10", "Sync error: Timeout | inst: 0 | mgr: 10", "同步出错：Timeout | inst: 0 | mgr: 10")]
    [InlineData("Blur", "Sync error: Blur", "同步出错：Blur")]
    public void PeerError_LanguageChangedTwoTimes_TranslatesTheSentenceAndKeepsTheDetail(string message, string english, string chinese)
    {
        var provider = TestServiceProviderFactory.Create();
        using var peer = provider.GetRequiredService<SyncPeer>();
        var view = new SettingsSync { DataContext = provider.GetRequiredService<SyncSetup>() };
        var window = new Window { Content = view, Width = 400, Height = 600 };
        window.Show();
        peer.ErrorMessage = message;
        TestServiceProviderFactory.Pump();
        var error = view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "peerErrorText");

        for (var i = 0; i < 2; i++)
            LanguageScope.ChangeTwoTimes(() => Assert.Equal(chinese, error.Text), () => Assert.Equal(english, error.Text));

        peer.ErrorMessage = string.Empty;
        TestServiceProviderFactory.Pump();
        Assert.False(error.IsVisible);

        window.Close();
    }

    [AvaloniaFact]
    public void Press_EscapeInResolveSync_ClosesTheMenu()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        var view = new SettingsSync { DataContext = provider.GetRequiredService<SyncSetup>() };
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
}
