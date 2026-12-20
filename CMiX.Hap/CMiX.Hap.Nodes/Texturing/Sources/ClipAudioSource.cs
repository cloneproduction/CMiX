// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CommunityToolkit.HighPerformance;
using VL.Core;
using VL.Lib.Basics.Audio;
using VL.Lib.Basics.Resources;

namespace CMiX.Engine.Texturing.Sources;

// The audio output of the HAP player node, one for the life of the node. The audio engine calls GrabAudioFrame on its
// audio thread, and the source fills the frame with one call to the renderer of the open clip.
// At Close and at a new clip, the renderer switch fades the old sound out first. The frame and its buffers are made
// again only when the sample count or the channel count changes. VL.Audio asks for planar channels.
internal sealed class ClipAudioSource : IAudioSource, IResourceProvider<AudioFrame>, IResourceHandle<AudioFrame>
{
    public const int DefaultSampleRate = 48000;
    public const int DefaultChannelCount = 2;

    private readonly RendererSwitch renderers = new();
    private float[] interleaved = [];
    private float[] planar = [];
    private AudioFrame frame = AudioFrame.Empty;

    public AudioFrame Resource => frame;

    // Main thread: the renderer of the open clip, or null for silence.
    public void Play(AudioRenderer? next) => renderers.Play(next);

    // Audio thread.
    public IResourceProvider<AudioFrame> GrabAudioFrame(
        int sampleCount, Optional<int> sampleRate, Optional<int> channelCount, Optional<bool> interleave)
    {
        var current = renderers.Next();
        var rate = RateOf(sampleRate);
        var channels = ChannelsOf(channelCount, current);
        var count = Math.Max(0, sampleCount);
        Resize(count * channels);
        var samples = interleaved.AsSpan(0, count * channels);
        if (current == null)
            samples.Clear();
        else
            current.Read(samples, count, rate, channels);
        if (interleave.HasValue && interleave.Value)
        {
            ShowInterleaved(count, channels, rate);
            return this;
        }
        Deinterleave(count, channels);
        ShowPlanar(count, channels, rate);
        return this;
    }

    public IResourceHandle<AudioFrame> GetHandle() => this;

    // VL.Audio copies the samples before it disposes the handle. The buffers stay for the next call.
    public void Dispose()
    {
    }

    private static int RateOf(Optional<int> sampleRate)
    {
        if (sampleRate.HasValue && sampleRate.Value > 0)
            return sampleRate.Value;
        return DefaultSampleRate;
    }

    // VL.Audio gives 0 when its channel count pin is not set: the clip gives the count then.
    private static int ChannelsOf(Optional<int> channelCount, AudioRenderer? current)
    {
        if (channelCount.HasValue && channelCount.Value > 0)
            return channelCount.Value;
        if (current != null)
            return current.ChannelCount;
        return DefaultChannelCount;
    }

    // New buffers make the frame empty, so the next Show makes a frame on them.
    private void Resize(int size)
    {
        if (interleaved.Length == size)
            return;
        interleaved = new float[size];
        planar = new float[size];
        frame = AudioFrame.Empty;
    }

    // Interleaved data has one row per sample.
    private void ShowInterleaved(int count, int channels, int rate)
    {
        if (frame.IsInterleaved && FrameHas(count, channels, rate))
            return;
        frame = new AudioFrame(new ReadOnlyMemory2D<float>(interleaved, count, channels), rate, true, string.Empty, TimeSpan.Zero);
    }

    // Planar data has one row per channel.
    private void ShowPlanar(int count, int channels, int rate)
    {
        if (!frame.IsInterleaved && FrameHas(count, channels, rate))
            return;
        frame = new AudioFrame(new ReadOnlyMemory2D<float>(planar, channels, count), rate, false, string.Empty, TimeSpan.Zero);
    }

    private bool FrameHas(int count, int channels, int rate)
    {
        return frame.SampleCount == count && frame.ChannelCount == channels && frame.SampleRate == rate;
    }

    private void Deinterleave(int count, int channels)
    {
        for (var channel = 0; channel < channels; channel++)
        {
            var row = planar.AsSpan(channel * count, count);
            for (var index = 0; index < count; index++)
                row[index] = interleaved[index * channels + channel];
        }
    }
}
