// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// One stream line of a packet table. CodecTag keeps its spaces, for example "raw ".
// SampleRate and Channels are 0 for a video stream.
internal sealed record FixtureStream(
    int Index, string CodecType, string CodecName, string CodecTag, int Timescale, int SampleRate, int Channels)
{
    public bool IsVideo => CodecType == "video";

    public bool IsAudio => CodecType == "audio";
}
