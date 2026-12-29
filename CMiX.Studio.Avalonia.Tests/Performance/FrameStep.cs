// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One action in a frame, with its own cost.
internal sealed record FrameStep(string Name, FrameCost Cost);
