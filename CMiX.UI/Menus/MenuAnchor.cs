// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Frames;

namespace CMiX.UI.Menus
{
    // Which entry of a menu opens under the pointer, as in Blender. The menu that opens at the pointer puts
    // the middle of the anchor entry on the pointer (see PopupFrame).
    // The window remembers the entry that the user used last in each menu, so the next menu of the same key can open on the same entry.
    // An entry is known by its Id, never by its label. The label is for people and can change or be translated.
    // An Id has a prefix for its menu, such as "value.copy", so the ids of two menus never meet.
    public static class MenuAnchor
    {
        public static readonly AttachedProperty<bool> IsAnchorProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsAnchor", typeof(MenuAnchor));

        public static void SetIsAnchor(Control element, bool value) => element.SetValue(IsAnchorProperty, value);
        public static bool GetIsAnchor(Control element) => element.GetValue(IsAnchorProperty);

        // The Id of an entry. The window remembers it and the next menu looks for the entry with the same Id.
        public static readonly AttachedProperty<string?> IdProperty =
            AvaloniaProperty.RegisterAttached<Control, string?>("Id", typeof(MenuAnchor));

        public static void SetId(Control entry, string? value) => entry.SetValue(IdProperty, value);
        public static string? GetId(Control entry) => entry.GetValue(IdProperty);

        // An entry that replaces data, such as Reset All. It is never the anchor and the window does not remember it,
        // so a release on the spot never runs it.
        public static readonly AttachedProperty<bool> ReplacesDataProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("ReplacesData", typeof(MenuAnchor));

        public static void SetReplacesData(Control entry, bool value) => entry.SetValue(ReplacesDataProperty, value);
        public static bool GetReplacesData(Control entry) => entry.GetValue(ReplacesDataProperty);

        // The Id of the entry used last in each menu of this window, by the key of the menu. It is kept for the session.
        private static readonly AttachedProperty<Dictionary<string, string?>?> MemoryProperty =
            AvaloniaProperty.RegisterAttached<Control, Dictionary<string, string?>?>("Memory", typeof(MenuAnchor));

        public static void SetLastUsed(Control window, string menuKey, string? entryId) => MemoryOf(window)[menuKey] = entryId;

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

        // The entry of the content that goes under the pointer: the anchor entry. An entry that replaces data is never chosen.
        internal static Control? EntryIn(Visual content) =>
            content.GetVisualDescendants().OfType<Control>().FirstOrDefault(entry => entry.IsVisible && !GetReplacesData(entry) && GetIsAnchor(entry));

        static MenuAnchor()
        {
            // A new anchor moves the menu, so the frame around the entry arranges again.
            IsAnchorProperty.Changed.AddClassHandler<Control>((entry, _) => entry.FindAncestorOfType<PopupFrame>()?.InvalidateArrange());
        }
    }
}
