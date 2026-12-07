// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Frames
{
    // Gives the child of a placed popup its width, its title and its tip. The options are the popup, the flyout or the context menu.
    internal static class PopupDecorations
    {
        // The content of a flyout is a card inside the presenter of the flyout. It reads the side itself, as a PopupCard does.
        internal static Control? CardOf(Control child) => (child as FlyoutPresenter)?.Content as Control;

        internal static bool ShowsTip(AvaloniaObject? options) => options != null && PopupTip.GetShows(options);

        // Gives the card the width of its place (see PopupWidth). The child holds the room of the shadow around the card.
        // The anchor of an UnderButton card is its button. A CenterOfWindow card sets its own size and has no most width.
        internal static void ApplyWidth(Control child, PopupPlace place, Rect? anchor, AvaloniaObject? options, Thickness shadow)
        {
            var least = ThemeResource.Get(child, "PopupMinWidth", 0d);
            var most = double.PositiveInfinity;
            if (place != PopupPlace.CenterOfWindow)
                most = ThemeResource.Get(child, "PopupMaxWidth", double.PositiveInfinity);

            if (place == PopupPlace.UnderButton && anchor is { } button && options != null)
            {
                var leastWidth = PopupWidth.GetLeastWidth(options);
                if (!double.IsNaN(leastWidth))
                    least = leastWidth;

                most = Math.Max(most, least);
                if (PopupWidth.GetMatchesButton(options))
                {
                    least = button.Width;
                    most = button.Width;
                }
            }

            var room = shadow.Left + shadow.Right;
            if (!child.MinWidth.Equals(least + room))
                child.MinWidth = least + room;
            if (!child.MaxWidth.Equals(most + room))
                child.MaxWidth = most + room;
        }

        // A flyout is not a control, so its presenter shows the title that the use sets on the flyout (see PopupTitle).
        internal static void GiveTitle(Control child, AvaloniaObject? options)
        {
            if (options is not PopupFlyoutBase flyout || !flyout.IsSet(PopupTitle.TextProperty))
                return;

            var title = PopupTitle.GetText(flyout);
            if (PopupTitle.GetText(child) != title)
                PopupTitle.SetText(child, title);
        }

        // A flyout shows its tip on its PopupCard, a menu on its frame. An open without PopupTip.Shows hides the tip of the last open.
        internal static void GiveTip(Control child, PlacementResult result, AvaloniaObject? options)
        {
            if (CardOf(child) is PopupCard card)
            {
                if (ShowsTip(options))
                    card.Place(result);
                else
                    card.HideTip();
                return;
            }

            var frame = child as PopupFrame ?? child.GetVisualDescendants().OfType<PopupFrame>().FirstOrDefault();
            if (frame == null)
                return;

            if (ShowsTip(options))
                frame.Place(result);
            else
                frame.HideTip();
        }
    }
}
