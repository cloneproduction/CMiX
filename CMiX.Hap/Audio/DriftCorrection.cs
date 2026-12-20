// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// Pulls the audio position to the clock position. The error is the clock position minus the audio position, in clip
// frames, along the play direction: a positive error means that the audio is late.
// A small error changes the speed of the audio a little. A large error asks for a jump with a fade.
internal static class DriftCorrection
{
    public const double MaxCorrection = 0.005;
    public const double DeadBandSeconds = 0.002;
    public const double CatchUpSeconds = 1;
    public const double JumpSeconds = 0.1;

    public static bool IsJump(double errorFrames, double sampleRate)
    {
        return Math.Abs(errorFrames) > JumpSeconds * sampleRate;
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
