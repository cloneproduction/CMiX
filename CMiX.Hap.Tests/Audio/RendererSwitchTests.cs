// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// Two sine clips play through the switch on their manual clocks, one buffer of 10 ms at a time.
// The fade of 5 ms is 240 frames at 48 kHz.
public class RendererSwitchTests
{
    private const int FadeFrames = 240;

    private static readonly AudioCycle Loop = new(AudioEdge.Loop, SineAudio.FrameCount);

    [Fact]
    public void Next_NewClipWhileTheOldOnePlays_FadesTheOldOneOutBeforeTheSwitch()
    {
        var old = SineAudio.Open(0);
        var next = SineAudio.Open(0);
        var renderers = new RendererSwitch();
        renderers.Play(old.Renderer);
        PlayThrough(renderers, old, 3);

        renderers.Play(next.Renderer);
        var fade = ReadThrough(renderers, old);

        Assert.All(fade[FadeFrames..], sample => Assert.Equal(0f, sample));
        Assert.True(SineAudio.LargestStep(fade) <= SineAudio.LargestSineStep + SineAudio.Peak / FadeFrames + 1e-4f);
        Assert.Same(next.Renderer, renderers.Next());
    }

    [Fact]
    public void Next_CloseWhileTheClipPlays_FadesOutThenGivesSilence()
    {
        var old = SineAudio.Open(0);
        var renderers = new RendererSwitch();
        renderers.Play(old.Renderer);
        PlayThrough(renderers, old, 3);

        renderers.Play(null);
        var fade = ReadThrough(renderers, old);

        Assert.Contains(fade[..FadeFrames], sample => sample != 0);
        Assert.All(fade[FadeFrames..], sample => Assert.Equal(0f, sample));
        Assert.Null(renderers.Next());
    }

    [Fact]
    public void Next_OldClipSilent_SwitchesAtOnce()
    {
        var old = SineAudio.Open(0);
        var next = SineAudio.Open(0);
        var renderers = new RendererSwitch();
        renderers.Play(old.Renderer);

        renderers.Play(next.Renderer);

        Assert.Same(next.Renderer, renderers.Next());
    }

    // Publishes the clock position as the main thread does, and reads the buffers through the switch.
    private static void PlayThrough(RendererSwitch renderers, SineAudio audio, int buffers)
    {
        for (var buffer = 0; buffer < buffers; buffer++)
        {
            audio.Renderer.Publish(Loop, 0, audio.Seconds * SineAudio.Rate, SineAudio.Rate, 1, 0);
            ReadThrough(renderers, audio);
        }
    }

    // Reads one buffer through the switch. The switch must give the renderer of the audio.
    private static float[] ReadThrough(RendererSwitch renderers, SineAudio audio)
    {
        var output = new float[SineAudio.Buffer];
        var renderer = renderers.Next();
        Assert.Same(audio.Renderer, renderer);
        renderer!.Read(output, SineAudio.Buffer, SineAudio.Rate, 1);
        audio.Time.Advance(SineAudio.Buffer);
        return output;
    }
}
