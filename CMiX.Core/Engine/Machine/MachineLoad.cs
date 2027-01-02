// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;

namespace CMiX.Core.Engine.Machine;

// The load of the graphics card and of the processor. A task reads them, so a driver that blocks delays no caller.
internal sealed class MachineLoad : IDisposable
{
    private static readonly TimeSpan OldestNumbers = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan ShortestProcessorPeriod = TimeSpan.FromSeconds(0.5);
    private static readonly TimeSpan CardRetryDelay = TimeSpan.FromSeconds(60);
    private static readonly MachineNumbers NoNumbers = new(null, null, null, null);

    private readonly TimeProvider _time;
    private readonly IGraphicsCard _card;
    private readonly Func<ProcessorTimes> _readProcessor;

    // Guards the last numbers and the start of a read. Nobody holds it during a call of the driver.
    private readonly object _gate = new();
    // Holds a read of the card and its free. A driver that blocks keeps it, so the engine thread never takes it.
    private readonly object _cardGate = new();

    private volatile bool _isDisposed;
    private MachineNumbers _numbers = NoNumbers;
    private long _readAt;

    // Only the task of the read uses these.
    private ProcessorTimes _lastTimes;
    private long _processorReadAt;
    private double? _cpuPercent;
    private long? _cardFailedAt;

    public MachineLoad(TimeProvider time, IGraphicsCard card, Func<ProcessorTimes> readProcessor)
    {
        _time = time;
        _card = card;
        _readProcessor = readProcessor;
    }

    // The read that runs, or the last one.
    public Task Running { get; private set; } = Task.CompletedTask;

    // Gives the last finished numbers at once, and starts the next read when none runs.
    public MachineNumbers Read()
    {
        lock (_gate)
        {
            if (_isDisposed)
                return NoNumbers;

            var numbers = _numbers;
            if (_time.GetElapsedTime(_readAt) > OldestNumbers)
                numbers = NoNumbers;

            if (Running.IsCompleted)
                Running = Task.Run(ReadMachine);

            return numbers;
        }
    }

    private void ReadMachine()
    {
        var cpuPercent = ReadProcessor();
        var card = ReadCard();

        lock (_gate)
        {
            _numbers = new MachineNumbers(card?.GpuPercent, card?.VramUsed, card?.VramTotal, cpuPercent);
            _readAt = _time.GetTimestamp();
        }
    }

    // The busy part since the last read. Null at the first read. A period that is too short goes on, and the last number comes again.
    private double? ReadProcessor()
    {
        try
        {
            var earlier = _lastTimes;
            if (earlier is not null && _time.GetElapsedTime(_processorReadAt) < ShortestProcessorPeriod)
                return _cpuPercent;

            _lastTimes = _readProcessor();
            _processorReadAt = _time.GetTimestamp();
            _cpuPercent = earlier is null ? null : _lastTimes.BusyPercentSince(earlier);
            return _cpuPercent;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            return null;
        }
    }

    private GraphicsCardNumbers ReadCard()
    {
        lock (_cardGate)
        {
            // The card can be free already, and a read would open it again.
            if (_isDisposed || IsWaitingForCard())
                return null;

            try
            {
                var numbers = _card.Read();
                _cardFailedAt = null;
                return numbers;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                FreeCard();
                _cardFailedAt = _time.GetTimestamp();
                return null;
            }
        }
    }

    private bool IsWaitingForCard() => _cardFailedAt is { } failedAt && _time.GetElapsedTime(failedAt) < CardRetryDelay;

    private void FreeCard()
    {
        lock (_cardGate)
        {
            try
            {
                _card.Free();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
        }
    }

    // Returns at once. A task frees the card, because it waits for a read that still runs.
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
        }

        _ = Task.Run(FreeCard);
    }
}
