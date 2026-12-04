// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Networking;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Sync
{
    public class SyncPhaseToConnectTextConverterTests
    {
        private static object Convert(object? phase) =>
            new SyncPhaseToConnectTextConverter().Convert(phase, typeof(string), null, CultureInfo.InvariantCulture);

        [Fact]
        public void Convert_Connecting_GivesConnectingWithDots()
        {
            var text = Convert(SyncPhase.Connecting);

            Assert.Equal("Connecting...", text);
        }

        [Theory]
        [InlineData(SyncPhase.NotStarted)]
        [InlineData(SyncPhase.Reconnecting)]
        [InlineData(SyncPhase.Connected)]
        [InlineData(SyncPhase.NotInSync)]
        [InlineData(null)]
        public void Convert_AnyOtherPhase_GivesConnect(SyncPhase? phase)
        {
            var text = Convert(phase);

            Assert.Equal("Connect", text);
        }

        [AvaloniaFact]
        public void ConnectButton_APeerNotStarted_ReadsConnect()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SettingsSyncViewModel>() };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            view.FindControl<ExpanderIndented>("connectionExpander")!.IsExpanded = true;
            TestServiceProviderFactory.Pump();
            var content = view.FindControl<Button>("connectButton")!.Content;

            Assert.Equal("Connect", content);
            peer.Dispose();
            window.Close();
        }

        [AvaloniaFact]
        public void ConnectButton_APeerThatConnects_ReadsConnectingWithDots()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SettingsSyncViewModel>() };
            var window = new Window { Content = view, Width = 400, Height = 600 };
            window.Show();
            peer.Start(SyncOptions.Defaults with { Port = 1, KeyPrefix = "cmix:test-connecttext" });

            try
            {
                view.FindControl<ExpanderIndented>("connectionExpander")!.IsExpanded = true;
                Dispatcher.UIThread.RunJobs();
                var content = view.FindControl<Button>("connectButton")!.Content;

                Assert.Equal(SyncPhase.Connecting, peer.Phase);
                Assert.Equal("Connecting...", content);
            }
            finally
            {
                peer.Dispose();
                window.Close();
            }
        }
    }
}
