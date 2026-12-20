// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The tracks of a MOV file that the player uses: the first video track and the first audio track, if any.
internal sealed class MovIndex
{
    public MovIndex(MovTrack<VideoDescription> video, MovTrack<AudioDescription>? audio, string audioError, int movieTimescale)
    {
        Video = video;
        Audio = audio;
        AudioError = audioError;
        MovieTimescale = movieTimescale;
    }

    // Ticks per second of the movie, from mvhd: the unit of the edit durations. 0 when the file has no mvhd atom.
    public int MovieTimescale { get; }

    public MovTrack<VideoDescription> Video { get; }

    public MovTrack<AudioDescription>? Audio { get; }

    // Why the first audio track cannot be read. Empty when the track is read and when the file has none.
    public string AudioError { get; }
}
