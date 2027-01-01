// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Popups.Input;

// The close rules of the open popup: the pointer away, a pick, Escape, a click in another application, and the child popups.
internal sealed class PopupCloseRules
{
    private readonly PopupSource source;
    private readonly AvaloniaObject host;
    private readonly PointerAwayCloser closer;
    private readonly List<PopupCloseRules> children = [];
    private PopupCloseRules? parent;
    private Control? openedBy;
    private Control? watchedContent;
    private Window? watchedWindow;

    // A ContextMenu is not IsOpen yet when it raises Opened, so the rules keep their own state.
    private bool watching;

    public PopupCloseRules(PopupSource source)
    {
        this.source = source;
        host = source.Options;
        closer = new PointerAwayCloser(() => PopupClose.GetPointerAwayDistance(host), () => PopupClose.GetClosesOnPointerAway(host),
            () => source.Content, () => openedBy, Close, NearParts);
    }

    public Popup? Hosted { get; private set; }

    public void Start()
    {
        watching = true;
        openedBy = source.Opener;
        Hosted = source.Popup;
        parent = ParentOf(openedBy);
        parent?.children.Add(this);
        WatchContent();
        StartPointerAway();
        WatchWindow();
    }

    public void OnClosed()
    {
        foreach (var child in children.ToList())
            child.Close();

        // The user types in the parent popup, such as a search field: the focus stays there.
        var parentHasFocus = parent?.source.Content is { IsKeyboardFocusWithin: true };
        Stop();
        if (!parentHasFocus)
            FocusOpener();

        openedBy = null;
    }

    public void Stop()
    {
        watching = false;
        closer.Stop();
        UnwatchContent();
        UnwatchWindow();
        parent?.children.Remove(this);
        parent = null;
        Hosted = null;
    }

    public void StartPointerAway()
    {
        if (!watching)
            return;

        var source = openedBy ?? host as Visual;
        closer.Start(source is null ? null : TopLevel.GetTopLevel(source));
    }

    public void StopPointerAway() => closer.Stop();

    // The children close first, so the focus ends on the opener of this popup.
    private void Close()
    {
        foreach (var child in children.ToList())
            child.Close();

        if (source.IsOpen)
            source.Close();
    }

    // The root is read now: a menu closes itself on a click before the posted close runs, and then it has no parent.
    private void PostCloseChain()
    {
        var root = this;
        while (root.parent is not null)
            root = root.parent;

        Dispatcher.UIThread.Post(root.Close);
    }

    // The rules of the nearest open popup that holds the opener.
    private PopupCloseRules? ParentOf(Control? control)
    {
        if (control is null)
            return null;

        foreach (var popup in control.GetSelfAndLogicalAncestors().OfType<Popup>())
        {
            if (RulesOf(popup) is { } found && found != this)
                return found;
        }

        // An entry of the dropdown of a menu bar has the bar item as its logical parent. The popup that shows the entry is the parent.
        if (ShownBy(control) is { } shown && RulesOf(shown) is { } host && host != this)
            return host;

        return null;
    }

    private static PopupCloseRules? RulesOf(Popup popup) => PopupSessions.Of(popup)?.CloseRules;

    // The popup whose host holds the control, or null when the control is not in a popup.
    private static Popup? ShownBy(Control control)
    {
        if (control.GetVisualAncestors().OfType<IPopupHost>().FirstOrDefault() is StyledElement { Parent: Popup popup })
            return popup;

        return null;
    }

    private IEnumerable<Control?> ChildContents() =>
        children.SelectMany(child => child.ChildContents().Prepend(child.source.Content));

    private IEnumerable<Control?> NearParts() => ChildContents().Append(source.Bar);

    private void WatchContent()
    {
        UnwatchContent();
        watchedContent = source.Content;
        if (watchedContent is null)
            return;

        watchedContent.AddHandler(Button.ClickEvent, OnClick);
        watchedContent.AddHandler(MenuItem.ClickEvent, OnMenuItemClick, RoutingStrategies.Bubble, handledEventsToo: true);
        watchedContent.AddHandler(PopupClose.PickedEvent, OnPicked);
        watchedContent.AddHandler(InputElement.KeyDownEvent, OnKeyDown);
        watchedContent.PointerEntered += OnPointerEntered;
    }

    private void UnwatchContent()
    {
        if (watchedContent is null)
            return;

        watchedContent.RemoveHandler(Button.ClickEvent, OnClick);
        watchedContent.RemoveHandler(MenuItem.ClickEvent, OnMenuItemClick);
        watchedContent.RemoveHandler(PopupClose.PickedEvent, OnPicked);
        watchedContent.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        watchedContent.PointerEntered -= OnPointerEntered;
        watchedContent = null;
    }

    // A press, a drag and a release on an entry also raise the click (see PopupPressDrag).
    private void OnClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Button and not ToggleButton and not RepeatButton)
            PostCloseOnClick();
    }

    private void OnMenuItemClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is MenuItem { HasSubMenu: false, StaysOpenOnClick: false })
            PostCloseOnClick();
    }

    // A click closes the chain up to the first popup that keeps open on a click (PopupClose.ClosesOnClick false).
    // A context menu is the last popup that closes: its entry acts on a control of the popup under it.
    private void PostCloseOnClick()
    {
        PopupCloseRules? last = null;
        for (var rules = this; rules is not null && PopupClose.GetClosesOnClick(rules.host); rules = rules.parent)
        {
            last = rules;
            if (rules.host is ContextMenu)
                break;
        }

        if (last is not null)
            Dispatcher.UIThread.Post(last.Close);
    }

    private void OnPicked(object? sender, RoutedEventArgs e)
    {
        if (watchedContent is not null)
            PopupHeldEnter.IgnoreUntilUp(watchedContent);

        PostCloseChain();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape)
            return;

        e.Handled = true;
        Close();
    }

    // The pointer is back in the content, so the pointer going away closes the popup again.
    private void OnPointerEntered(object? sender, PointerEventArgs e) => StartPointerAway();

    // A popup is a window of its own on top of every other. A click in another application must not leave it above that application.
    private void WatchWindow()
    {
        UnwatchWindow();
        var source = openedBy ?? host as Visual;
        var topLevel = source is null ? null : TopLevel.GetTopLevel(source);
        watchedWindow = PopupSessions.WindowOf(topLevel) as Window;
        if (watchedWindow is not null)
            watchedWindow.Deactivated += OnWindowDeactivated;
    }

    private void UnwatchWindow()
    {
        if (watchedWindow is not null)
            watchedWindow.Deactivated -= OnWindowDeactivated;

        watchedWindow = null;
    }

    private void OnWindowDeactivated(object? sender, EventArgs e) => Close();

    private void FocusOpener()
    {
        if (openedBy is { IsEffectivelyVisible: true } control && TopLevel.GetTopLevel(control) is not null)
            control.Focus();
    }
}
