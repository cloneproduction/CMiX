// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Interactivity;

namespace CMiX.UI.Popups.Input
{
    // Holds the options of the close rule of a popup that PopupAnchoring places. PopupSession applies the rule (see docs/DEVELOPMENT.md).
    public static class PopupClose
    {
        // True (the default): the popup closes when the pointer is farther than PointerAwayDistance from it and from its opener.
        public static readonly AttachedProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, bool>("ClosesOnPointerAway", typeof(PopupClose), true);

        public static void SetClosesOnPointerAway(AvaloniaObject host, bool value) => host.SetValue(ClosesOnPointerAwayProperty, value);
        public static bool GetClosesOnPointerAway(AvaloniaObject host) => host.GetValue(ClosesOnPointerAwayProperty);

        public static readonly AttachedProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, double>("PointerAwayDistance", typeof(PopupClose), PointerAwayCloser.DefaultDistance);

        public static void SetPointerAwayDistance(AvaloniaObject host, double value) => host.SetValue(PointerAwayDistanceProperty, value);
        public static double GetPointerAwayDistance(AvaloniaObject host) => host.GetValue(PointerAwayDistanceProperty);

        // True (the default): a click on a Button or a MenuItem in the popup closes it. False: only a pick, Escape or a press outside closes it.
        public static readonly AttachedProperty<bool> ClosesOnClickProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, bool>("ClosesOnClick", typeof(PopupClose), true);

        public static void SetClosesOnClick(AvaloniaObject host, bool value) => host.SetValue(ClosesOnClickProperty, value);
        public static bool GetClosesOnClick(AvaloniaObject host) => host.GetValue(ClosesOnClickProperty);

        // Raised by the content of a popup when the user picks an item, for example Enter in a search list. It closes the popup.
        public static readonly RoutedEvent<RoutedEventArgs> PickedEvent =
            RoutedEvent.Register<RoutedEventArgs>("Picked", RoutingStrategies.Bubble, typeof(PopupClose));

        public static void RaisePicked(Interactive source) => source.RaiseEvent(new RoutedEventArgs(PickedEvent, source));
    }
}
