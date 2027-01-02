// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Logs;

public class OtherStudioWatcherTests
{
    private static PeerInfo PeerOf(string id, string name, string role) =>
        new(id, name, role, "VENUE-PC", StreamPosition.Zero, SyncProtocol.Version);

    private static string[] WarningsOf(Log log) =>
        log.All.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Text).ToArray();

    [AvaloniaFact]
    public void Attach_AnotherStudioInTwoChecks_SendsOneWarning()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        var log = provider.GetRequiredService<Log>();
        var other = PeerOf(Guid.NewGuid().ToString(), "Laptop", "studio");
        provider.GetRequiredService<OtherStudioWatcher>().Attach();

        peer.Peers.Add(other);
        peer.Peers.Clear();
        peer.Peers.Add(other);

        Assert.Equal(["Another Studio is on this show: Laptop on VENUE-PC."], WarningsOf(log));
        Assert.Equal(1, log.All.Single(entry => entry.Level == LogLevel.Warning).Count);
    }

    [AvaloniaFact]
    public void Attach_TheOwnStudioAndAnEngineInTheList_SendsNoWarning()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        var log = provider.GetRequiredService<Log>();
        provider.GetRequiredService<OtherStudioWatcher>().Attach();

        peer.Peers.Add(PeerOf(peer.PeerID.ToString(), "Studio", "studio"));
        peer.Peers.Add(PeerOf(Guid.NewGuid().ToString(), "Engine", "engine"));

        Assert.Empty(WarningsOf(log));
    }

    [AvaloniaFact]
    public void Attach_AStudioAlreadyInTheList_SendsTheWarning()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        var log = provider.GetRequiredService<Log>();
        peer.Peers.Add(PeerOf(Guid.NewGuid().ToString(), "Laptop", "studio"));

        provider.GetRequiredService<OtherStudioWatcher>().Attach();

        Assert.Single(WarningsOf(log));
    }

    // The entry is read after the language is English again: a line keeps the language that it had when it was written.
    [AvaloniaFact]
    public void Attach_AnotherStudioInChinese_PutsTheHostFirstAndKeepsTheLine()
    {
        var provider = TestServiceProviderFactory.Create();
        var peer = provider.GetRequiredService<SyncPeer>();
        var log = provider.GetRequiredService<Log>();
        provider.GetRequiredService<OtherStudioWatcher>().Attach();

        LanguageScope.RunInChinese(() => peer.Peers.Add(PeerOf(Guid.NewGuid().ToString(), "Laptop", "studio")));

        Assert.Equal(["另一个 Studio 也在此演出中：VENUE-PC 上的 Laptop。"], WarningsOf(log));
    }
}
