// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CMiX.UI.Menus;

// Blocks the context requests that must not open the menu of a control:
// the ones that come from a popup below the control, the ones that come from its leading or trailing content,
// and the ones of a right-click that ends the edit mode. It also keeps a right press from picking an item.
internal sealed class ContextMenuGuard
{
    private readonly Control owner;
    private readonly Func<bool> isEditing;
    private readonly Func<IEnumerable<object?>> sideContent;
    private bool suppress;

    private ContextMenuGuard(Control owner, Func<bool> isEditing, Func<IEnumerable<object?>> sideContent)
    {
        this.owner = owner;
        this.isEditing = isEditing;
        this.sideContent = sideContent;
    }

    // Call one of the Install methods once in the constructor of the owner.
    public static ContextMenuGuard Install(Control owner) =>
        Attach(owner, NotEditing, NoSideContent);

    // For an owner with an edit mode.
    public static ContextMenuGuard InstallWithEditMode(Control owner, Func<bool> isEditing) =>
        Attach(owner, isEditing, NoSideContent);

    // For an owner with leading or trailing content.
    public static ContextMenuGuard InstallWithSideContent(Control owner, Func<IEnumerable<object?>> sideContent) =>
        Attach(owner, NotEditing, sideContent);

    public static ContextMenuGuard InstallWithEditModeAndSideContent(Control owner, Func<bool> isEditing, Func<IEnumerable<object?>> sideContent) =>
        Attach(owner, isEditing, sideContent);

    private static bool NotEditing() => false;

    private static IEnumerable<object?> NoSideContent() => [];

    private static ContextMenuGuard Attach(Control owner, Func<bool> isEditing, Func<IEnumerable<object?>> sideContent)
    {
        var guard = new ContextMenuGuard(owner, isEditing, sideContent);
        owner.AddHandler(Control.ContextRequestedEvent, guard.OnContextRequested, RoutingStrategies.Tunnel);
        return guard;
    }

    // Only a left press picks an item of the picker. A right press opens the menu.
    public static void BlockOtherThanLeftPress(Control picker) =>
        picker.AddHandler(InputElement.PointerPressedEvent, OnPickerPressed, RoutingStrategies.Tunnel);

    private static void OnPickerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(sender as Visual).Properties.IsLeftButtonPressed)
            e.Handled = true;
    }

    // A popup below a control sends its right-clicks up to that control. The menu of the control must not open for them.
    public static bool FromPopup(Control owner, ContextRequestedEventArgs e) =>
        e.Source is Visual source && source != owner && !owner.IsVisualAncestorOf(source);

    // The side content is inside the control, but a right-click on it is not for the control.
    private bool FromSideContent(ContextRequestedEventArgs e) =>
        e.Source is Visual source && sideContent().OfType<Visual>().Any(side => side == source || side.IsVisualAncestorOf(source));

    // A right-click that ends editing must not open the menu when the button is released.
    // The owner calls this when a pointer is pressed on it, before it leaves the edit mode.
    public void PointerPressed(bool rightButton) => suppress = rightButton && isEditing();

    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (!suppress && !isEditing() && !FromPopup(owner, e) && !FromSideContent(e))
            return;

        suppress = false;
        e.Handled = true;
    }
}
