// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.UI.Popups;

namespace CMiX.UI.Menus
{
    // Which row of a menu opens under the pointer, as in Blender. The menu that opens at the pointer puts
    // the middle of the anchor row on the pointer (see PopupFrame).
    // The window remembers the row that the user used last in each menu, so the next menu of the same key can open on the same row.
    // A row is known by its Id, never by its label. The label is for people and can change or be translated.
    // An Id has a prefix for its menu, such as "value.copy", so the ids of two menus never meet.
    public static class MenuAnchor
    {
        public static readonly AttachedProperty<bool> IsAnchorProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsAnchor", typeof(MenuAnchor));

        public static void SetIsAnchor(Control element, bool value) => element.SetValue(IsAnchorProperty, value);
        public static bool GetIsAnchor(Control element) => element.GetValue(IsAnchorProperty);

        // The Id of a row. The window remembers it and the next menu looks for the row with the same Id.
        public static readonly AttachedProperty<string?> IdProperty =
            AvaloniaProperty.RegisterAttached<Control, string?>("Id", typeof(MenuAnchor));

        public static void SetId(Control row, string? value) => row.SetValue(IdProperty, value);
        public static string? GetId(Control row) => row.GetValue(IdProperty);

        // A row that shows the current value, such as the assigned modulator. It is the anchor before the row used last.
        public static readonly AttachedProperty<bool> IsCurrentProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsCurrent", typeof(MenuAnchor));

        public static void SetIsCurrent(Control row, bool value) => row.SetValue(IsCurrentProperty, value);
        public static bool GetIsCurrent(Control row) => row.GetValue(IsCurrentProperty);

        // A row that replaces data, such as Reset All. It is never the anchor and the window does not remember it,
        // so a release on the spot never runs it.
        public static readonly AttachedProperty<bool> ReplacesDataProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("ReplacesData", typeof(MenuAnchor));

        public static void SetReplacesData(Control row, bool value) => row.SetValue(ReplacesDataProperty, value);
        public static bool GetReplacesData(Control row) => row.GetValue(ReplacesDataProperty);

        // The Id of the row used last in each menu of this window, by the key of the menu. It is kept for the session.
        private static readonly AttachedProperty<Dictionary<string, string?>?> MemoryProperty =
            AvaloniaProperty.RegisterAttached<Control, Dictionary<string, string?>?>("Memory", typeof(MenuAnchor));

        public static void SetLastUsed(Control window, string menuKey, string? rowId) => MemoryOf(window)[menuKey] = rowId;

        // It is null before the first use of the menu.
        public static string? GetLastUsed(Control window, string menuKey) => window.GetValue(MemoryProperty)?.GetValueOrDefault(menuKey);

        private static Dictionary<string, string?> MemoryOf(Control window)
        {
            var memory = window.GetValue(MemoryProperty);
            if (memory == null)
            {
                memory = new Dictionary<string, string?>();
                window.SetValue(MemoryProperty, memory);
            }

            return memory;
        }

        // The row of the content that goes under the pointer: the current row, else the anchor row. A row that replaces data is never chosen.
        internal static Control? RowIn(Visual content)
        {
            var rows = content.GetVisualDescendants().OfType<Control>().Where(row => row.IsVisible && !GetReplacesData(row)).ToList();
            return rows.FirstOrDefault(GetIsCurrent) ?? rows.FirstOrDefault(GetIsAnchor);
        }

        static MenuAnchor()
        {
            // A new anchor moves the menu, so the frame around the row arranges again.
            IsAnchorProperty.Changed.AddClassHandler<Control>((row, _) => row.FindAncestorOfType<PopupFrame>()?.InvalidateArrange());
            IsCurrentProperty.Changed.AddClassHandler<Control>((row, _) => row.FindAncestorOfType<PopupFrame>()?.InvalidateArrange());
        }
    }
}
