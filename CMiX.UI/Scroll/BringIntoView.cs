// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Scroll;

// A control that is attached with When true, or whose When becomes true, scrolls into view after the layout.
public static class BringIntoView
{
    public static readonly AttachedProperty<bool> WhenProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("When", typeof(BringIntoView));

    public static bool GetWhen(Control control) => control.GetValue(WhenProperty);

    public static void SetWhen(Control control, bool value) => control.SetValue(WhenProperty, value);

    static BringIntoView()
    {
        WhenProperty.Changed.AddClassHandler<Control>(OnWhenChanged);
    }

    private static void OnWhenChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        if (!e.GetNewValue<bool>())
            return;

        if (control.IsAttachedToVisualTree())
        {
            Post(control);
            return;
        }

        control.AttachedToVisualTree -= OnAttachedToVisualTree;
        control.AttachedToVisualTree += OnAttachedToVisualTree;
    }

    private static void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        var control = (Control)sender!;
        control.AttachedToVisualTree -= OnAttachedToVisualTree;

        if (GetWhen(control))
            Post(control);
    }

    private static void Post(Control control)
    {
        Dispatcher.UIThread.Post(() => Show(control), DispatcherPriority.Background);
    }

    // A scroll viewer that scrolls ends the request, so each one around the control gets a request of its own.
    private static void Show(Control control)
    {
        foreach (var _ in control.GetVisualAncestors().OfType<ScrollViewer>().ToList())
        {
            control.BringIntoView();
            control.UpdateLayout();
        }
    }
}
