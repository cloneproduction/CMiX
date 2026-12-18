// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace CMiX.UI.KeyHints
{
    // The hints of a control or a view. The nearest control with hints on the way up from the pointer answers.
    public static class KeyHintSource
    {
        public static readonly AttachedProperty<IReadOnlyList<KeyHint>?> HintsProperty =
            AvaloniaProperty.RegisterAttached<Control, IReadOnlyList<KeyHint>?>("Hints", typeof(KeyHintSource));

        public static void SetHints(Control control, IReadOnlyList<KeyHint>? value) => control.SetValue(HintsProperty, value);
        public static IReadOnlyList<KeyHint>? GetHints(Control control) => control.GetValue(HintsProperty);

        // A check of the parts that the hints of the control apply to. Null: the hints apply to every part.
        public static readonly AttachedProperty<Func<Visual, bool>?> AppliesToProperty =
            AvaloniaProperty.RegisterAttached<Control, Func<Visual, bool>?>("AppliesTo", typeof(KeyHintSource));

        public static void SetAppliesTo(Control control, Func<Visual, bool>? value) => control.SetValue(AppliesToProperty, value);
        public static Func<Visual, bool>? GetAppliesTo(Control control) => control.GetValue(AppliesToProperty);

        // The first control with hints from a part up. Gives null when no control on the way has hints, and when the hints
        // of the first one do not apply to the part.
        public static Control? Nearest(Visual? from)
        {
            var source = Walk(from).OfType<Control>().FirstOrDefault(control => GetHints(control) is not null);
            if (source is not null && from is not null && GetAppliesTo(source) is { } applies && !applies(from))
                return null;

            return source;
        }

        // The part and its visual parents. The walk stops at the host of a popup: a popup never gives the hints of its opener.
        internal static IEnumerable<Visual> Walk(Visual? from)
        {
            var at = from;
            while (at is not null)
            {
                yield return at;
                if (at is IPopupHost)
                    yield break;

                at = at.GetVisualParent();
            }
        }
    }
}
