// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Engine;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Engine;

public sealed class MachineLoadTests : IDisposable
{
    private const long Second = 60_000;

    private static readonly MachineNumbers NoNumbers = new(null, null, null, null);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _time = new() { Now = 100 * Second };
    private readonly FakeCard _card = new();
    private readonly FakeProcessor _processor = new();
    private readonly MachineLoad _load;

    public MachineLoadTests() => _load = new MachineLoad(_time, _card, _processor.ReadTimes);

    public void Dispose()
    {
        _card.Open.Set();
        _processor.Open.Set();
        _load.Dispose();
    }

    private MachineNumbers ReadAfter(double seconds)
    {
        _time.Now += (long)Math.Round(seconds * Second);
        return _load.Read();
    }

    // Gives the numbers of the last read, and waits for the end of the read that it starts.
    private async Task<MachineNumbers> ReadToTheEndAfterAsync(double seconds)
    {
        var numbers = ReadAfter(seconds);
        await _load.Running.WaitAsync(WaitLimit);
        return numbers;
    }

    [Fact]
    public async Task Read_ThreeTimes_GivesTheCardThenAlsoTheProcessor()
    {
        Assert.Equal(NoNumbers, await ReadToTheEndAfterAsync(0));

        // The processor needs two reads for its first number.
        Assert.Equal(new MachineNumbers(29, 2000, 12000, null), await ReadToTheEndAfterAsync(2));

        _card.Numbers = new GraphicsCardNumbers(17, 3000, 12000);
        Assert.Equal(new MachineNumbers(29, 2000, 12000, 25), await ReadToTheEndAfterAsync(2));
        Assert.Equal(new MachineNumbers(17, 3000, 12000, 25), await ReadToTheEndAfterAsync(2));
    }

    [Fact]
    public async Task Read_WithAMissingDriverTwoTimes_TriesAgainOnlyAfterSixtySeconds()
    {
        _card.Error = new DllNotFoundException("nvml.dll");
        await ReadToTheEndAfterAsync(0);

        for (var failure = 1; failure <= 2; failure++)
        {
            for (var read = 1; read <= 29; read++)
                Assert.Null((await ReadToTheEndAfterAsync(2)).GpuPercent);

            Assert.Equal(failure, _card.Reads);
            Assert.Equal(new MachineNumbers(null, null, null, 25), await ReadToTheEndAfterAsync(1.9));
            Assert.Equal(failure, _card.Reads);

            // The first try after the second failure works.
            if (failure == 2)
                _card.Error = null;
            await ReadToTheEndAfterAsync(0.1);
            Assert.Equal(failure + 1, _card.Reads);
        }

        Assert.Equal(new MachineNumbers(29, 2000, 12000, 25), await ReadToTheEndAfterAsync(2));
        Assert.Equal(4, _card.Reads);
    }

    [Fact]
    public async Task Read_AfterAFailureOfTheCard_DropsItsNumbersAndFreesIt()
    {
        await ReadToTheEndAfterAsync(0);
        await ReadToTheEndAfterAsync(2);
        Assert.Equal(0, _card.Frees);

        _card.Error = new InvalidOperationException("The error of the driver.");
        Assert.Equal(29, (await ReadToTheEndAfterAsync(2)).GpuPercent);

        Assert.Equal(new MachineNumbers(null, null, null, 25), await ReadToTheEndAfterAsync(2));
        Assert.Equal(1, _card.Frees);
    }

    [Fact]
    public async Task Read_WithAProcessorThatFails_KeepsTheCard()
    {
        _processor.Error = new InvalidOperationException("The error of Windows.");
        await ReadToTheEndAfterAsync(0);
        Assert.Equal(new MachineNumbers(29, 2000, 12000, null), await ReadToTheEndAfterAsync(2));
        Assert.Equal(new MachineNumbers(29, 2000, 12000, null), await ReadToTheEndAfterAsync(2));

        _processor.Error = null;
        await ReadToTheEndAfterAsync(2);
        await ReadToTheEndAfterAsync(2);
        Assert.Equal(25, (await ReadToTheEndAfterAsync(2)).CpuPercent);
    }

