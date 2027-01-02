// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking;

// An engine writes its report in its key, and the Studio reads it in the list of the peers.
public sealed class SyncPeerReportTests : IDisposable
{
    // The key lives longer than each test, so a number that goes away was removed by a write.
    private static readonly SyncTimings LongKeys = Fast with { PeerTimeToLive = TimeSpan.FromSeconds(30) };

    private static readonly EngineReport First = new() { IsPrimary = true, FramesPerSecond = 60, GpuPercent = 29 };
    private static readonly EngineReport Second = new() { FramesPerSecond = 30, CpuPercent = 17.5 };

    private readonly InMemorySyncStore _store = new();
    private readonly SyncPeer _studio;
    private readonly SyncPeer _engine;

    public SyncPeerReportTests()
    {
        _studio = CreatePeer(new RecordingSyncTarget(), _store);
        _studio.Timings = LongKeys;
        _studio.ListPeersEnabled = true;
        _engine = CreatePeer(new RecordingSyncTarget(), _store, isWriter: false);
        _engine.Timings = LongKeys;
    }

    public void Dispose()
    {
        _engine.Dispose();
        _studio.Dispose();
    }

    private void StartBoth()
    {
        _studio.Start(Options("Studio"));
        _engine.StartAndJoin(Options("Engine"));
    }

    private PeerInfo InTheList(SyncPeer peer) => PeersOf(_studio).FirstOrDefault(info => info.PeerID == peer.PeerID.ToString());

    private Task WaitForReportAsync(EngineReport report)
        => WaitUntilAsync(() => InTheList(_engine) is { } engine && engine.Report == report, detail: () => $"engine={InTheList(_engine)}");

    [Fact]
    public async Task Peers_OfTheStudio_ShowTheReportOfTheEngine()
    {
        _engine.SetReport(() => First);

        StartBoth();

        await WaitForReportAsync(First);
        await WaitUntilAsync(() => InTheList(_studio) is not null);
        Assert.Null(InTheList(_studio)?.Report);
    }

    [Fact]
    public async Task SetReport_AfterStart_ShowsTheReport()
    {
        StartBoth();
        await WaitForReportAsync(null);

        _engine.SetReport(() => First);
        await WaitForReportAsync(First);

        _engine.SetReport(() => Second);
        await WaitForReportAsync(Second);
    }

    // A cancel that is not of the run must not end the store check.
    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(OperationCanceledException))]
    public async Task Report_ThatThrowsTwoTimes_RemovesTheNumbersThenGivesThemAgain(Type error)
    {
        var throws = 0;
        _engine.SetReport(() => First);
        StartBoth();
        await WaitForReportAsync(First);

        _engine.SetReport(() =>
        {
            Interlocked.Increment(ref throws);
            throw (Exception)Activator.CreateInstance(error);
        });
        await WaitUntilAsync(() => Volatile.Read(ref throws) >= 2);
        await WaitForReportAsync(null);
        Assert.True(_engine.IsJoined);

        _engine.SetReport(() => Second);
        await WaitForReportAsync(Second);
    }

    [Fact]
    public async Task Report_ThatIsNull_RemovesTheNumbers()
    {
        _engine.SetReport(() => First);
        StartBoth();
        await WaitForReportAsync(First);

        _engine.SetReport(() => null);

        await WaitForReportAsync(null);
    }
}
