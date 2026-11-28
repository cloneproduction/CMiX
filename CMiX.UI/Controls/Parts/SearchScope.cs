// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Parts
{
    // A search box names the control it filters. PressEndsMode counts a press inside that control as a press inside the box.
    public static class SearchScope
    {
        public static readonly AttachedProperty<Control?> OfProperty =
            AvaloniaProperty.RegisterAttached<Control, Control?>("Of", typeof(SearchScope));

        public static Control? GetOf(Control box) => box.GetValue(OfProperty);
        public static void SetOf(Control box, Control? value) => box.SetValue(OfProperty, value);

        // True when the source is inside the control that the owner, or the nearest ancestor that names one, filters.
        public static bool Holds(Visual owner, Visual source)
        {
            for (var at = owner; at != null; at = at.GetVisualParent())
            {
                if (at is Control control && GetOf(control) is { } scope)
                    return scope == source || scope.IsVisualAncestorOf(source);
            }
            return false;
        }
    }
}
