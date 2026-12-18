// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CMiX.UI.Converters;

namespace CMiX.UI.KeyHints
{
    // One hint of a KeyHintStrip: the texts of one or more keys, and the words that say what they do. For example "Shift+A" and "add".
    public sealed record KeyHint(IReadOnlyList<string> Keys, string Words)
    {
        public KeyHint(string key, string words) : this(new[] { key }, words)
        {
        }

        // The modifiers that the keys of the hint need. While the user holds all of them, the strip draws the hint brighter.
        public KeyModifiers Modifiers { get; init; }

        // A hint from gestures, for example from a shortcut map. A missing gesture gives no key. With no gesture at all, it gives null.
        // The modifiers of the hint are the modifiers that all the gestures share.
        public static KeyHint? Of(string words, params KeyGesture?[] gestures)
        {
            var found = (gestures ?? Array.Empty<KeyGesture?>()).OfType<KeyGesture>().ToArray();
            if (found.Length == 0)
                return null;

            var modifiers = found.Aggregate(found[0].KeyModifiers, (shared, gesture) => shared & gesture.KeyModifiers);
            return new KeyHint(found.Select(KeyGestureToTextConverter.TextOf).ToArray(), words) { Modifiers = modifiers };
        }
    }
}
