// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

public class SyncPhaseToIsConnectingConverterTests
{
    private static object Convert(object? phase) =>
        new SyncPhaseToIsConnectingConverter().Convert(phase, typeof(bool), null, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(SyncPhase.Connecting)]
    [InlineData(SyncPhase.Reconnecting)]
    public void Convert_AConnectAttempt_GivesTrue(SyncPhase phase)
    {
        Assert.Equal(true, Convert(phase));
    }

    [Theory]
    [InlineData(SyncPhase.NotStarted)]
    [InlineData(SyncPhase.Checking)]
    [InlineData(SyncPhase.Joining)]
    [InlineData(SyncPhase.Pushing)]
    [InlineData(SyncPhase.NotInSync)]
    [InlineData(SyncPhase.Connected)]
    [InlineData(null)]
    public void Convert_AnyOtherPhase_GivesFalse(SyncPhase? phase)
    {
        Assert.Equal(false, Convert(phase));
    }

    [AvaloniaFact]
    public void Dot_APeerThatConnects_HasTheConnectingClass()
    {
        var status = TestServiceProviderFactory.Create().GetRequiredService<NetworkStatus>();
        var peer = status.Peer;
        var button = new ButtonSyncStatus { DataContext = status };
        var window = new Window { Content = button, Width = 300, Height = 100 };
        window.Show();
        peer.Start(SyncOptions.Defaults with { Port = 1, KeyPrefix = "cmix:test-isconnecting" });

        try
        {
            Dispatcher.UIThread.RunJobs();
            var dot = button.GetVisualDescendants().OfType<Ellipse>().Single(ellipse => ellipse.IsEffectivelyVisible);

            Assert.Equal(SyncPhase.Connecting, peer.Phase);
            Assert.Contains("connecting", dot.Classes);
        }
        finally
        {
            peer.Dispose();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SettingsSyncStatusDot_APeerThatConnects_HasTheConnectingClass()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        var view = new SettingsSyncStatus { DataContext = provider.GetRequiredService<SyncSetup>() };
        var window = new Window { Content = view, Width = 400, Height = 600 };
        window.Show();
        peer.Start(SyncOptions.Defaults with { Port = 1, KeyPrefix = "cmix:test-isconnecting" });

        try
        {
            Dispatcher.UIThread.RunJobs();
            var connectionTheme = Application.Current!.FindResource("EllipseSyncConnection");
            var dot = view.GetVisualDescendants().OfType<Ellipse>().Single(ellipse => ellipse.Theme == connectionTheme);

            Assert.Equal(SyncPhase.Connecting, peer.Phase);
            Assert.Contains("connecting", dot.Classes);
        }
        finally
        {
            peer.Dispose();
            window.Close();
        }
    }
}
