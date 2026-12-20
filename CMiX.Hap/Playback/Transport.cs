// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The values of the transport pins of the player node.
public sealed record Transport
{
    public const double MinSpeed = 0;
    public const double MaxSpeed = 10;

    private readonly double speed = 1;

    public bool Playing { get; init; }

    public PlayDirection Direction { get; init; }

    public PlayMode PlayMode { get; init; }

    // 1 is the normal speed. The value is clamped from 0 to 10, and NaN gives 0.
    public double Speed
    {
        get => speed;
        init => speed = ClampSpeed(value);
    }

    public long SeekFrame { get; init; }

    // True for one update: the playhead goes to SeekFrame.
    public bool DoSeek { get; init; }

    // The time of the shared clock at which the change happened. The playhead anchors a change at this time.
    // Null anchors a change at the time of the update that sees it.
    public double? ChangeTime { get; init; }

    private static double ClampSpeed(double value)
    {
        if (double.IsNaN(value))
            return MinSpeed;
        return Math.Clamp(value, MinSpeed, MaxSpeed);
    }
}
