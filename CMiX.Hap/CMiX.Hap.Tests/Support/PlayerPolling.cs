// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Support;

// Updates a clip player until a condition holds, as the engine does at each frame.
internal static class PlayerPolling
{
    public const double EngineFramesPerSecond = 60;

    public static void UpdateUntil(ClipPlayer player, Transport transport, double time, Func<ClipPlayer, bool> condition, string what)
    {
        Polling.Until(() =>
        {
            player.Update(transport, time, EngineFramesPerSecond);
            return condition(player);
        }, what);
    }

    public static void UpdateUntilDone(ClipPlayer player)
    {
        UpdateUntil(player, new Transport(), 0, IsDoneOpening, "the clip opens");
    }

    public static void UpdateUntilFrame(ClipPlayer player, Transport transport, double time, long frame)
    {
        UpdateUntil(player, transport, time, shown => shown.Frame?.Index == frame, $"frame {frame} shows");
    }

    public static void PlayFromUntilFrame(
        ClipPlayer player, PlaybackAnchor given, Transport transport, double time, long frame)
    {
        Polling.Until(() =>
        {
            player.PlayFrom(given, transport, time, EngineFramesPerSecond);
            return player.Frame?.Index == frame;
        }, $"frame {frame} shows");
    }

    private static bool IsDoneOpening(ClipPlayer player) => player.State.Status != ClipStatus.Opening;
}
