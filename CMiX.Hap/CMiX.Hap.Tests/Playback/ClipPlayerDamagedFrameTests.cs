// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// A clip of 4 Hap frames of 64 x 64. A damaged frame holds bytes that are not a HAP section.
public class ClipPlayerDamagedFrameTests
{
    private const int BlockByteCount = 2048;

    [Fact]
    public void Update_FrameThatFailsToDecode_TellsItInTheMessageAndStaysReady()
    {
        using var folder = TempFolder.Create();
        using var player = OpenAndWait(folder.Write("damaged.mov", ClipWithDamagedFrames(2)));

        ShowUntilFailed(player, 2, 1);

        Assert.Equal(ClipStatus.Ready, player.State.Status);
        Assert.Equal("Frame 2 cannot be decoded: the file is damaged.", player.State.Message);
    }

    [Fact]
    public void Update_SecondDamagedFrame_KeepsTheMessageOfTheFirst()
    {
        using var folder = TempFolder.Create();
        using var player = OpenAndWait(folder.Write("damaged.mov", ClipWithDamagedFrames(1, 2)));
        ShowUntilFailed(player, 1, 1);

        ShowUntilFailed(player, 2, 2);

        Assert.Equal("Frame 1 cannot be decoded: the file is damaged.", player.State.Message);
    }

    [Fact]
    public void Open_AfterADamagedFrame_ClearsTheMessage()
    {
        using var folder = TempFolder.Create();
        using var player = OpenAndWait(folder.Write("damaged.mov", ClipWithDamagedFrames(2)));
        ShowUntilFailed(player, 2, 1);

        player.Open(Fixtures.ClipPath("hap-noaudio"));
        PlayerPolling.UpdateUntilDone(player);

        Assert.Equal(ClipStatus.Ready, player.State.Status);
        Assert.Empty(player.State.Message);
    }

    [Fact]
    public void Open_MissingFile_KeepsTheMessageOfTheOpenError()
    {
        using var folder = TempFolder.Create();
        using var player = OpenAndWait(folder.Write("damaged.mov", ClipWithDamagedFrames(2)));
        ShowUntilFailed(player, 2, 1);

        player.Open(folder.PathOf("missing.mov"));
        PlayerPolling.UpdateUntilDone(player);

        Assert.Equal(ClipStatus.Error, player.State.Status);
        Assert.StartsWith("The file does not exist", player.State.Message);
    }

    // Seeks to the frame and holds it until the reader counts the failures.
    private static void ShowUntilFailed(ClipPlayer player, long frame, long failures)
    {
        var held = new Transport { SeekFrame = frame };
        player.Update(held with { DoSeek = true }, 0, PlayerPolling.EngineFramesPerSecond);
        PlayerPolling.UpdateUntil(
            player, held, 0, shown => shown.Statistics.FramesFailed >= failures && shown.State.Message.Length > 0,
            $"frame {frame} fails");
    }

    private static byte[] ClipWithDamagedFrames(params int[] damaged)
    {
        var good = HapFrameBuilder.Snappy(HapSectionType.TextureBC1, HapFrameBuilder.Blocks(BlockByteCount, 5));
        var broken = Enumerable.Repeat((byte)0xFF, 50).ToArray();
        var samples = new byte[4][];
        for (var frame = 0; frame < samples.Length; frame++)
        {
            samples[frame] = good;
            if (damaged.Contains(frame))
                samples[frame] = broken;
        }
        var builder = new MovBuilder
        {
            VideoSampleSizes = samples.Select(sample => sample.Length).ToArray(),
            VideoBytes = HapFrameBuilder.Concat(samples),
        };
        return builder.Build();
    }

    private static ClipPlayer OpenAndWait(string path)
    {
        var player = new ClipPlayer();
        player.Open(path);
        PlayerPolling.UpdateUntilDone(player);
        Assert.Equal(ClipStatus.Ready, player.State.Status);
        return player;
    }
}
