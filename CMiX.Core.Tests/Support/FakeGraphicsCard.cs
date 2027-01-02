// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later


using CMiX.Core.Engine.Machine;

namespace CMiX.Core.Tests.Support;

// A graphics card that a test controls. It counts the calls, and it can fail or block.
internal sealed class FakeGraphicsCard : IGraphicsCard
{
    private int _reads;
    private int _frees;
    private int _inside;

    // A read waits while it is not set, as a driver that blocks.
    public ManualResetEventSlim Open { get; } = new(true);

    public GraphicsCardNumbers Numbers { get; set; } = new(29, 2000, 12000);
    public Exception Error { get; set; }
    public int Reads => Volatile.Read(ref _reads);
    public int Frees => Volatile.Read(ref _frees);
    public bool HasOverlap { get; private set; }

    public GraphicsCardNumbers Read()
    {
        Enter();
        Interlocked.Increment(ref _reads);
        Open.Wait(TimeSpan.FromSeconds(10));
        Interlocked.Decrement(ref _inside);
        if (Error is not null)
            throw Error;

        return Numbers;
    }

    public void Free()
    {
        Enter();
        Interlocked.Decrement(ref _inside);
        Interlocked.Increment(ref _frees);
    }

    private void Enter()
    {
        if (Interlocked.Increment(ref _inside) > 1)
            HasOverlap = true;
    }
}
