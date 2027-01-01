// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CMiX.UI.Popups.Input;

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
    private static readonly AttachedProperty<PopupPress?> PressProperty =
        AvaloniaProperty.RegisterAttached<TopLevel, PopupPress?>("Press", typeof(PopupPressDrag));

    // The press that an open popup opened during, on the popup.
    private static readonly AttachedProperty<PopupPress?> OpenedDuringProperty =
        AvaloniaProperty.RegisterAttached<Popup, PopupPress?>("OpenedDuring", typeof(PopupPressDrag));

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
    private static PopupPress? PressOf(TopLevel? topLevel)
    {
        if (PopupSessions.WindowOf(topLevel) is not { } window)
            return null;

        if (window.GetValue(PressProperty) is { } press)
            return press;

        press = new PopupPress();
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

    internal static bool IsTrailing(Visual visual) => visual is Control control && control.Classes.Contains(TrailingClass);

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
}
