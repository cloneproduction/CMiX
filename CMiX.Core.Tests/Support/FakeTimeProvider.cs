// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // A clock for tests. One send interval of ValueSync is 1000 ticks.
    internal sealed class FakeTimeProvider : TimeProvider
    {
        private readonly List<FakeTimer> _timers = new();

        public long Now { get; set; }

        public int TimerCount => _timers.Count;

        public override long GetTimestamp() => Now;

        public override long TimestampFrequency => 60_000;

        public override ITimer CreateTimer(TimerCallback callback, object state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new FakeTimer(this, () => callback(state));
            timer.Change(dueTime, period);
            _timers.Add(timer);
            return timer;
        }

        // A timer does not fire when Now moves: the test fires it.
        public void FireDueTimers()
        {
            foreach (var timer in _timers.ToArray())
                timer.FireWhenDue();
        }

        // Fires once for each Change.
        private sealed class FakeTimer : ITimer
        {
            private readonly FakeTimeProvider _time;
            private readonly Action _fire;
            private long _dueAt;

            public FakeTimer(FakeTimeProvider time, Action fire)
            {
                _time = time;
                _fire = fire;
            }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                _dueAt = _time.Now + (long)(dueTime.TotalSeconds * _time.TimestampFrequency);
                return true;
            }

            public void FireWhenDue()
            {
                if (_time.Now < _dueAt)
                    return;
                _dueAt = long.MaxValue;
                _fire();
            }

            public void Dispose() => _time._timers.Remove(this);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
