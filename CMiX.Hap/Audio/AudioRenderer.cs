// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// Fills the output buffers of the audio thread with the audio of one clip at the clock position.
// The main thread publishes the target. The audio thread reads the ring through the resampler, follows the clock with
// the drift correction, and fades with the gain ramp. Read takes no lock, makes no allocation, reads no file and
// throws no exception.
// The position is on the cycle of the target: Loop and PingPong go on at an edge with no fade, Stop fades out there.
internal sealed class AudioRenderer
{
    private readonly SampleBlockCache cache;
    private readonly GainRamp ramp;
    private readonly TimeProvider time;
    private readonly long frameCount;
    private readonly long shortGapFrames;
    private readonly float[] clipFrame;
    private readonly float[] silentFrame;
    private AudioTarget? target;
    private double position;
    private AudioCycle playingCycle;
    private long playingGeneration;
    private int playingDirection;
    private double lastStep;
    private double smoothedError;
    private bool jumpPending;

    public AudioRenderer(SampleRing ring, double sampleRate, long frameCount, TimeProvider time)
        : this(ring, sampleRate, frameCount, 0, time)
    {
    }

    // frameCount is the length of the audio track. On a cycle that is longer than the audio by shortGapFrames at the
    // most, the last audio frame fills the gap, so a loop has no hole. A longer gap is silent.
    public AudioRenderer(SampleRing ring, double sampleRate, long frameCount, long shortGapFrames, TimeProvider time)
    {
        cache = new SampleBlockCache(ring);
        ramp = new GainRamp();
        this.time = time;
        this.frameCount = frameCount;
        this.shortGapFrames = shortGapFrames;
        SampleRate = sampleRate;
        clipFrame = new float[ring.ChannelCount];
        silentFrame = new float[ring.ChannelCount];
    }

    public double SampleRate { get; }

    public int ChannelCount => clipFrame.Length;

    // The cycle position of the next output frame. Only the audio thread and the tests read it.
    public double Position => position;

    public AudioTarget? Target => Volatile.Read(ref target);

    // Audio thread: true when the output gain is 0.
    public bool IsSilent => ramp.IsSilent;

    // Main thread: the clock position at this moment. A target that does not move and has the same values stays.
    public void Publish(
        AudioCycle cycle, long generation, double clipPosition, double velocity, float volume, double offsetSeconds)
    {
        var current = Volatile.Read(ref target);
        if (current != null && velocity == 0 && current.HasValues(cycle, generation, clipPosition, velocity, volume, offsetSeconds))
            return;
        var next = new AudioTarget(
            cycle, generation, time.GetTimestamp(), clipPosition, velocity, volume, offsetSeconds);
        Volatile.Write(ref target, next);
    }

    // Main thread: the audio goes on at the clock position and fades out with the gain ramp. A Publish ends the fade.
    public void FadeOut()
    {
        var current = Volatile.Read(ref target);
        if (current != null)
            Volatile.Write(ref target, current with { Volume = 0 });
    }

    // Audio thread: writes frameCount interleaved frames of engineChannelCount channels into output.
    public void Read(Span<float> output, int frameCount, int engineSampleRate, int engineChannelCount)
    {
        try
        {
            var frames = output[..(frameCount * engineChannelCount)];
            frames.Clear();
            Render(frames, frameCount, engineSampleRate, engineChannelCount);
        }
        catch (Exception)
        {
            output.Clear();
        }
    }

    private void Render(Span<float> output, int frames, int engineRate, int engineChannels)
    {
        var current = Volatile.Read(ref target);
        if (current == null || engineRate <= 0 || engineChannels <= 0)
        {
            ramp.Silence();
            return;
        }
        ramp.SetOutputRate(engineRate);
        var step = current.Cycle.VelocityOf(current.Velocity) / engineRate;
        var clock = current.CyclePositionAt(time);
        var move = step * Correction(current, clock, step, (double)frames / engineRate);
        var volume = Math.Clamp(current.Volume, 0f, 1f);
        for (var index = 0; index < frames; index++)
        {
            if (ramp.IsSilent)
            {
                Snap(current, current.Cycle.Wrap(clock + index * step), step);
                move = step;
            }
            var hasFrame = TryInterpolate(position);
            ramp.Target = 0;
            if (hasFrame && IsAudible(step))
                ramp.Target = volume;
            var gain = ramp.Next();
            if (gain > 0 && hasFrame)
                Write(output.Slice(index * engineChannels, engineChannels), gain);
            position = playingCycle.Wrap(position + MoveOf(step, move));
        }
        if (step != 0 && !jumpPending)
        {
            lastStep = move;
            HoldTheFramesOfAFadeOut(move);
        }
    }

