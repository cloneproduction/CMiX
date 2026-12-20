// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The renderer that the audio thread reads. At Close and at a new clip, the old renderer fades out with its gain
// ramp before the switch, so the sound makes no click. The new renderer fades in as at Play. Two renderers never mix.
// Next takes no lock, makes no allocation and throws no exception.
internal sealed class RendererSwitch
{
    private AudioRenderer? wanted;
    private AudioRenderer? playing;

    // Main thread: the renderer of the open clip, or null for silence.
    public void Play(AudioRenderer? next)
    {
        var last = wanted;
        if (next == last)
            return;
        last?.FadeOut();
        Volatile.Write(ref wanted, next);
    }

    // Audio thread: the renderer of the next buffer. The playing renderer stays until its fade out ends.
    public AudioRenderer? Next()
    {
        var latest = Volatile.Read(ref wanted);
        if (latest != playing && (playing == null || playing.IsSilent))
            playing = latest;
        return playing;
    }
}
