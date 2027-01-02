// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.SyncPeerPhases;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class RunningShowTests : IDisposable
{
    private static readonly StreamPosition AboveTheTail = new(9, 0);

    private readonly IServiceProvider provider = TestServiceProviderFactory.Create();
    private readonly List<bool> changes = [];
    private RunningShow? show;
    private SyncPeerPhases? phases;

    public void Dispose() => phases?.Dispose();

    // As in the Studio: this class gets a reading before the list of the engines.
    private (RunningShow Show, SyncPeerPhases Phases) Create(bool isListFirst = false)
    {
        if (isListFirst)
            phases = new SyncPeerPhases(provider);
        show = provider.GetRequiredService<RunningShow>();
        show.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RunningShow.IsShown))
                changes.Add(show.IsShown);
        };
        phases ??= new SyncPeerPhases(provider);
        return (show, phases);
    }

    [AvaloniaTheory]
    [InlineData(SyncPhase.NotStarted)]
    [InlineData(SyncPhase.Connecting)]
    [InlineData(SyncPhase.Reconnecting)]
    [InlineData(SyncPhase.Checking)]
    [InlineData(SyncPhase.Joining)]
    [InlineData(SyncPhase.Pushing)]
    [InlineData(SyncPhase.NotInSync)]
    [InlineData(SyncPhase.Connected)]
    [InlineData(SyncPhase.UpdateNeeded)]
    [InlineData(SyncPhase.OlderStore)]
    public void IsShown_InEachPhase_NeedsNotInSyncAndAnEngineThatRuns(SyncPhase phase)
    {
        var (show, phases) = Create();
        phases.Show(phase);
        Assert.Equal(phase, provider.GetRequiredService<SyncPeer>().Phase);
        Assert.Null(provider.GetRequiredService<NetworkStatus>().Engines.RunningCount);
        Assert.False(show.IsShown);

        phases.Read();
        Assert.False(show.IsShown);

        phases.Read(Engine());
        // A reading comes only on a connection, so the phases without one are tested for their phase only.
        Assert.Equal(phase == SyncPhase.NotInSync, show.IsShown);
    }

    // The two conditions are different on purpose: the question protects the wall, and the box offers a project.
    [AvaloniaFact]
    public async Task IsShown_AnUnknownNumberOfEngines_IsFalseWhileTheQuestionAsks()
    {
        var (show, phases) = Create();
        var prompt = provider.GetRequiredService<FakeRunningShowPrompt>();
        phases.Show(SyncPhase.Checking);

        Assert.False(await provider.GetRequiredService<RunningShowQuestion>().ConfirmAsync("Open it?", "Open"));
        Assert.Single(prompt.Asked);
        Assert.False(show.IsShown);

        phases.Show(SyncPhase.NotInSync);
        Assert.Null(provider.GetRequiredService<NetworkStatus>().Engines.RunningCount);
        Assert.False(show.IsShown);
    }

    [AvaloniaFact]
    public void IsShown_TheKeyOfTheEngineEnds_IsFalse()
    {
        var (show, phases) = Create();
        phases.Show(SyncPhase.NotInSync);
        phases.Read(Engine());
        Assert.True(show.IsShown);

        phases.Read();

        Assert.False(show.IsShown);
    }

    [AvaloniaTheory]
    [InlineData(SyncPhase.OlderStore)]
    [InlineData(SyncPhase.Reconnecting)]
    [InlineData(SyncPhase.Joining)]
    [InlineData(SyncPhase.Connected)]
    public void IsShown_ThePhaseChanges_IsFalse(SyncPhase next)
    {
        var (show, phases) = Create();
        phases.Show(SyncPhase.NotInSync);
        phases.Read(Engine());

        phases.Show(next);

        Assert.False(show.IsShown);
        Assert.Equal([true, false], changes);
    }

    [AvaloniaFact]
    public void IsShown_EditsThatWaitWhileJoined_IsNeverTrue()
    {
        var (show, phases) = Create();
        phases.Show(SyncPhase.Connected);
        phases.Read(Engine());

        phases.ReadAt(AboveTheTail, Engine());

        Assert.False(show.IsShown);
        Assert.Empty(changes);
    }

    // Redis came back with an older project or empty, and the engine keeps the show.
    [AvaloniaTheory]
    [InlineData(false, 5)]
    [InlineData(true, 5)]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    public void IsShown_APeerAboveTheTail_IsNeverTrueInEachOrder(bool isListFirst, long tail)
    {
        var (show, phases) = Create(isListFirst);
        phases.Show(SyncPhase.NotInSync);

        for (var round = 0; round < 2; round++)
        {
            phases.ReadAt(new StreamPosition(tail, 0), Engine(position: AboveTheTail));
            Assert.Equal(1, provider.GetRequiredService<NetworkStatus>().Engines.RunningCount);
            Assert.False(show.IsShown);
            phases.ReadAt(new StreamPosition(tail, 0));
        }

        Assert.Empty(changes);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void IsShown_ThePeerIsNoLongerAboveTheTail_IsTrue(bool isListFirst)
    {
        var (show, phases) = Create(isListFirst);
        phases.Show(SyncPhase.NotInSync);
        phases.Read(Engine(position: AboveTheTail));

        phases.ReadAt(AboveTheTail, Engine(position: AboveTheTail));

        Assert.True(show.IsShown);
    }

    // The key of this peer can hold the position before a pull.
    [AvaloniaFact]
    public void IsShown_OnlyTheOwnKeyAboveTheTail_IsTrue()
    {
        var (show, phases) = Create();
        phases.Show(SyncPhase.NotInSync);
        var own = new PeerInfo(provider.GetRequiredService<SyncPeer>().PeerID.ToString(), "Studio", "studio", "PC", AboveTheTail, SyncProtocol.Version);

        phases.Read(Engine(), own);
        Assert.True(show.IsShown);

        phases.Read(Engine(), own with { PeerID = "other" });
        Assert.False(show.IsShown);
    }

    [AvaloniaFact]
    public void IsShown_AfterALostConnection_WaitsForAReading()
    {
        var (show, phases) = Create();
        phases.Show(SyncPhase.NotInSync);
        phases.Read(Engine());
        phases.Show(SyncPhase.Reconnecting);

        phases.Show(SyncPhase.NotInSync);
        Assert.Equal(1, provider.GetRequiredService<NetworkStatus>().Engines.RunningCount);
        Assert.False(show.IsShown);

        phases.Read(Engine());
        Assert.True(show.IsShown);
    }

    // The peer is connected and not joined for a moment before its start check.
    [AvaloniaFact]
    public void IsShown_AReadingBeforeTheStartCheck_WaitsForTheEndOfTheCheck()
    {
        var (show, phases) = Create();
        for (var round = 1; round <= 2; round++)
        {
            phases.ShowAtOnce(SyncPhase.Reconnecting);
            phases.ShowAtOnce(SyncPhase.NotInSync);
            phases.Read(Engine());
            Assert.False(show.IsShown);

            phases.Show(SyncPhase.NotInSync);
            Assert.True(show.IsShown);
        }

        Assert.Equal([true, false, true], changes);
    }

    // No start check follows here: another Studio pushed its project while this one was joined.
    [AvaloniaFact]
    public void IsShown_AJoinedPeerThatLeavesAfterAReconnect_IsTrueAfterAReading()
    {
        var (show, phases) = Create();
        phases.ShowAtOnce(SyncPhase.Connected);
        phases.LoseConnectionWhileJoined();
        phases.ShowAtOnce(SyncPhase.Connected);
        phases.ShowAtOnce(SyncPhase.NotInSync);
        Assert.False(show.IsShown);

        phases.Read(Engine());

        Assert.True(show.IsShown);
    }

    [AvaloniaFact]
    public void HostName_WithAndWithoutAPrimary_IsThePcOfThePrimary()
    {
        var (show, phases) = Create();
        phases.Show(SyncPhase.NotInSync);

        phases.Read(Engine("DL-WALL-01", isPrimary: false));
        Assert.True(show.IsShown);
        Assert.Null(show.HostName);

        phases.Read(Engine("DL-WALL-01", isPrimary: false), Engine("DL-WALL-02"));
        Assert.Equal("DL-WALL-02", show.HostName);
    }
}
