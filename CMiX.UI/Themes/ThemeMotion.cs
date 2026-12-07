// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Animation.Easings;

namespace CMiX.UI.Themes
{
    // The time and the easing of the animations of the library, so that every animation moves the same way.
    public static class ThemeMotion
    {
        // Every expander opens and closes with this time and this easing: the panel and its chevron both use them.
        public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(160);

        // A fade of a mark, such as the dimming of an entry during a drag. It is quick and soft.
        public static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(120);

        // The flash of an entry after a drop, and the timer that ends it.
        public static readonly TimeSpan FlashDuration = TimeSpan.FromSeconds(0.7);

        public static Easing Easing => new CubicEaseOut();
    }
}
