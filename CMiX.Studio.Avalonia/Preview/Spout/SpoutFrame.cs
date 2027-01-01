// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Preview.Spout;

// The pixels of a frame, 4 bytes each: red, green, blue, alpha.
internal sealed record SpoutFrame(int Width, int Height, byte[] Pixels);
