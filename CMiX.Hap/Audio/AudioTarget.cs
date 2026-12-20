// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The clock position that the audio follows, published by the main thread at each update.
// Position is in clip audio frames at the Timestamp of the TimeProvider. Velocity is in clip frames per second:
// negative backward, 0 when paused, at Speed 0 or ended. Volume goes from 0 to 1.
// The audio plays the clock position of OffsetSeconds before the time of its buffer. Cycle tells what the audio does
// at the edges of the clip.
internal sealed record AudioTarget(
    AudioCycle Cycle,
    long Generation,
    long Timestamp,
    double Position,
    double Velocity,
    float Volume,
    double OffsetSeconds)
{
    public bool HasValues(
        AudioCycle cycle, long generation, double position, double velocity, float volume, double offsetSeconds)
    {
        return Cycle == cycle && Generation == generation && Position == position && Velocity == velocity
            && Volume == volume && OffsetSeconds == offsetSeconds;
    }

    // The cycle position of the clock at this moment of the time provider, minus the audio offset.
    public double CyclePositionAt(TimeProvider time)
    {
        var elapsed = (double)(time.GetTimestamp() - Timestamp) / time.TimestampFrequency;
        var start = Cycle.PositionOf(Position, Velocity);
        var velocity = Cycle.VelocityOf(Velocity);
        return Cycle.Wrap(start + velocity * (elapsed - OffsetSeconds));
    }
}
