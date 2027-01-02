// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.DependencyInjection;
using CMiX.Core.Engine.Machine;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Core.Engine;

// The engine side of the sync for a vvvv patch. Start builds the services and starts the engine peer.
// Dispose stops the peer and closes the queue. The patch drains the queue once per frame.
public sealed class EngineHost : IDisposable
{
    private readonly Action<IServiceCollection> _overrideServices;
    private Running _running;
    private volatile bool _isPrimary;

    public EngineHost() : this(_ => { })
    {
    }

    // The tests use this to replace services, such as the store of the peer.
    internal EngineHost(Action<IServiceCollection> overrideServices)
    {
        _overrideServices = overrideServices;
    }

    public IServiceProvider ServiceProvider => _running?.Provider;

    public MainloopQueue MainloopQueue => _running?.Queue;

    // The patch can change it while the engine runs. The next write of the peer key tells it to the Studio.
    public bool IsPrimary
    {
        get => _isPrimary;
        set => _isPrimary = value;
    }

    public void Start(SyncOptions options, int readBatch = 256)
    {
        if (_running is not null)
            throw new InvalidOperationException("The engine host is already started.");

        var services = new ServiceCollection().AddCMiXCore();
        services.AddSingleton<IGraphicsCard, NvidiaCard>();
        _overrideServices(services);

        var provider = services.BuildServiceProvider();
        var time = provider.GetRequiredService<TimeProvider>();
        var frames = new FrameTimes(time);
        var load = new MachineLoad(time, provider.GetRequiredService<IGraphicsCard>(), ProcessorWin32.ReadTimes);
        var queue = new MainloopQueue(frames);
        var peer = provider.GetRequiredService<SyncPeer>();
        peer.SetReport(() => ReadReport(frames, load));
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        peer.StartAsEngineOnQueue(options, queue, readBatch);
        _running = new Running(provider, queue, load);
    }

    // Runs on the thread of the store check.
    private EngineReport ReadReport(FrameTimes frames, MachineLoad load)
    {
        var frameNumbers = frames.Read();
        var machineNumbers = load.Read();
        return new EngineReport
        {
            IsPrimary = IsPrimary,
            FramesPerSecond = frameNumbers.FramesPerSecond,
            SlowestFrame = frameNumbers.SlowestFrame,
            GpuPercent = machineNumbers.GpuPercent,
            VramUsed = machineNumbers.VramUsed,
            VramTotal = machineNumbers.VramTotal,
            CpuPercent = machineNumbers.CpuPercent
        };
    }

    public void Dispose()
    {
        var running = _running;
        _running = null;
        if (running is null)
            return;

        running.Provider.GetRequiredService<SyncPeer>().Stop();
        running.Queue.Close();
        running.Load.Dispose();
    }

    private sealed record Running(IServiceProvider Provider, MainloopQueue Queue, MachineLoad Load);
}
