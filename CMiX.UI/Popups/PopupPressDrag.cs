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
using CMiX.UI.Interaction;

namespace CMiX.UI.Popups
{
    // A press opens a popup, a drag goes to a row of it, and the release picks the row, as in Blender. The popup then closes.
    // A release before the pointer moved PickDistance keeps the popup open, so a click opens it and a second click picks.
    // A right press opens the context menu at once, so the same drag picks a row of the menu.
    // The buttons with a flyout open it on the press. Install it once for the application, after OutsideClick.
    public static class PopupPressDrag
    {
        public const double PickDistance = 4;

        // True on a row of a popup. The row themes set it: RowItemContent, ListBoxItemCMiX and MenuItemContext.
        public static readonly AttachedProperty<bool> IsRowProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsRow", typeof(PopupPressDrag));

        public static bool GetIsRow(Control control) => control.GetValue(IsRowProperty);

        public static void SetIsRow(Control control, bool value) => control.SetValue(IsRowProperty, value);

        // True on a control that opens a popup on a press. It puts a Button in ClickMode.Press.
        // The Button.Flyout hook, TogglePopup and the ComboBox style set it. A button that opens a popup in code sets it in its XAML.
        public static readonly AttachedProperty<bool> OpensProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("Opens", typeof(PopupPressDrag));

        public static bool GetOpens(Control control) => control.GetValue(OpensProperty);

        public static void SetOpens(Control control, bool value) => control.SetValue(OpensProperty, value);

        static PopupPressDrag()
        {
            OpensProperty.Changed.AddClassHandler<Button>(OnOpensChanged);
        }

        private static void OnOpensChanged(Button button, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.GetNewValue<bool>())
            {
                button.SetCurrentValue(Button.ClickModeProperty, ClickMode.Press);
                return;
            }

            button.SetCurrentValue(Button.ClickModeProperty, Button.ClickModeProperty.GetDefaultValue(button.GetType()));
        }

        // The release picks a row that is not a ComboBoxItem, a ListBoxItem, a MenuItem or a Button with this event. The list of the row picks it.
        public static readonly RoutedEvent<RoutedEventArgs> PickEvent =
            RoutedEvent.Register<RoutedEventArgs>("Pick", RoutingStrategies.Bubble, typeof(PopupPressDrag));

        // The popups that opened during the press, in the order that they opened.
        private static readonly List<Popup> opened = new();
        private static bool installed;
        private static int? pointerId;
        private static PixelPoint pressedAt;
        private static double pressScaling = 1;
        private static bool moved;
        private static Control? lit;
        private static bool raisingContextRequest;
        private static bool raisingWheel;
        private static bool contextRequestedOnPress;

        public static void Install()
        {
            if (installed)
                return;

            installed = true;
            Popup.IsOpenProperty.Changed.AddClassHandler<Popup>(OnPopupIsOpenChanged);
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
            if (e.NewValue != null)
                button.SetCurrentValue(OpensProperty, true);
        }

        private static void OnPopupIsOpenChanged(Popup popup, AvaloniaPropertyChangedEventArgs e)
        {
            if (!popup.IsOpen)
            {
                opened.Remove(popup);
                if (lit != null && popup.Child is Visual child && (child == lit || child.IsVisualAncestorOf(lit)))
                    Light(null);
                return;
            }

            if (pointerId != null && popup.Child is not ToolTip)
                opened.Add(popup);
        }

        private static void OnPressed(TopLevel root, PointerPressedEventArgs e)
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
        private static void OnPressedAfterControls(TopLevel root, PointerPressedEventArgs e)
        {
            if (pointerId != e.Pointer.Id || !e.GetCurrentPoint(root).Properties.IsRightButtonPressed || e.Source is not Control source)
                return;

            var pointer = e.Pointer;
            Dispatcher.UIThread.Post(() => RequestContext(source, pointer, e), DispatcherPriority.Send);
        }

        private static void RequestContext(Control source, IPointer pointer, PointerPressedEventArgs press)
        {
            if (pointerId != pointer.Id || OutsideClick.Took(pointer))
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
        private static void OnContextRequested(TopLevel root, ContextRequestedEventArgs e)
        {
            if (raisingContextRequest || !contextRequestedOnPress)
                return;

            contextRequestedOnPress = false;
            e.Handled = true;
        }

        private static void OnMoved(TopLevel root, PointerEventArgs e)
        {
            if (pointerId != e.Pointer.Id || opened.Count == 0)
                return;

            var screen = ScreenOf.Pointer(e, root);
            if (!moved && IsFarFromPress(screen))
                moved = true;

            if (moved)
                Light(RowAt(screen));
        }

        // The press captures the pointer to the toggle, so the wheel over a popup is raised again on the control under it.
        private static void OnWheel(TopLevel root, PointerWheelEventArgs e)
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

            Dispatcher.UIThread.Post(() => Light(RowAt(screen)), DispatcherPriority.Render);
        }

        private static void OnReleased(TopLevel root, PointerReleasedEventArgs e)
        {
            if (pointerId != e.Pointer.Id)
                return;

            var row = moved ? RowAt(ScreenOf.Pointer(e, root)) : null;
            End();
            Dispatcher.UIThread.Post(() => contextRequestedOnPress = false);

            if (row == null)
                return;

            e.Handled = true;
            Pick(row);
        }

        private static void End()
        {
            Light(null);
            opened.Clear();
            pointerId = null;
            moved = false;
        }

        private static bool IsFarFromPress(PixelPoint screen)
        {
            var dx = (screen.X - pressedAt.X) / pressScaling;
            var dy = (screen.Y - pressedAt.Y) / pressScaling;
            return Math.Sqrt(dx * dx + dy * dy) >= PickDistance;
        }

        // The row under the point in the popups that opened during the press, the last one first.
        private static Control? RowAt(PixelPoint screen)
        {
            if (HitAt(screen, out var content) is not { } hit)
                return null;

            return RowOf(hit, content!);
        }

        // The visual under the point in the popups that opened during the press, the last one first, and the content of its popup.
        private static Visual? HitAt(PixelPoint screen, out Control? content)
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

        // A row has IsRow. A text box of the popup and a disabled row are no row.
        private static Control? RowOf(Visual hit, Control popupContent)
        {
            foreach (var visual in hit.GetSelfAndVisualAncestors())
            {
                if (visual is TextBox)
                    return null;

                if (visual is Control row && GetIsRow(row))
                {
                    if (row.IsEffectivelyEnabled)
                        return row;
                    return null;
                }

                if (visual == popupContent)
                    return null;
            }

            return null;
        }

        private static void Light(Control? row)
        {
            if (ReferenceEquals(row, lit))
                return;

            Unlight(lit);
            lit = row;

            if (row is MenuItem item)
            {
                LightMenuItem(item);
                return;
            }

            row?.Classes.Set("highlighted", true);
        }

        private static void Unlight(Control? row)
        {
            if (row is MenuItem item)
            {
                if (!item.IsSubMenuOpen)
                    item.IsSelected = false;
                return;
            }

            row?.Classes.Set("highlighted", false);
        }

        // The pointer over a menu row selects it and opens its submenu. The submenus of the other rows of that menu close.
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

        private static void Pick(Control row)
        {
            switch (row)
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
                    row.RaiseEvent(new RoutedEventArgs(PickEvent, row));
                    break;
            }
        }

        // The same as a click of the menu: a check row toggles, the row runs its command, and the menu closes.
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
    }
}
