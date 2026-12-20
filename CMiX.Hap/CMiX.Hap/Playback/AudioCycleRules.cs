// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;

namespace CMiX.Hap.Playback;

// The audio cycle of a play mode, with the clip length of the playhead in audio frames.
internal static class AudioCycleRules
{
    public static AudioCycle Of(PlayMode mode, long totalTicks, long timescale, double sampleRate)
    {
        var clipFrames = (long)Math.Round((double)totalTicks * sampleRate / timescale);
        return new AudioCycle(EdgeOf(mode), clipFrames);
    }

    private static AudioEdge EdgeOf(PlayMode mode)
    {
        if (mode == PlayMode.Loop)
            return AudioEdge.Loop;
        if (mode == PlayMode.PingPong)
            return AudioEdge.PingPong;
        return AudioEdge.Stop;
    }
}
