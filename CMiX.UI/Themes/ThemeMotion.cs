// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Animation.Easings;

namespace CMiX.UI.Themes;

// The time and the easing of the animations of the library, so that every animation moves the same way.
public static class ThemeMotion
{
    // Every animation moves with this time and this easing: an expander, its chevron, a move in the tree and the fade of a popup.
    public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(120);

    // The flash of an entry after a drop, and the timer that ends it.
    public static readonly TimeSpan FlashDuration = TimeSpan.FromSeconds(0.7);

    public static Easing Easing => new CubicEaseOut();
}
