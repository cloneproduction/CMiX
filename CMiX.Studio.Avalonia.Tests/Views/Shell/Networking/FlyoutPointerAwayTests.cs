using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

// The menu Resolve Sync of the Network panel closes when the pointer goes far away from it.
public class FlyoutPointerAwayTests
{
    private static void MoveFarAway(Window window)
    {
        window.MouseMove(new Point(window.Width - 10, window.Height - 10));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void MouseMove_FarFromResolveSync_ClosesTheMenu()
    {
        var provider = TestServiceProviderFactory.Create();
        var status = provider.GetRequiredService<NetworkStatus>();
        status.CanResolveSync = true;
        var view = new ToolbarNetwork { DataContext = status };
        var window = new Window { Content = view, Width = 1200, Height = 1000 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var button = view.FindControl<ButtonSyncStatus>("syncStatus")!.FindControl<Button>("syncButton")!;
        button.Flyout!.ShowAt(button);
        TestServiceProviderFactory.Pump();
        Assert.True(button.Flyout.IsOpen);

        MoveFarAway(window);

        Assert.False(button.Flyout.IsOpen);
        status.Peer.Dispose();
        window.Close();
    }
}
