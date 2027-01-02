// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking;

// Redis comes back empty. An engine can still play a show, and the project of the Studio is empty.
public sealed class SyncPeerEmptyStoreTests : IDisposable
{
    private readonly InMemorySyncStore _empty = new(2000000);
    private readonly WrappingSyncStore _studioStore;
    private readonly SyncPeer _studio;
    private WrappingSyncStore _engineStore;
    private Project _wall;
    private SyncPeer _engine;

    public SyncPeerEmptyStoreTests()
    {
        var provider = TestServiceProviderFactory.Create();
        _studioStore = new WrappingSyncStore(_empty);
        _studio = CreatePeer(provider.GetRequiredService<ISyncTarget>(), _studioStore, provider.GetRequiredService<ControlMessenger>());
        _studio.ListPeersEnabled = true;
    }

    public void Dispose()
    {
        _studio.Dispose();
        _engine?.Dispose();
    }

    [Fact]
    public async Task Start_WithAnEngineThatPlaysAShow_SendsNothingAndSaysWhy()
    {
        await StartTheShowAsync();

        StartTheStudio();
        await WaitForTheReasonAsync();
        await WaitForStoreChecksAsync(3);

        AssertTheShowIsKept();
    }

    [Fact]
    public async Task Push_AfterAStartWithAShow_SendsTheProjectAndClearsTheReason()
    {
        await StartTheShowAsync();
        StartTheStudio();
        await WaitForTheReasonAsync();

        await _studio.PushAsync();

        Assert.True(_studio.IsJoined);
        Assert.Empty(_studio.ErrorMessage);
        await WaitUntilAsync(() => ShownCompositions == 0, detail: () => $"engine={_engine.Status}");
    }

