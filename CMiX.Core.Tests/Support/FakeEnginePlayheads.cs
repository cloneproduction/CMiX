// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Tests.Support;

// One modulator that can receive its playhead from an engine. The peer runs on a store in memory, and the clocks and the messages are fakes.
internal sealed class FakeEnginePlayheads : IAsyncDisposable
{
    private const string Prefix = "cmix:test:playheads";

    private readonly FakeTimeProvider _time = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());

    public FakeEnginePlayheads(Type modulatorType)
    {
        var provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<TimeProvider>(_time);
            services.AddSingleton<ILatestMessages>(Messages);
            services.AddSingleton(_peer);
        });
        provider.GetRequiredService<EngineMessages>().Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });

        Modulator = (TimedModulatorBase)provider.GetRequiredService<ControlFactory>().Create(modulatorType);
        Modulator.AnimatedDouble = Beat;
    }

    public FakeLatestMessages Messages { get; } = new();

    public FakeAnimatedDouble Beat { get; } = new();

    public TimedModulatorBase Modulator { get; }

    // The playhead at the time of the clock of the Studio.
    public double Playhead => Modulator.PlayheadAt(Beat.ElapsedMilliseconds);

    // The engine sends the loops that it played, with the fraction.
    public void Receive(double loops)
    {
        var cycle = Math.Floor(loops);
        var payload = MessagePackSerialization.Serialize((1234.5, Spread.Create(loops - cycle, cycle))).ToArray();
        Messages.Set($"{Prefix}:modulators:ModulatorOutput:{Modulator.ID}:Playhead", new LatestMessage(payload, _time.Now));
    }

    public void Wait(int milliseconds)
    {
        WaitInPause(milliseconds);
        Beat.ElapsedMilliseconds += milliseconds;
    }

    // The clock of the Studio holds, and the messages get older.
    public void WaitInPause(int milliseconds) => _time.Now += milliseconds * _time.TimestampFrequency / 1000;

    public void Resync() => Beat.ResyncMilliseconds = Beat.ElapsedMilliseconds;

    public async ValueTask DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }
}
