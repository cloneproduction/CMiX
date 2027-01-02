// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Tempo;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A Studio that can receive the beats of an engine. The peer runs on a store in memory, and the clock and the messages are fakes.
internal sealed class FakeEngineBeats : IDisposable
{
    private const string Prefix = "cmix:test:enginebeats";

    private readonly FakeTimeProvider time = new();

    public FakeEngineBeats()
    {
        Provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new InMemorySyncStore());
            services.AddSingleton<TimeProvider>(time);
        });
        Messages = Provider.GetRequiredService<FakeLatestMessages>();
        Peer = Provider.GetRequiredService<SyncPeer>();
        MasterBeat = Provider.GetRequiredService<MasterBeat>();
        Animations = Provider.GetRequiredService<BeatAnimations>();

        Provider.GetRequiredService<EngineMessages>().Attach(Peer);
        Animations.Attach();
        Peer.Start(SyncOptions.Defaults with { KeyPrefix = Prefix });
    }

    public IServiceProvider Provider { get; }

    public FakeLatestMessages Messages { get; }

    public SyncPeer Peer { get; }

    public MasterBeat MasterBeat { get; }

    public BeatAnimations Animations { get; }

    public void Receive(double beats) =>
        Messages.Set($"{Prefix}:engine:beat", new LatestMessage(MessagePackSerialization.Serialize(beats).ToArray(), time.Now));

    public void Advance(double milliseconds) => time.Now += (long)(milliseconds * time.TimestampFrequency / 1000);

    public void Dispose()
    {
        Peer.Stop();
        Provider.GetRequiredService<TempFolder>().Dispose();
    }
}
