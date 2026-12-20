// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The gain of the audio output. It moves to its target by one fade length for the full scale, so a start, a stop,
// a jump and a change of Volume make no click.
internal sealed class GainRamp
{
    public const double FadeSeconds = 0.005;

    private float gain;
    private float step = 1;

    public float Gain => gain;

    public float Target { get; set; }

    public bool IsSilent => gain == 0;

    // The frames of one fade at the output rate.
    public double FadeFrames { get; private set; }

    public void SetOutputRate(int sampleRate)
    {
        FadeFrames = FadeSeconds * sampleRate;
        step = (float)(1 / Math.Max(1, FadeFrames));
    }

    // Moves the gain one output frame to the target and gives it.
    public float Next()
    {
        if (gain < Target)
            gain = Math.Min(Target, gain + step);
        else if (gain > Target)
            gain = Math.Max(Target, gain - step);
        return gain;
    }

    public void Silence()
    {
        gain = 0;
        Target = 0;
    }
}
