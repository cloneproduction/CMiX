// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Engine.Tempo;

[ProcessNode]
public class ClockLFO
{
    private DateTime _referenceTime = DateTime.UtcNow;
    private DateTime? _pausedAt;
    private int _lastCycle;
    private float _periodSeconds;

    public float Update(float periodSeconds, bool pause, bool reset, out bool onNewCycle, out int cycleCount)
    {
        if (reset)
        {
            _referenceTime = DateTime.UtcNow;
            _pausedAt = null;
            _lastCycle = 0;
        }

        if (pause && _pausedAt is null)
        {
            _pausedAt = DateTime.UtcNow;
        }
        else if (!pause && _pausedAt is not null)
        {
            _referenceTime += DateTime.UtcNow - _pausedAt.Value;
            _pausedAt = null;
        }

        var now = _pausedAt ?? DateTime.UtcNow;
        KeepPlaceOnNewPeriod(now, periodSeconds);
        var totalCycles = (now - _referenceTime).TotalSeconds / periodSeconds;
        var currentCycle = (int)Math.Floor(totalCycles);

        onNewCycle = currentCycle > _lastCycle;
        cycleCount = currentCycle;
        _lastCycle = currentCycle;

        return (float)(totalCycles - currentCycle);
    }

    // Moves the reference time so that the number of played cycles stays the same.
    private void KeepPlaceOnNewPeriod(DateTime now, float periodSeconds)
    {
        if (!float.IsFinite(periodSeconds) || periodSeconds <= 0 || periodSeconds == _periodSeconds)
            return;

        if (_periodSeconds > 0)
            _referenceTime = now - (now - _referenceTime) * ((double)periodSeconds / _periodSeconds);

        _periodSeconds = periodSeconds;
    }
}