    [Fact]
    public async Task Read_WithADriverThatBlocks_GivesTheLastNumbersForSixSeconds()
    {
        await ReadToTheEndAfterAsync(0);
        await ReadToTheEndAfterAsync(2);
        var last = new MachineNumbers(29, 2000, 12000, 25);

        _card.Open.Reset();
        Assert.Equal(last, ReadAfter(2));
        await WaitUntilAsync(() => _card.Reads == 3);
        Assert.Equal(last, ReadAfter(2));
        Assert.Equal(last, ReadAfter(2));
        Assert.Equal(NoNumbers, ReadAfter(0.1));
        Assert.Equal(NoNumbers, ReadAfter(60));
        Assert.Equal(3, _card.Reads);

        _card.Open.Set();
        await _load.Running.WaitAsync(WaitLimit);
        Assert.Equal(last, await ReadToTheEndAfterAsync(0));
        Assert.Equal(4, _card.Reads);
    }

    [Fact]
    public async Task Read_AfterALongPause_GivesNoOldNumbers()
    {
        await ReadToTheEndAfterAsync(0);

        Assert.Equal(NoNumbers, await ReadToTheEndAfterAsync(6.1));
        Assert.Equal(29, (await ReadToTheEndAfterAsync(2)).GpuPercent);
    }

    [Fact]
    public async Task Dispose_DuringARead_ReturnsAndFreesTheCardAfterTheRead()
    {
        await ReadToTheEndAfterAsync(0);
        _card.Open.Reset();
        ReadAfter(2);
        await WaitUntilAsync(() => _card.Reads == 2);

        // The driver still blocks when these calls return.
        _load.Dispose();
        _load.Dispose();
        Assert.Equal(NoNumbers, ReadAfter(0));
        await Task.Delay(50);
        Assert.Equal(0, _card.Frees);

        _card.Open.Set();
        await WaitUntilAsync(() => _card.Frees == 1);
        await _load.Running.WaitAsync(WaitLimit);
        Assert.False(_card.HasOverlap);
        Assert.Equal(NoNumbers, ReadAfter(2));
        Assert.Equal(2, _card.Reads);
    }

    // The read waits before the card, and the free comes first.
    [Fact]
    public async Task Dispose_BeforeTheReadOfTheCard_DoesNotOpenItAgain()
    {
        _processor.Open.Reset();
        _load.Read();

        _load.Dispose();
        await WaitUntilAsync(() => _card.Frees == 1);
        _processor.Open.Set();
        await _load.Running.WaitAsync(WaitLimit);

        Assert.Equal(0, _card.Reads);
    }

    [Fact]
    public async Task Dispose_TwoTimes_FreesTheCardOnceAndStartsNoRead()
    {
        await ReadToTheEndAfterAsync(0);

        _load.Dispose();
        _load.Dispose();
        await WaitUntilAsync(() => _card.Frees == 1);

        Assert.Equal(NoNumbers, await ReadToTheEndAfterAsync(2));
        Assert.Equal(NoNumbers, await ReadToTheEndAfterAsync(2));
        Assert.Equal(1, _card.Reads);
        Assert.Equal(1, _card.Frees);
    }

    private sealed class FakeCard : IGraphicsCard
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
            Open.Wait(WaitLimit);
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

    // One quarter of the time is busy between two reads.
    private sealed class FakeProcessor
    {
        private ProcessorTimes _times = new(0, 0, 0);

        public ManualResetEventSlim Open { get; } = new(true);
        public Exception Error { get; set; }

        public ProcessorTimes ReadTimes()
        {
            Open.Wait(WaitLimit);
            if (Error is not null)
                throw Error;

            _times = new ProcessorTimes(_times.Idle + 750, _times.Kernel + 800, _times.User + 200);
            return _times;
        }
    }
}
