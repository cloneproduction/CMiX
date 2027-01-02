// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Sync.Peers;

// Counts the frames of the engine on the main loop. The store check reads the numbers on its own thread.
public sealed class FrameTimes
{
    private static readonly TimeSpan ShortestPeriod = TimeSpan.FromSeconds(0.5);

    private readonly TimeProvider _time;
    private readonly object _gate = new();

    private bool _hasStarted;
    private long _lastFrame;
    private long _periodStart;
    private int _frames;
    private TimeSpan _slowest;
    private FrameNumbers _numbers = new(null, null);

    public FrameTimes(TimeProvider time) => _time = time;

    // Runs once per frame. The first frame only starts the first period, because no earlier frame gives it a length.
    public void CountFrame()
    {
        lock (_gate)
        {
            var now = _time.GetTimestamp();
            if (_hasStarted)
            {
                var length = _time.GetElapsedTime(_lastFrame, now);
                if (length > _slowest)
                    _slowest = length;
                _frames++;
            }
            else
            {
                _hasStarted = true;
                _periodStart = now;
            }

            _lastFrame = now;
        }
    }

    // Gives the numbers since the last read and starts a new period. A period that is too short goes on, and the last numbers come again.
    public FrameNumbers Read()
    {
        lock (_gate)
        {
            if (!_hasStarted)
                return _numbers;

            var now = _time.GetTimestamp();
            var period = _time.GetElapsedTime(_periodStart, now);
            if (period < ShortestPeriod)
                return _numbers;

            // With no frame in the period, the engine hangs. The frame that did not end gives its length.
            if (_frames == 0)
                _slowest = _time.GetElapsedTime(_lastFrame, now);

            _numbers = new FrameNumbers(_frames / period.TotalSeconds, _slowest.TotalMilliseconds);
            _periodStart = now;
            _frames = 0;
            _slowest = TimeSpan.Zero;
            return _numbers;
        }
    }
}
