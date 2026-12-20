// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// What the audio does at an edge of the clip.
internal enum AudioEdge
{
    // The audio fades out at the edge and stays silent.
    Stop,

    // The audio goes on at the other edge.
    Loop,

    // The audio turns back at the edge.
    PingPong,
}
