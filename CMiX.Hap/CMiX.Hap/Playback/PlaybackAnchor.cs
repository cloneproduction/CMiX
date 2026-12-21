// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The anchor of a playhead, with the play mode and the speed of the transport that made it.
// The clip key names the clip of the anchor.
public sealed record PlaybackAnchor(string ClipKey, PlayheadAnchor Anchor, PlayMode PlayMode, double Speed);
