// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Engine.Texturing.Sources;

internal sealed class TransportPins
{
    private Transport transport = new();
    private float transportSpeed = 1;

    public Transport Of(bool playing, PlayDirection direction, PlayMode playMode, float speed, int seekFrame,
        bool doSeek, double changeTime)
    {
        return TransportOf(playing, direction, playMode, speed, seekFrame, doSeek, ChangeTimeOf(changeTime));
    }

    // Makes a new Transport only when a pin changes, so a frame with no change allocates nothing.
    // Equals is true for two NaN speeds: a Speed pin that gives NaN is no change.
    private Transport TransportOf(bool playing, PlayDirection direction, PlayMode playMode, float speed, int seekFrame,
        bool doSeek, double? changeTime)
    {
        if (transport.Playing == playing && transport.Direction == direction && transport.PlayMode == playMode
            && transportSpeed.Equals(speed) && transport.SeekFrame == seekFrame && transport.DoSeek == doSeek
            && transport.ChangeTime == changeTime)
            return transport;
        transport = new Transport
        {
            Playing = playing,
            Direction = direction,
            PlayMode = playMode,
            Speed = speed,
            SeekFrame = seekFrame,
            DoSeek = doSeek,
            ChangeTime = changeTime,
        };
        transportSpeed = speed;
        return transport;
    }

    // A pin that is not connected gives NaN: the transport has no change time.
    private static double? ChangeTimeOf(double changeTime)
    {
        if (double.IsNaN(changeTime))
            return null;
        return changeTime;
    }
}
