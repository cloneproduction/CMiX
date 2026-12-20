// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The frames that the main thread wants from the reader thread. Direction is the sign of the play order, 0 for no
// motion. Step is the frame count between two shown frames. Generation is the generation of the playhead anchor.
// AudioFrame is the audio position in clip audio frames.
internal sealed record ReaderRequest(long Frame, int Direction, int Step, PlayMode Mode, long Generation, long AudioFrame);
