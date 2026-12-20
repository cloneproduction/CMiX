// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The frame that the player shows, and the choice of the next one from the frame window. Main thread only.
// Choose shows the frame of the position, else the nearest decoded frame before it in play order, but never a frame
// before the shown frame. After a jump to a new generation, it shows the last decoded frame of an older generation
// when that generation is newer than the shown one, else it keeps the last frame.
internal sealed class ShownFrame
{
    private long generation;

    // Null before the first decoded frame and after the end in PlayOnceAndEject. A new reference means a new frame.
    public ClipFrame? Frame { get; private set; }

    // The count of the updates in which the frame of the position was not decoded yet.
    public long LateCount { get; private set; }

    public void Clear()
    {
        Frame = null;
        LateCount = 0;
    }

    // The window still holds the frames of the last request here, so the frames of the gaps are there.
    public void Choose(ClipSession open, PlayheadPosition position, Transport transport, double engineFramesPerSecond)
    {
        if (!position.HasFrame)
        {
            open.Window.ReleaseLease();
            Frame = null;
            return;
        }
        var wanted = open.Playhead.Anchor.Generation;
        if (IsShown(position.Frame, wanted))
            return;
        var step = ReadAheadRules.StepOf(transport.Speed, open.Info.FramesPerSecond, engineFramesPerSecond);
        Span<long> candidates = stackalloc long[ReadAheadRules.BehindCountOf(step)];
        var count = ReadAheadRules.FramesBehind(
            position.Frame, position.AudioDirection, transport.PlayMode, open.Reader.FrameCount, candidates);
        var newer = CandidatesAfterTheShownFrame(candidates[..count], wanted);
        if (!open.Window.TryLeaseFirst(newer, wanted, out var decoded)
            && !open.Window.TryLeaseNewestBefore(wanted, out decoded))
        {
            LateCount++;
            return;
        }
        if (decoded.Frame != position.Frame)
            LateCount++;
        Frame = new ClipFrame(decoded.Frame, decoded.Layout, decoded.Bytes);
        generation = decoded.Generation;
    }

    private bool IsShown(long index, long wanted)
    {
        return Frame != null && Frame.Index == index && generation == wanted;
    }

    // The candidates up to the shown frame, which is not included, so the picture never goes back in play order.
    private ReadOnlySpan<long> CandidatesAfterTheShownFrame(ReadOnlySpan<long> candidates, long wanted)
    {
        for (var index = 0; index < candidates.Length; index++)
        {
            if (IsShown(candidates[index], wanted))
                return candidates[..index];
        }
        return candidates;
    }
}
