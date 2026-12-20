// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Immutable;

namespace CMiX.Hap.Playback;

// The frames that the main thread wants from the reader thread, the nearest first. Direction is the sign of the play
// order, 0 for no motion. Generation is the generation of the playhead anchor. AudioFrame is the audio position in
// clip audio frames. Two requests with the same frames in the same order are equal.
internal sealed record ReaderRequest(ImmutableArray<long> Frames, int Direction, PlayMode Mode, long Generation, long AudioFrame)
{
    public bool Equals(ReaderRequest? other)
    {
        if (other is null)
            return false;
        return Frames.AsSpan().SequenceEqual(other.Frames.AsSpan())
            && Direction == other.Direction
            && Mode == other.Mode
            && Generation == other.Generation
            && AudioFrame == other.AudioFrame;
    }

    public override int GetHashCode() => HashCode.Combine(Frames.Length, Direction, Mode, Generation, AudioFrame);
}
