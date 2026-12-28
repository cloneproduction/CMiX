// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A part that the eye sees and its box in the view.
public sealed record DrawnPart(Visual Visual, Rect Box);
