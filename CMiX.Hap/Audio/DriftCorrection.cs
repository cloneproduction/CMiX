// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// Pulls the audio position to the clock position. The error is the clock position minus the audio position, in clip
// frames, along the play direction: a positive error means that the audio is late.
// A small error changes the speed of the audio a little. A large error asks for a jump with a fade.
// The speed follows the smoothed error, so a buffer that the audio engine asks for early or late does not change it.
internal static class DriftCorrection
{
    public const double MaxCorrection = 0.005;
    public const double DeadBandSeconds = 0.002;
    public const double CatchUpSeconds = 1;
    public const double JumpSeconds = 0.1;
    public const double SmoothingSeconds = 0.5;

    // The error along the direction. On a cycle the error is the shortest way round it, so a wrap is no error.
    // A cycle length of 0 means no cycle.
    public static double ErrorOf(double clock, double position, double cycleLength, int direction)
    {
        var difference = clock - position;
        if (cycleLength > 0)
            difference -= cycleLength * Math.Round(difference / cycleLength);
        return difference * direction;
    }

    public static bool IsJump(double errorFrames, double sampleRate)
    {
        return Math.Abs(errorFrames) > JumpSeconds * sampleRate;
    }

    // The smoothed error after one more buffer of bufferSeconds: a low pass with the time SmoothingSeconds.
    public static double Smooth(double smoothed, double errorFrames, double bufferSeconds)
    {
        if (double.IsNaN(errorFrames) || double.IsNaN(bufferSeconds) || bufferSeconds <= 0)
            return smoothed;
        var weight = 1 - Math.Exp(-bufferSeconds / SmoothingSeconds);
        return smoothed + (errorFrames - smoothed) * weight;
    }

    // The factor of the audio speed: 1 inside the dead band, else from 1 - MaxCorrection to 1 + MaxCorrection.
    public static double FactorOf(double errorFrames, double sampleRate)
    {
        var deadBand = DeadBandSeconds * sampleRate;
        if (double.IsNaN(errorFrames) || Math.Abs(errorFrames) <= deadBand)
            return 1;
        var outside = errorFrames - Math.CopySign(deadBand, errorFrames);
        var correction = outside / (CatchUpSeconds * sampleRate);
        return 1 + Math.Clamp(correction, -MaxCorrection, MaxCorrection);
    }
}
