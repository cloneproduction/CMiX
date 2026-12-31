// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Popups.Input;

// Enter in one window and in its popups. After Enter opens a popup or picks in it, no control gets Enter until the key goes up.
// Avalonia runs a KeyBinding before the key event, so this rule does not stop a KeyBinding.
internal sealed class PopupHeldEnter
{
    // The Enter key of a window, on the window.
    private static readonly AttachedProperty<PopupHeldEnter?> HeldEnterProperty =
        AvaloniaProperty.RegisterAttached<TopLevel, PopupHeldEnter?>("HeldEnter", typeof(PopupHeldEnter));

    private bool isDown;
    private bool isIgnored;

    static PopupHeldEnter()
    {
        // A flyout that is drawn inside its window does not route its keys to the window.
        InputElement.KeyDownEvent.AddClassHandler<TopLevel>(OnKeyDown, RoutingStrategies.Tunnel);
        InputElement.KeyDownEvent.AddClassHandler<OverlayPopupHost>(OnKeyDown, RoutingStrategies.Tunnel);
        InputElement.KeyUpEvent.AddClassHandler<TopLevel>(OnKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
        InputElement.KeyUpEvent.AddClassHandler<OverlayPopupHost>(OnKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
        WindowBase.IsActiveProperty.Changed.AddClassHandler<Window>(OnIsActiveChanged);
    }

    // Runs the static constructor, so the class handlers exist before the first key.
    internal static void Start()
    {
    }

    // Ignores the repeats of a held Enter in the window of the control. It does nothing when Enter is up, as after a click.
    internal static void IgnoreUntilUp(Control control)
    {
        if (Of(control) is { isDown: true } enter)
            enter.isIgnored = true;
    }

    // The Enter key of the window that holds a control, or that opened its popup. It is made on the first use.
    private static PopupHeldEnter? Of(Control control)
    {
        if (PopupSessions.WindowOf(TopLevel.GetTopLevel(control)) is not { } window)
            return null;

        if (window.GetValue(HeldEnterProperty) is { } enter)
            return enter;

        enter = new PopupHeldEnter();
        window.SetValue(HeldEnterProperty, enter);
        return enter;
    }

    private static void OnKeyDown(Control root, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Of(root) is not { } enter)
            return;

        enter.isDown = true;
        if (enter.isIgnored)
            e.Handled = true;
    }

    private static void OnKeyUp(Control root, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Of(root)?.Forget();
    }

    // A window that loses the focus gets no key up.
    private static void OnIsActiveChanged(Window window, AvaloniaPropertyChangedEventArgs e)
    {
        if (!window.IsActive)
            window.GetValue(HeldEnterProperty)?.Forget();
    }

    private void Forget()
    {
        isDown = false;
        isIgnored = false;
    }
}
