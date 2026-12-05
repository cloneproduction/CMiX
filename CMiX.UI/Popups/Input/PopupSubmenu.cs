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
    // Builds and opens a popup of rows beside the row that opens it, as the submenu of a context menu.
    // The owner adds the popup to its logical and visual children, as ToggleButtonPopup does.
    public static class PopupSubmenu
    {
        // The time that the pointer rests on a row before the row opens its popup.
        public static readonly TimeSpan OpenDelay = TimeSpan.FromMilliseconds(250);

        // A PopupFrame that shows the rows. The rows scroll when the popup has not the room. The pointer going away does not
        // close the popup: the popup that holds the row closes it.
        public static Popup Of(Control rows)
        {
            var frame = new PopupFrame
            {
                Content = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = rows,
                },
            };
            frame.Bind(PopupFrame.PanelMinWidthProperty, frame.GetResourceObservable("PopupMinWidth"));

            var popup = new Popup { Child = frame, IsLightDismissEnabled = false };
            PopupClose.SetClosesOnPointerAway(popup, false);
            return popup;
        }

        // Opens the popup beside the card that holds the row, with its first row at the height of the row.
        // The holder is the card when the row is not in a popup.
        public static void OpenBeside(Popup popup, Control row, Control holder)
        {
            popup.PlacementTarget = row;
            PopupAnchoring.Use(popup, PopupPlace.BesideEntry, PopupAnchor.Entry(row, PopupAnchoring.CardAround(row) ?? holder));
            popup.IsOpen = true;
        }
    }
}
