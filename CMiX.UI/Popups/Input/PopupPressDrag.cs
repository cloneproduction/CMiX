// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Popups.Input
{
    // A press opens a popup, a drag goes to an entry of it, and the release picks the entry, as in Blender. The popup then closes.
    // A release before the pointer moved PickDistance keeps the popup open, so a click opens it and a second click picks.
    // A right press opens the context menu at once, so the same drag picks an entry of the menu.
    // The buttons with a flyout open it on the press. Install it once for the application, after OutsideClick.
    public static class PopupPressDrag
    {
        public const double PickDistance = 4;

        // True on an entry of a popup. The entry themes set it: EntryWithContent, the theme of the type ListBoxItem and MenuItemContext.
        public static readonly AttachedProperty<bool> IsEntryProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsEntry", typeof(PopupPressDrag));

        public static bool GetIsEntry(Control control) => control.GetValue(IsEntryProperty);

        public static void SetIsEntry(Control control, bool value) => control.SetValue(IsEntryProperty, value);

        // True on a control that opens a popup on a press. It puts a Button in ClickMode.Press.
        // The Button.Flyout hook, TogglePopup and the ComboBox style set it. A button that opens a popup in code sets it in its XAML.
        public static readonly AttachedProperty<bool> OpensProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("Opens", typeof(PopupPressDrag));

        public static bool GetOpens(Control control) => control.GetValue(OpensProperty);

        public static void SetOpens(Control control, bool value) => control.SetValue(OpensProperty, value);

        private static void OnOpensChanged(Button button, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.GetNewValue<bool>())
            {
                button.SetCurrentValue(Button.ClickModeProperty, ClickMode.Press);
                return;
            }

            button.SetCurrentValue(Button.ClickModeProperty, Button.ClickModeProperty.GetDefaultValue(button.GetType()));
        }

        // The release raises it on an entry with IsEntry that Pick does not know. The list that holds the entry runs it.
        public static readonly RoutedEvent<RoutedEventArgs> PickEvent =
            RoutedEvent.Register<RoutedEventArgs>("Pick", RoutingStrategies.Bubble, typeof(PopupPressDrag));

        // The press of a window and of its popups, on the window.
        private static readonly AttachedProperty<Press?> PressProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, Press?>("Press", typeof(PopupPressDrag));

        // The press that an open popup opened during, on the popup.
        private static readonly AttachedProperty<Press?> OpenedDuringProperty =
            AvaloniaProperty.RegisterAttached<Popup, Press?>("OpenedDuring", typeof(PopupPressDrag));

        // True when the class handlers are added. They are added once for the application.
        private static bool installed;

        public static void Install()
        {
            if (installed)
                return;

            installed = true;
            OpensProperty.Changed.AddClassHandler<Button>(OnOpensChanged);
            PopupSessions.OpenedEvent.AddClassHandler<TopLevel>(OnPopupOpened);
            PopupSessions.ClosedEvent.AddClassHandler<TopLevel>(OnPopupClosed);
            Button.FlyoutProperty.Changed.AddClassHandler<Button>(OnFlyoutChanged);
            InputElement.PointerPressedEvent.AddClassHandler<TopLevel>(OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerPressedEvent.AddClassHandler<TopLevel>(OnPressedAfterControls, RoutingStrategies.Bubble, handledEventsToo: true);
            InputElement.PointerMovedEvent.AddClassHandler<TopLevel>(OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<TopLevel>(OnReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerWheelChangedEvent.AddClassHandler<TopLevel>(OnWheel, RoutingStrategies.Tunnel, handledEventsToo: true);
            Control.ContextRequestedEvent.AddClassHandler<TopLevel>(OnContextRequested, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        private static void OnFlyoutChanged(Button button, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.NewValue is not null)
                button.SetCurrentValue(OpensProperty, true);
        }

        private static void OnPopupOpened(TopLevel window, PopupEventArgs e)
        {
            var popup = e.Popup;
            if (popup.Child is ToolTip || PressOf(window) is not { IsRunning: true } press)
                return;

            press.AddOpened(popup);
            popup.SetValue(OpenedDuringProperty, press);
        }

        private static void OnPopupClosed(TopLevel window, PopupEventArgs e)
        {
            e.Popup.GetValue(OpenedDuringProperty)?.RemoveClosed(e.Popup);
            e.Popup.ClearValue(OpenedDuringProperty);
        }

        // The press of the window under the top level. It is made on the first use.
        private static Press? PressOf(TopLevel? topLevel)
        {
            if (PopupSessions.WindowOf(topLevel) is not { } window)
                return null;

            if (window.GetValue(PressProperty) is { } press)
                return press;

            press = new Press();
            window.SetValue(PressProperty, press);
            return press;
        }

        private static void OnPressed(TopLevel root, PointerPressedEventArgs e) => PressOf(root)?.OnPressed(root, e);

        private static void OnPressedAfterControls(TopLevel root, PointerPressedEventArgs e) => PressOf(root)?.OnPressedAfterControls(root, e);

        private static void OnContextRequested(TopLevel root, ContextRequestedEventArgs e) => PressOf(root)?.OnContextRequested(e);

        private static void OnMoved(TopLevel root, PointerEventArgs e) => PressOf(root)?.OnMoved(root, e);

        private static void OnWheel(TopLevel root, PointerWheelEventArgs e) => PressOf(root)?.OnWheel(root, e);

        private static void OnReleased(TopLevel root, PointerReleasedEventArgs e) => PressOf(root)?.OnReleased(root, e);

        // A control with this class at the end of an entry runs on its own. A release on it picks no entry.
        public const string TrailingClass = "trailing";

        private static bool IsTrailing(Visual visual) => visual is Control control && control.Classes.Contains(TrailingClass);

        // True when the visual is in a trailing control of the entry.
        public static bool IsInTrailing(Visual visual, Visual entry)
        {
            foreach (var ancestor in visual.GetSelfAndVisualAncestors())
            {
                if (ancestor == entry)
                    return false;

                if (IsTrailing(ancestor))
                    return true;
            }

            return false;
        }

        // An entry has IsEntry. A text box of the popup, a trailing control and a disabled entry are no entry.
        private static Control? EntryOf(Visual hit, Control popupContent)
        {
            foreach (var visual in hit.GetSelfAndVisualAncestors())
            {
                if (visual is TextBox || IsTrailing(visual))
                    return null;

                if (visual is Control entry && GetIsEntry(entry))
                {
                    if (entry.IsEffectivelyEnabled)
                        return entry;
                    return null;
                }

                if (visual == popupContent)
                    return null;
            }

            return null;
        }

        private static void Unlight(Control? entry)
        {
            if (entry is MenuItem item)
            {
                if (!item.IsSubMenuOpen)
                    item.IsSelected = false;
                return;
            }

            entry?.Classes.Set("highlighted", false);
        }

        // The pointer over a menu entry selects it and opens its submenu. The submenus of the other entries of that menu close.
        private static void LightMenuItem(MenuItem item)
        {
            if (ItemsControl.ItemsControlFromItemContainer(item) is { } menu)
            {
                foreach (var container in menu.GetRealizedContainers())
                {
                    if (container is not MenuItem other || ReferenceEquals(other, item))
                        continue;
                    other.Close();
                    other.IsSelected = false;
                }
            }

            item.IsSelected = true;
            if (item.HasSubMenu)
                item.Open();
        }

        private static void Pick(Control entry)
        {
            switch (entry)
            {
                case ComboBoxItem comboItem when ItemsControl.ItemsControlFromItemContainer(comboItem) is ComboBox combo:
                    combo.SelectedIndex = combo.IndexFromContainer(comboItem);
                    combo.IsDropDownOpen = false;
                    break;

                case ListBoxItem listItem when ItemsControl.ItemsControlFromItemContainer(listItem) is ListBox list:
                    list.SelectedIndex = list.IndexFromContainer(listItem);
                    break;

                case MenuItem item:
                    PickMenuItem(item);
                    break;

                case Button button:
                    PickButton(button);
                    break;

                default:
                    entry.RaiseEvent(new RoutedEventArgs(PickEvent, entry));
                    break;
            }
        }

        // The same as a click of the menu: a check entry toggles, the entry runs its command, and the menu closes.
        private static void PickMenuItem(MenuItem item)
        {
            if (item.HasSubMenu)
                return;

            if (item.ToggleType == MenuItemToggleType.CheckBox)
                item.IsChecked = !item.IsChecked;
            else if (item.ToggleType == MenuItemToggleType.Radio)
                item.IsChecked = true;

            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            if (!item.StaysOpenOnClick)
                item.GetLogicalAncestors().OfType<MenuBase>().LastOrDefault()?.Close();
        }

        // The automation peer clicks the button as the pointer does: the Click event, then the command.
        private static void PickButton(Button button)
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(button);
            if (peer.GetProvider<IInvokeProvider>() is { } invoke)
                invoke.Invoke();
            else if (peer.GetProvider<IToggleProvider>() is { } toggle)
                toggle.Toggle();
        }

        // The press, the drag and the release of the pointer in one window and in its popups.
        private sealed class Press
        {
            // The popups that opened during the press, in the order that they opened.
            private readonly List<Popup> opened = new();
            private int? pointerId;
            private PixelPoint pressedAt;
            private double pressScaling = 1;
            private bool moved;
            private Control? lit;
            private bool raisingContextRequest;
            private bool raisingWheel;
            private bool contextRequestedOnPress;

            public bool IsRunning => pointerId is not null;

            public void AddOpened(Popup popup) => opened.Add(popup);

            public void RemoveClosed(Popup popup)
            {
                opened.Remove(popup);
                if (lit is not null && popup.Child is Visual child && (child == lit || child.IsVisualAncestorOf(lit)))
                    Light(null);
            }

            public void OnPressed(TopLevel root, PointerPressedEventArgs e)
            {
                End();
                contextRequestedOnPress = false;

                // A press that OutsideClick took only closes popups.
                if (e.Handled)
                    return;

                var properties = e.GetCurrentPoint(root).Properties;
                if (!properties.IsLeftButtonPressed && !properties.IsRightButtonPressed)
                    return;

                pointerId = e.Pointer.Id;
                pressedAt = ScreenOf.Pointer(e, root);
                pressScaling = root.RenderScaling;
            }

            // The controls have seen the press. A control that ended its mode on the right press took it, so no menu opens.
            public void OnPressedAfterControls(TopLevel root, PointerPressedEventArgs e)
            {
                if (pointerId != e.Pointer.Id || !e.GetCurrentPoint(root).Properties.IsRightButtonPressed || e.Source is not Control source)
                    return;

                var pointer = e.Pointer;
                Dispatcher.UIThread.Post(() => RequestContext(source, pointer, e), DispatcherPriority.Send);
            }

            private void RequestContext(Control source, IPointer pointer, PointerPressedEventArgs press)
            {
                if (pointerId != pointer.Id || OutsideClick.Took(source, pointer))
                    return;

                contextRequestedOnPress = true;
                raisingContextRequest = true;
                try
                {
                    source.RaiseEvent(new ContextRequestedEventArgs(press));
                }
                finally
                {
                    raisingContextRequest = false;
                }
            }

            // The release of a right press that opened the menu must not open it a second time.
            public void OnContextRequested(ContextRequestedEventArgs e)
            {
                if (raisingContextRequest || !contextRequestedOnPress)
                    return;

                contextRequestedOnPress = false;
                e.Handled = true;
            }

            public void OnMoved(TopLevel root, PointerEventArgs e)
            {
                if (pointerId != e.Pointer.Id || opened.Count == 0)
                    return;

                var screen = ScreenOf.Pointer(e, root);
                if (!moved && IsFarFromPress(screen))
                    moved = true;

                if (moved)
                    Light(EntryAt(screen));
            }

            // The press captures the pointer to the toggle, so the wheel over a popup is raised again on the control under it.
            public void OnWheel(TopLevel root, PointerWheelEventArgs e)
            {
                if (raisingWheel || pointerId != e.Pointer.Id || opened.Count == 0)
                    return;

                var screen = ScreenOf.Pointer(e, root);
                if (HitAt(screen, out _) is not Interactive hit || TopLevel.GetTopLevel(hit) is not { } host)
                    return;

                e.Handled = true;
                moved = true;

                raisingWheel = true;
                try
                {
                    hit.RaiseEvent(new PointerWheelEventArgs(hit, e.Pointer, host, host.PointToClient(screen), e.Timestamp,
                        e.Properties, e.KeyModifiers, e.Delta) { RoutedEvent = InputElement.PointerWheelChangedEvent });
                }
                finally
                {
                    raisingWheel = false;
                }

                Dispatcher.UIThread.Post(() => Light(EntryAt(screen)), DispatcherPriority.Render);
            }

            public void OnReleased(TopLevel root, PointerReleasedEventArgs e)
            {
                if (pointerId != e.Pointer.Id)
                    return;

                var entry = moved ? EntryAt(ScreenOf.Pointer(e, root)) : null;
                End();
                Dispatcher.UIThread.Post(() => contextRequestedOnPress = false);

                if (entry is null)
                    return;

                e.Handled = true;
                Pick(entry);
            }

            private void End()
            {
                Light(null);
                opened.Clear();
                pointerId = null;
                moved = false;
            }

            private bool IsFarFromPress(PixelPoint screen)
            {
                var dx = (screen.X - pressedAt.X) / pressScaling;
                var dy = (screen.Y - pressedAt.Y) / pressScaling;
                return Math.Sqrt(dx * dx + dy * dy) >= PickDistance;
            }

            // The entry under the point in the popups that opened during the press, the last one first.
            private Control? EntryAt(PixelPoint screen)
            {
                if (HitAt(screen, out var content) is not { } hit)
                    return null;

                return EntryOf(hit, content!);
            }

            // The visual under the point in the popups that opened during the press, the last one first, and the content of its popup.
            private Visual? HitAt(PixelPoint screen, out Control? content)
            {
                for (var i = opened.Count - 1; i >= 0; i--)
                {
                    if (opened[i].Child is not Control child || TopLevel.GetTopLevel(child) is not { } host)
                        continue;

                    if (host.InputHitTest(host.PointToClient(screen)) is not Visual hit || (hit != child && !child.IsVisualAncestorOf(hit)))
                        continue;

                    content = child;
                    return hit;
                }

                content = null;
                return null;
            }

            private void Light(Control? entry)
            {
                if (ReferenceEquals(entry, lit))
                    return;

                Unlight(lit);
                lit = entry;

                if (entry is MenuItem item)
                {
                    LightMenuItem(item);
                    return;
                }

                entry?.Classes.Set("highlighted", true);
            }
        }
    }
}