    // The outage is longer than the life of a peer key, and the Studio is back before the engine.
    [Fact]
    public async Task Reconnect_BeforeTheEngineIsBack_StillSendsNothing()
    {
        await StartTheShowAsync();
        StartTheStudio();
        await WaitForTheReasonAsync();

        for (var outage = 0; outage < 2; outage++)
        {
            _studioStore.SetFail(true);
            _engineStore.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected && !_engine.IsConnected);
            await WaitForNoPeerAsync();
            _studioStore.SetFail(false);
            await WaitUntilAsync(() => _studio.IsConnected);
            await WaitForStoreChecksAsync(2);
            _engineStore.SetFail(false);
            await WaitUntilAsync(() => _engine.IsConnected);
            await WaitForStoreChecksAsync(2);

            AssertTheShowIsKept();
        }
    }

    // The Studio is not in sync with the full store. Then Redis restarts with no data.
    [Fact]
    public async Task Pull_WithAnEngineThatPlaysAShow_SendsNothingAndSaysWhy()
    {
        await StartTheStudioNotInSyncAsync();
        await StartTheShowAsync();
        _studioStore.Replace(_empty);

        for (var pull = 0; pull < 2; pull++)
        {
            await _studio.JoinAsync();
            await WaitForStoreChecksAsync(2);

            AssertTheShowIsKept();
            Assert.True(_studio.CanPull);
        }
    }

    [Fact]
    public async Task Pull_WithoutAnEngine_Pushes()
    {
        await StartTheStudioNotInSyncAsync();
        await _empty.ConnectAsync(default);
        _studioStore.Replace(_empty);

        await _studio.JoinAsync();

        Assert.True(_studio.IsJoined);
        Assert.Equal(1, _studio.SentMessages);
    }

    // Another Studio sends its project while this one waits.
    [Fact]
    public async Task Pull_AfterTheStoreGotAProject_LoadsItAndClearsTheReason()
    {
        await StartTheShowAsync();
        StartTheStudio();
        await WaitForTheReasonAsync();
        await WriteEntryAndSnapshotAsync(_empty, ModelWithOneComposition());

        await _studio.JoinAsync();

        Assert.True(_studio.IsJoined);
        Assert.Empty(_studio.ErrorMessage);
        Assert.Equal(0, _studio.SentMessages);
    }

    [Fact]
    public async Task Start_AfterAStop_ForgetsTheShow()
    {
        await StartTheShowAsync();
        StartTheStudio();
        await WaitForTheReasonAsync();
        _studio.Stop();
        _engine.Dispose();
        await Task.WhenAll(_studio.Stopped, _engine.Stopped);
        // The stop closed the store.
        await _empty.ConnectAsync(default);
        await WaitForNoPeerAsync();

        StartTheStudio();

        await WaitUntilAsync(() => _studio.IsJoined, detail: () => $"status={_studio.Status}");
        Assert.Empty(_studio.ErrorMessage);
    }

    // An engine at position zero has no show. A Studio that crashed leaves its key for some seconds.
    [Theory]
    [InlineData("engine", 0)]
    [InlineData("studio", 1000001)]
    public async Task Start_WithAPeerThatPlaysNoShow_Pushes(string role, long position)
    {
        await _empty.ConnectAsync(default);
        var fields = PeerInfoFields.Of("Other", role, new StreamPosition(position, 0), null);
        await _empty.WritePeerAsync("other", fields, TimeSpan.FromMinutes(1));

        StartTheStudio();

        await WaitUntilAsync(() => _studio.IsJoined, detail: () => $"status={_studio.Status}");
        Assert.Equal(1, _studio.SentMessages);
    }

    private int ShownCompositions => _wall.CompositionManager.ManagerData.Items.Count;

    private void StartTheStudio() => _studio.Start(Options("Studio") with { Role = "studio" });

    private async Task StartTheStudioNotInSyncAsync()
    {
        var full = new InMemorySyncStore(1000000);
        await WriteEntryAndSnapshotAsync(full, ModelWithOneComposition());
        _studioStore.Replace(full);
        StartTheStudio();
        await WaitUntilAsync(() => _studio.Phase == SyncPhase.NotInSync, detail: () => $"status={_studio.Status}");
    }

    // The engine joins a show. Then Redis restarts with no data, and the engine writes its key again.
    private async Task StartTheShowAsync()
    {
        var full = new InMemorySyncStore(1000000);
        await WriteEntryAndSnapshotAsync(full, ModelWithOneComposition());
        _engineStore = new WrappingSyncStore(full);
        var provider = TestServiceProviderFactory.Create();
        _wall = provider.GetRequiredService<Project>();
        _engine = CreatePeer(provider.GetRequiredService<ISyncTarget>(), _engineStore, isWriter: false);
        _engine.StartAndJoin(Options("Engine") with { Role = "Engine" });
        await WaitUntilAsync(() => _engine.IsJoined && ShownCompositions == 1);

        await _empty.ConnectAsync(default);
        _engineStore.SetFail(true);
        await WaitUntilAsync(() => !_engine.IsConnected);
        _engineStore.Replace(_empty);
        _engineStore.SetFail(false);
        await WaitUntilAsync(() => _engine.IsConnected && PeerCount() == 1);
    }

    private int PeerCount() => _empty.ListPeersAsync().GetAwaiter().GetResult().Count;

    private Task WaitForNoPeerAsync() => WaitUntilAsync(() => PeerCount() == 0);

    private Task WaitForTheReasonAsync()
        => WaitUntilAsync(() => _studio.ErrorMessage == SyncPhaseText.ShowWithoutStore, detail: () => $"status={_studio.Status} error={_studio.ErrorMessage}");

    // Each store check begins with a write of the peer.
    private Task WaitForStoreChecksAsync(int count)
    {
        var start = _studioStore.PeerWrites;
        return WaitUntilAsync(() => _studioStore.PeerWrites >= start + count, detail: () => $"writes={_studioStore.PeerWrites}");
    }

    private void AssertTheShowIsKept()
    {
        Assert.Equal(1, ShownCompositions);
        Assert.Equal(SyncPhase.NotInSync, _studio.Phase);
        Assert.Equal(SyncPhaseText.ShowWithoutStore, _studio.ErrorMessage);
        Assert.Equal(0, _studio.SentMessages);
        Assert.Empty(_empty.Entries);
    }
}
