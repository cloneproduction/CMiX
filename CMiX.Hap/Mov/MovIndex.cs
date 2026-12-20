// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The tracks of a MOV file that the player uses: the first video track and the first audio track, if any.
internal sealed class MovIndex
{
    public MovIndex(MovTrack<VideoDescription> video, MovTrack<AudioDescription>? audio)
    {
        Video = video;
        Audio = audio;
    }

    public MovTrack<VideoDescription> Video { get; }

    public MovTrack<AudioDescription>? Audio { get; }
}
