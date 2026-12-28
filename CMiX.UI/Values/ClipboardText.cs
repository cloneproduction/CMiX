// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Values;

// Reads and writes the text of the clipboard for a control. A clipboard that fails throws nothing: it raises FailedEvent.
public static class ClipboardText
{
    public static readonly RoutedEvent<ClipboardFailedEventArgs> FailedEvent =
        RoutedEvent.Register<ClipboardFailedEventArgs>("Failed", RoutingStrategies.Bubble, typeof(ClipboardText));

    // A clipboard set on a window takes the place of the clipboard of the system for the controls and the popups of that window.
    internal static readonly AttachedProperty<IValueClipboard?> ClipboardProperty =
        AvaloniaProperty.RegisterAttached<TopLevel, IValueClipboard?>("Clipboard", typeof(ClipboardText));

    internal static void SetClipboard(TopLevel window, IValueClipboard? clipboard) => window.SetValue(ClipboardProperty, clipboard);

    // Gives null when the clipboard has no text or fails.
    public static async Task<string?> ReadAsync(Control control)
    {
        var window = WindowOf(control);
        try
        {
            return await ReadFromAsync(window);
        }
        catch (Exception exception)
        {
            RaiseFailed(control, window, exception);
            return null;
        }
    }

    // The same as ReadAsync, but a clipboard that fails raises no event.
    public static async Task<string?> ReadSilentlyAsync(Control control)
    {
        try
        {
            return await ReadFromAsync(WindowOf(control));
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static async Task WriteAsync(Control control, string text)
    {
        var window = WindowOf(control);
        try
        {
            if (ClipboardOf(window) is { } clipboard)
                await clipboard.SetTextAsync(text);
        }
        catch (Exception exception)
        {
            RaiseFailed(control, window, exception);
        }
    }

    private static async Task<string?> ReadFromAsync(TopLevel? window)
    {
        if (ClipboardOf(window) is { } clipboard)
            return await clipboard.GetTextAsync();
        return null;
    }

    // The clipboard answers late. The window raises the event for a control that left it.
    private static void RaiseFailed(Control control, TopLevel? window, Exception exception)
    {
        Interactive? target = control;
        if (WindowOf(control) != window)
            target = window;
        target?.RaiseEvent(new ClipboardFailedEventArgs(FailedEvent, exception.Message));
    }

    // A popup can have a top level of its own. The window is the one that opened the popup.
    private static TopLevel? WindowOf(Control control) => PopupSessions.WindowOf(TopLevel.GetTopLevel(control));

    private static IValueClipboard? ClipboardOf(TopLevel? window)
    {
        if (window?.GetValue(ClipboardProperty) is { } clipboard)
            return clipboard;
        return window?.Clipboard is { } system ? new SystemClipboard(system) : null;
    }

    private sealed class SystemClipboard(IClipboard clipboard) : IValueClipboard
    {
        public Task<string?> GetTextAsync() => clipboard.GetTextAsync();

        public Task SetTextAsync(string text) => clipboard.SetTextAsync(text);
    }
}
