// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace CMiX.UI.Popups
{
    // Closes a context menu when the pointer goes away from it. The theme ContextMenuDefault switches it on,
    // so every context menu with the default theme has it. Set ClosesOnPointerAway to false on a menu to switch it off.
    public static class ContextMenuPointerAway
    {
        public static readonly AttachedProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.RegisterAttached<ContextMenu, ContextMenu, bool>("ClosesOnPointerAway");

        public static readonly AttachedProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.RegisterAttached<ContextMenu, ContextMenu, double>("PointerAwayDistance", PointerAwayCloser.DefaultDistance);

        // A second control that counts as a part of the menu, such as the panel that opens beside a row. The pointer over it, or near it,
        // is not away from the menu.
        public static readonly AttachedProperty<Control?> CompanionProperty =
            AvaloniaProperty.RegisterAttached<ContextMenu, ContextMenu, Control?>("Companion");

        public static void SetCompanion(ContextMenu menu, Control? value) => menu.SetValue(CompanionProperty, value);
        public static Control? GetCompanion(ContextMenu menu) => menu.GetValue(CompanionProperty);

        public static void SetClosesOnPointerAway(ContextMenu menu, bool value) => menu.SetValue(ClosesOnPointerAwayProperty, value);
        public static bool GetClosesOnPointerAway(ContextMenu menu) => menu.GetValue(ClosesOnPointerAwayProperty);

        public static void SetPointerAwayDistance(ContextMenu menu, double value) => menu.SetValue(PointerAwayDistanceProperty, value);
        public static double GetPointerAwayDistance(ContextMenu menu) => menu.GetValue(PointerAwayDistanceProperty);

        private static readonly ConditionalWeakTable<ContextMenu, Hook> hooks = new();

        static ContextMenuPointerAway()
        {
            ClosesOnPointerAwayProperty.Changed.AddClassHandler<ContextMenu>(OnClosesOnPointerAwayChanged);
        }

        private static void OnClosesOnPointerAwayChanged(ContextMenu menu, AvaloniaPropertyChangedEventArgs e)
        {
            if (hooks.TryGetValue(menu, out var oldHook))
            {
                oldHook.Detach();
                hooks.Remove(menu);
            }

            if (e.GetNewValue<bool>())
                hooks.Add(menu, new Hook(menu));
        }

        // Watches the opening and the closing of one menu. The table of hooks keeps it as long as the menu lives.
        private sealed class Hook
        {
            private readonly ContextMenu menu;
            private readonly PointerAwayCloser closer;

            public Hook(ContextMenu menu)
            {
                this.menu = menu;
                closer = new PointerAwayCloser(() => GetPointerAwayDistance(menu), () => true, () => menu, () => Owner, menu.Close, () => GetCompanion(menu));
                menu.Opened += OnOpened;
                menu.Closed += OnClosed;
            }

            // A menu opened by a right click has no PlacementTarget. The popup that holds the menu has it.
            private Control? Owner => menu.PlacementTarget ?? (menu.Parent as Popup)?.PlacementTarget;

            public void Detach()
            {
                menu.Opened -= OnOpened;
                menu.Closed -= OnClosed;
                closer.Stop();
            }

            // A menu at a place closes with PopupClose.
            private void OnOpened(object? sender, RoutedEventArgs e)
            {
                if (PopupClose.Governs(menu))
                    return;

                var owner = Owner;
                closer.Start(owner == null ? null : TopLevel.GetTopLevel(owner));
            }

            private void OnClosed(object? sender, RoutedEventArgs e) => closer.Stop();
        }
    }
}
