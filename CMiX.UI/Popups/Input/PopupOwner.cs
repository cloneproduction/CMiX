// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;

namespace CMiX.UI.Popups.Input
{
    // Gives a control the pseudo class :popup-open while a popup of the control is open. Set it on the control:
    //     <UserControl ui:PopupOwner.IsEnabled="True">
    // A popup is of the control when the control is a logical ancestor of the popup or of its placement target: a context menu or
    // a flyout of a child, a submenu, or a panel that a menu opens. A popup lives in the overlay layer or in its own window,
    // out of the visual tree of the control. Thus :focus-within goes off while the popup has the focus, and :popup-open stays on.
    public static class PopupOwner
    {
        public const string PopupOpenPseudoClass = ":popup-open";

        public static readonly AttachedProperty<bool> IsEnabledProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(PopupOwner));

        public static void SetIsEnabled(Control control, bool value) => control.SetValue(IsEnabledProperty, value);
        public static bool GetIsEnabled(Control control) => control.GetValue(IsEnabledProperty);

        // The owners that an open popup marks, on the popup. A popup can leave the logical tree before it closes, so the close clears these owners.
        private static readonly AttachedProperty<List<Control>?> OwnersProperty =
            AvaloniaProperty.RegisterAttached<Popup, List<Control>?>("Owners", typeof(PopupOwner));

        // The open popups of an owner, on the owner.
        private static readonly AttachedProperty<HashSet<Popup>?> OpenPopupsProperty =
            AvaloniaProperty.RegisterAttached<Control, HashSet<Popup>?>("OpenPopups", typeof(PopupOwner));

        static PopupOwner()
        {
            PopupSessions.OpenedEvent.AddClassHandler<TopLevel>((_, e) => Mark(e.Popup));
            PopupSessions.ClosedEvent.AddClassHandler<TopLevel>((_, e) => Unmark(e.Popup));
        }

        private static void Mark(Popup popup)
        {
            Unmark(popup);

            var found = OwnersOf(popup).ToList();
            if (found.Count == 0)
                return;

            popup.SetValue(OwnersProperty, found);
            foreach (var owner in found)
            {
                var set = OpenPopupsOf(owner);
                set.Add(popup);
                Update(owner, set);
            }
        }

        private static void Unmark(Popup popup)
        {
            if (popup.GetValue(OwnersProperty) is not { } found)
                return;

            popup.ClearValue(OwnersProperty);
            foreach (var owner in found)
            {
                var set = OpenPopupsOf(owner);
                set.Remove(popup);
                Update(owner, set);
            }
        }

        private static HashSet<Popup> OpenPopupsOf(Control owner)
        {
            if (owner.GetValue(OpenPopupsProperty) is { } set)
                return set;

            set = new HashSet<Popup>();
            owner.SetValue(OpenPopupsProperty, set);
            return set;
        }

        private static IEnumerable<Control> OwnersOf(Popup popup)
        {
            var ancestors = popup.GetLogicalAncestors();
            if (popup.PlacementTarget is { } target)
                ancestors = ancestors.Concat(target.GetSelfAndLogicalAncestors());

            return ancestors.OfType<Control>().Where(GetIsEnabled).Distinct();
        }

        private static void Update(Control owner, HashSet<Popup> set) =>
            ((IPseudoClasses)owner.Classes).Set(PopupOpenPseudoClass, set.Count > 0);
    }
}