    // Copies the ring blocks that a fade out from this position plays into the cache, at most one per cache entry.
    // After a seek the reader writes new blocks over the old ones in the ring, and the fade out still plays the old ones.
    private void HoldTheFramesOfAFadeOut(double move)
    {
        if (ramp.IsSilent || double.IsNaN(position) || double.IsNaN(move))
            return;
        var length = move * (ramp.FadeFrames + 2);
        var blocks = Math.Abs(length) / cache.BlockFrames;
        var count = (int)Math.Min(SampleBlockCache.EntryCount - 1, Math.Ceiling(blocks));
        for (var index = 1; index <= count; index++)
            TryFrame((long)Math.Floor(position + length * index / count), out _);
    }

    // The factor of the speed that pulls the audio to the clock, from the smoothed error. A jump of the error of this
    // buffer, a new generation, a new cycle or a turn of the direction fades out first.
    private double Correction(AudioTarget current, double clock, double step, double bufferSeconds)
    {
        if (ramp.IsSilent || step == 0)
            return 1;
        var direction = Math.Sign(step);
        var error = DriftCorrection.ErrorOf(clock, position, current.Cycle.Length, direction);
        if (current.Generation != playingGeneration || current.Cycle != playingCycle || direction != playingDirection
            || DriftCorrection.IsJump(error, SampleRate))
        {
            jumpPending = true;
            return 1;
        }
        smoothedError = DriftCorrection.Smooth(smoothedError, error, bufferSeconds);
        return DriftCorrection.FactorOf(smoothedError, SampleRate);
    }

    // While the output is silent, the audio position is the clock position.
    private void Snap(AudioTarget current, double clockPosition, double step)
    {
        position = clockPosition;
        playingCycle = current.Cycle;
        playingGeneration = current.Generation;
        playingDirection = Math.Sign(step);
        smoothedError = 0;
        jumpPending = false;
    }

    private bool IsAudible(double step)
    {
        if (step == 0 || jumpPending)
            return false;
        return !IsNearTheEdge(step);
    }

    // With no cycle, the fade out ends at the edge of the clip in the play direction.
    private bool IsNearTheEdge(double step)
    {
        if (playingCycle.HasCycle)
            return false;
        var distance = Math.Abs(step) * ramp.FadeFrames;
        if (step > 0)
            return position + distance >= frameCount - 1;
        return position - distance <= 0;
    }

    // A fade out after a pause, a stop or before a jump goes on at the last speed.
    private double MoveOf(double step, double move)
    {
        if (step != 0 && !jumpPending)
            return move;
        if (ramp.IsSilent)
            return 0;
        return lastStep;
    }

    private bool TryInterpolate(double at)
    {
        if (double.IsNaN(at))
            return false;
        if (!playingCycle.HasCycle && (at < 0 || at > frameCount - 1))
            return false;
        var frame = (long)Math.Floor(at);
        var fraction = (float)(at - frame);
        if (!TryFrame(frame - 1, out var before) || !TryFrame(frame, out var current)
            || !TryFrame(frame + 1, out var after) || !TryFrame(frame + 2, out var afterNext))
            return false;
        CubicResampler.Interpolate(before, current, after, afterNext, fraction, clipFrame);
        return true;
    }

    // A frame of the cycle reads its clip frame. With no cycle, a frame outside the clip reads the first or the last
    // frame. On a cycle, a clip frame past the audio of the file reads the last audio frame when the gap is short,
    // else a silent frame.
    private bool TryFrame(long frame, out ReadOnlySpan<float> samples)
    {
        if (!playingCycle.HasCycle)
            return cache.TryGetFrame(Math.Clamp(frame, 0, frameCount - 1), out samples);
        var inside = playingCycle.ClipFrameOf(frame);
        if (inside < frameCount)
            return cache.TryGetFrame(inside, out samples);
        if (frameCount > 0 && playingCycle.ClipFrames - frameCount <= shortGapFrames)
            return cache.TryGetFrame(frameCount - 1, out samples);
        samples = silentFrame;
        return true;
    }

    // Mono goes to every output channel. A clip channel past the output channels is dropped. An output channel past
    // the clip channels stays silent.
    private void Write(Span<float> output, float gain)
    {
        if (clipFrame.Length == 1)
        {
            output.Fill(clipFrame[0] * gain);
            return;
        }
        var count = Math.Min(output.Length, clipFrame.Length);
        for (var channel = 0; channel < count; channel++)
            output[channel] = clipFrame[channel] * gain;
    }
}
