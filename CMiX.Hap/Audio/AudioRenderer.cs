// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// Fills the output buffers of the audio thread with the audio of one clip at the clock position.
// The main thread publishes the target. The audio thread reads the ring through the resampler, follows the clock with
// the drift correction, and fades with the gain ramp. Read takes no lock, makes no allocation, reads no file and
// throws no exception.
internal sealed class AudioRenderer
{
    private readonly SampleBlockCache cache;
    private readonly GainRamp ramp;
    private readonly TimeProvider time;
    private readonly long frameCount;
    private readonly float[] clipFrame;
    private AudioTarget? target;
    private double position;
    private long playingGeneration;
    private int playingDirection;
    private double lastStep;
    private bool jumpPending;

    public AudioRenderer(SampleRing ring, double sampleRate, long frameCount, TimeProvider time)
    {
        cache = new SampleBlockCache(ring);
        ramp = new GainRamp();
        this.time = time;
        this.frameCount = frameCount;
        SampleRate = sampleRate;
        clipFrame = new float[ring.ChannelCount];
    }

    public double SampleRate { get; }

    public int ChannelCount => clipFrame.Length;

    // The clip frame position of the next output frame. Only the audio thread and the tests read it.
    public double Position => position;

    public AudioTarget? Target => Volatile.Read(ref target);

    // Main thread: the clock position at this moment.
    public void Publish(long generation, double clipPosition, double velocity, float volume, double offsetSeconds)
    {
        var next = new AudioTarget(generation, time.GetTimestamp(), clipPosition, velocity, volume, offsetSeconds);
        Volatile.Write(ref target, next);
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
        var step = current.Velocity / engineRate;
        var clock = ClockAt(current);
        var move = step * Correction(current, clock, step);
        var volume = Math.Clamp(current.Volume, 0f, 1f);
        for (var index = 0; index < frames; index++)
        {
            if (ramp.IsSilent)
            {
                Snap(current, clock + index * step, step);
                move = step;
            }
            var hasFrame = TryInterpolate(position);
            ramp.Target = 0;
            if (hasFrame && IsAudible(step))
                ramp.Target = volume;
            var gain = ramp.Next();
            if (gain > 0 && hasFrame)
                Write(output.Slice(index * engineChannels, engineChannels), gain);
            position += MoveOf(step, move);
        }
        if (step != 0 && !jumpPending)
            lastStep = move;
    }

    // The clock position at the time of this buffer, minus the audio offset, in clip frames.
    private double ClockAt(AudioTarget current)
    {
        var elapsed = (double)(time.GetTimestamp() - current.Timestamp) / time.TimestampFrequency;
        return current.Position + current.Velocity * (elapsed - current.OffsetSeconds);
    }

    // The factor of the speed that pulls the audio to the clock. A jump, a new generation or a turn fades out first.
    private double Correction(AudioTarget current, double clock, double step)
    {
        if (ramp.IsSilent || step == 0)
            return 1;
        var direction = Math.Sign(step);
        var error = (clock - position) * direction;
        if (current.Generation != playingGeneration || direction != playingDirection || DriftCorrection.IsJump(error, SampleRate))
        {
            jumpPending = true;
            return 1;
        }
        return DriftCorrection.FactorOf(error, SampleRate);
    }

    // While the output is silent, the audio position is the clock position.
    private void Snap(AudioTarget current, double clockPosition, double step)
    {
        position = clockPosition;
        playingGeneration = current.Generation;
        playingDirection = Math.Sign(step);
        jumpPending = false;
    }

    private bool IsAudible(double step)
    {
        if (step == 0 || jumpPending)
            return false;
        return !IsNearTheEdge(step);
    }

    // The fade out ends at the edge of the clip in the play direction.
    private bool IsNearTheEdge(double step)
    {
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
        if (double.IsNaN(at) || at < 0 || at > frameCount - 1)
            return false;
        var frame = (long)Math.Floor(at);
        var fraction = (float)(at - frame);
        if (!TryFrame(frame - 1, out var before) || !TryFrame(frame, out var current)
            || !TryFrame(frame + 1, out var after) || !TryFrame(frame + 2, out var afterNext))
            return false;
        CubicResampler.Interpolate(before, current, after, afterNext, fraction, clipFrame);
        return true;
    }

    // A frame outside the clip reads the first or the last frame.
    private bool TryFrame(long frame, out ReadOnlySpan<float> samples)
    {
        var inside = Math.Clamp(frame, 0, frameCount - 1);
        return cache.TryGetFrame(inside, playingGeneration, out samples);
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
