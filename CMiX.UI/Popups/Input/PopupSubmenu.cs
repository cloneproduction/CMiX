// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Popups.Input
{
    // Builds and opens a popup of entries beside the entry that opens it, as the submenu of a context menu.
    // The owner adds the popup to its logical and visual children, as ToggleButtonPopup does.
    public static class PopupSubmenu
    {
        // The time that the pointer rests on an entry before the entry opens its popup.
        public static readonly TimeSpan OpenDelay = TimeSpan.FromMilliseconds(250);

        // A PopupFrame that shows the entries. The entries scroll when the popup has not the room. The pointer going away does not
        // close the popup: the popup that holds the entry closes it.
        public static Popup Of(Control entries)
        {
            var frame = new PopupFrame
            {
                Content = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = entries,
                },
            };
            frame.Bind(PopupFrame.PanelMinWidthProperty, frame.GetResourceObservable("PopupMinWidth"));

            var popup = new Popup { Child = frame, IsLightDismissEnabled = false };
            PopupClose.SetClosesOnPointerAway(popup, false);
            return popup;
        }

        // Opens the popup beside the card that holds the entry, with its first entry at the height of the entry.
        // The holder is the card when the entry is not in a popup.
        public static void OpenBeside(Popup popup, Control entry, Control holder)
        {
            popup.PlacementTarget = entry;
            PopupAnchoring.Use(popup, PopupPlace.BesideEntry, PopupAnchor.Entry(entry, PopupAnchoring.CardAround(entry) ?? holder));
            popup.IsOpen = true;
        }
    }
}
