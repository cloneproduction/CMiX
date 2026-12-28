// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

// The Keymap page: the drawn keyboard and the lists of the shortcuts. It gives the keys of its window to the state of the keyboard.
public partial class SettingsShortcut : UserControl
{
    private ShortcutKeyboard? keyboardState;
    private TopLevel? window;
    private IDisposable? heldModifiers;

    public SettingsShortcut()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is ShortcutTable table)
            keyboardState = table.Keyboard;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        window = TopLevel.GetTopLevel(this)!;
        window.KeyDown += OnWindowKeyDown;
        // A button handles the release of Space, and the drawn key must still go off.
        window.AddHandler(KeyUpEvent, OnWindowKeyUp, RoutingStrategies.Bubble, handledEventsToo: true);
        if (window is WindowBase windowBase)
        {
            windowBase.Activated += OnWindowActivated;
            windowBase.Deactivated += OnWindowDeactivated;
        }

        keyboardState?.FollowLanguage();
        heldModifiers = window.GetPropertyChangedObservable(KeyHintPointer.HeldModifiersProperty).Subscribe(OnHeldModifiersChanged);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        window!.KeyDown -= OnWindowKeyDown;
        window.RemoveHandler(KeyUpEvent, OnWindowKeyUp);
        if (window is WindowBase windowBase)
        {
            windowBase.Activated -= OnWindowActivated;
            windowBase.Deactivated -= OnWindowDeactivated;
        }

        heldModifiers!.Dispose();
        // The keys are still a part of the window here. A change of their looks now breaks them, so the clear comes after.
        if (keyboardState is not null)
            Dispatcher.UIThread.Post(keyboardState.Clear);
    }

    private void OnHeldModifiersChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (keyboardState is not null)
            keyboardState.HeldModifiers = e.GetNewValue<KeyModifiers>();
    }

    // A key that no control used, as a box that records. Escape closes the window.
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        keyboardState?.FollowLanguage();
        if (e.Key != Key.Escape)
            keyboardState?.Press(e.Key);
    }

    private void OnWindowKeyUp(object? sender, KeyEventArgs e) => keyboardState?.Release(e.Key);

    private void OnWindowActivated(object? sender, EventArgs e) => keyboardState?.FollowLanguage();

    private void OnWindowDeactivated(object? sender, EventArgs e) => keyboardState?.ReleaseAll();

    private void OnEntryPointerEntered(object? sender, PointerEventArgs e)
    {
        if (keyboardState is not null)
            keyboardState.PointedEntry = EntryOf(sender);
    }

    // The pointer can enter the next line before it leaves this one.
    private void OnEntryPointerExited(object? sender, PointerEventArgs e)
    {
        if (keyboardState is not null && keyboardState.PointedEntry == EntryOf(sender))
            keyboardState.PointedEntry = null;
    }

    private static ShortcutEntry? EntryOf(object? line) => (line as Control)?.DataContext as ShortcutEntry;
}
