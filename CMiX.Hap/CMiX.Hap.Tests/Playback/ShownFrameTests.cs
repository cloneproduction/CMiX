// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

public class ShownFrameTests
{
    private const double EngineFramesPerSecond = 60;

    // The reader is slower than the clip: it starts the read of frame 8 when only frame 0 is decoded.
    [Fact]
    public void Choose_LastDecodedFrameFarBehindThePlayhead_ShowsIt()
    {
        using var session = FixtureClip.SessionOf(File.OpenRead(Fixtures.ClipPath("hap")));
        var transport = new Transport { Playing = true };
        var shown = new ShownFrame();
        session.ShownPlayhead.Update(transport, PlayheadClock.Start);
        var generation = session.ShownPlayhead.Anchor.Generation;
        FixtureClip.Fill(session.Reader, [0], generation);
        var position = session.ShownPlayhead.Update(transport, PlayheadClock.MiddleOf(8));
        session.Window.Keep([8, 9], generation);

        shown.Choose(session, position, transport.PlayMode, transport.Speed, EngineFramesPerSecond);

        Assert.Equal(8, position.Frame);
        Assert.Equal(generation, session.ShownPlayhead.Anchor.Generation);
        Assert.NotNull(shown.Frame);
        Assert.Equal(0, shown.Frame.Index);
        Assert.Equal(1, shown.LateCount);
    }
}
