// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Interactivity;

namespace CMiX.UI.Popups.Placement
{
    // The host of a popup that is a context menu.
    internal sealed class PopupSourceMenu : PopupSource
    {
        private readonly ContextMenu menu;

        public PopupSourceMenu(ContextMenu menu)
        {
            this.menu = menu;
        }

        public override AvaloniaObject Options => menu;

        public override Popup? Popup => menu.Parent as Popup;

        public override Control? Content => menu;

        public override Control? Opener => menu.PlacementTarget ?? (menu.Parent as Popup)?.PlacementTarget;

        public override bool IsOpen => menu.IsOpen;

        public override bool IsMenu => true;

        public override event EventHandler? Opened
        {
            add => menu.Opened += Routed(value);
            remove => menu.Opened -= Routed(value);
        }

        public override event EventHandler? Closed
        {
            add => menu.Closed += Routed(value);
            remove => menu.Closed -= Routed(value);
        }

        public override void Close() => menu.Close();

        public override void UseCustomPlacement(CustomPopupPlacementCallback callback)
        {
            menu.Placement = PlacementMode.Custom;
            menu.CustomPopupPlacementCallback = callback;
            menu.Opened -= KeepCustomPlacement;
            menu.Opened += KeepCustomPlacement;
        }

        public override void ClearCustomPlacement()
        {
            menu.Opened -= KeepCustomPlacement;
            menu.ClearValue(ContextMenu.PlacementProperty);
            menu.ClearValue(ContextMenu.CustomPopupPlacementCallbackProperty);
        }

        // Two calls with one handler give two equal delegates, so a remove finds the delegate of the add.
        private static EventHandler<RoutedEventArgs>? Routed(EventHandler? handler)
        {
            if (handler == null)
                return null;

            return handler.Invoke;
        }

        // Avalonia opens the ContextMenu of a key request with the placement Bottom, so the place is set again.
        private static void KeepCustomPlacement(object? sender, RoutedEventArgs e)
        {
            if (sender is ContextMenu { Parent: Popup keyed } && keyed.Placement != PlacementMode.Custom)
                keyed.Placement = PlacementMode.Custom;
        }
    }
}
