// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.UI.Menus;

namespace CMiX.UI.KeyHints
{
    // The hints of a control or a view. The nearest control with hints on the way up from the pointer answers.
    public static class KeyHintSource
    {
        public static readonly AttachedProperty<IReadOnlyList<KeyHint>?> HintsProperty =
            AvaloniaProperty.RegisterAttached<Control, IReadOnlyList<KeyHint>?>("Hints", typeof(KeyHintSource));

        public static void SetHints(Control control, IReadOnlyList<KeyHint>? value) => control.SetValue(HintsProperty, value);
        public static IReadOnlyList<KeyHint>? GetHints(Control control) => control.GetValue(HintsProperty);

        // True when the hints of the control do not show over a part that keeps its own right click (see RightClickRules).
        public static readonly AttachedProperty<bool> SkipsOwnRightClicksProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("SkipsOwnRightClicks", typeof(KeyHintSource));

        public static void SetSkipsOwnRightClicks(Control control, bool value) => control.SetValue(SkipsOwnRightClicksProperty, value);
        public static bool GetSkipsOwnRightClicks(Control control) => control.GetValue(SkipsOwnRightClicksProperty);

        // The first control with hints from a part up. Gives null when no control on the way has hints, and when the first one
        // skips own right clicks and a control below it keeps the right click of the part.
        public static Control? Nearest(Visual? from)
        {
            var source = Walk(from).OfType<Control>().FirstOrDefault(control => GetHints(control) != null);
            if (source != null && from != null && GetSkipsOwnRightClicks(source) && RightClickRules.IsKeptBelow(from, source))
                return null;

            return source;
        }

        // The part and its visual parents. The walk stops at the host of a popup: a popup never gives the hints of its opener.
        internal static IEnumerable<Visual> Walk(Visual? from)
        {
            var at = from;
            while (at != null)
            {
                yield return at;
                if (at is IPopupHost)
                    yield break;

                at = at.GetVisualParent();
            }
        }
    }
}
