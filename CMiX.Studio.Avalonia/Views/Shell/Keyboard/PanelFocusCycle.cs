// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.KeyHints;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Views.Shell.Keyboard;

// Gives the keys to the panel under the pointer, as Blender does. The panels are the visible side panels (PanelSide). One panel is the
// active area: it has the class active and the focus. The pointer over no panel makes no panel active, so no panel key works. When the
// pointer leaves the window, the last panel is active again. Before the first move, the first panel in the reading order is active.
// The active panel gives the focus to its current item: the cursor entry of the tree, a card, else an item of PanelCurrentItem.
// A panel with no such item is active with no focus. A press in a panel and the focus of a control in a panel make it active too.
// When no control has the focus, the current item of the active panel gets it. A popup, a temporary mode, a pressed button, a text box
// and another window in front keep the keys.
public sealed class PanelFocusCycle
{
    private const string ActiveClass = "active";

    private readonly ProjectTree tree;
    private readonly Dictionary<PanelSide, Control> lastFocused = [];
    private readonly Dictionary<PanelSide, IFocusTarget> lastTargets = [];
    private TopLevel? window;
    private PanelSide? active;

    // The panel that was active last. It stays when no panel is active.
    private PanelSide? lastActive;

    private bool checkIsPosted;

    // The active panel has no current item, so no control has the focus. The next control with the focus clears it.
    private bool foundNoTarget;

    public PanelFocusCycle(ProjectTree tree)
    {
        this.tree = tree;
        FocusTreeCommand = new RelayCommand(tree.SearchCommands.FocusTree);
    }

    // The focus goes to the cursor entry of the tree, in the panel that shows the tree (see TreeSearchCommands.FocusTree).
    public IRelayCommand FocusTreeCommand { get; }

    public PanelSide? Active => active;

    // The main window calls this once. The first panel becomes active.
    public void Attach(TopLevel mainWindow)
    {
        window = mainWindow;
        mainWindow.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerMovedEvent, OnPointerMovedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerExitedEvent, OnPointerExited, RoutingStrategies.Direct, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerPressedEvent, OnPointerPressedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble);
        mainWindow.AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
        mainWindow.AddHandler(InputElement.KeyDownEvent, OnKeyDownBubble, RoutingStrategies.Bubble);

        mainWindow.LayoutUpdated += OnFocusCanBeLost;
        if (mainWindow is Window main)
            main.Activated += OnFocusCanBeLost;
        if (KeyHintPointer.Of(mainWindow) is { } hints)
            hints.HeldEnded += OnHeldEnded;

        ActivateTheFirstPanel();
        if (active is null)
            ActivateTheFirstPanelAfterLayout();
    }

    private void OnFocusCanBeLost(object? sender, EventArgs e) => CheckTheFocus();

    // The check runs posted: a menu that closes or a row that goes away can still give the focus to a control.
    private void CheckTheFocus()
    {
        if (checkIsPosted || foundNoTarget || HasFocusedControl())
            return;

        checkIsPosted = true;
        Dispatcher.UIThread.Post(GiveTheFocusBack, DispatcherPriority.Input);
    }

    private void GiveTheFocusBack()
    {
        checkIsPosted = false;
        if (HasFocusedControl() || AreKeysHeld() || !IsInFront() || active?.GetVisualRoot() is null)
            return;

        foundNoTarget = !TryFocusCurrentItem(active);
    }

    private bool HasFocusedControl() =>
        window?.FocusManager?.GetFocusedElement() is { } focused && !ReferenceEquals(focused, window);

    // A popup is open or a temporary mode runs.
    private bool AreKeysHeld() => KeyHintPointer.Of(window)?.IsHeld == true;

    // False when the Preferences or another window of the application has the keys.
    private bool IsInFront() =>
        window is not Window main || main.IsActive && !main.OwnedWindows.Any(owned => owned.IsActive);

    // Unmarks the active panel and marks this panel.
    private void Activate(PanelSide panel)
    {
        if (ReferenceEquals(active, panel))
            return;

        Unmark();
        active = panel;
        lastActive = panel;
        panel.Classes.Set(ActiveClass, true);
        panel.DetachedFromVisualTree += OnActiveDetached;
    }

    private void Unmark()
    {
        if (active is null)
            return;

        active.Classes.Set(ActiveClass, false);
        active.DetachedFromVisualTree -= OnActiveDetached;
        active = null;
    }

    // No panel is active. The focus leaves its panel, so a key acts on nothing in it.
    private void Deactivate()
    {
        if (active is null)
            return;

        Unmark();
        if (window is not null)
            window.LayoutUpdated -= OnLayoutUpdated;
        if (FocusedPanel() is not null)
            window?.FocusManager?.ClearFocus();
    }

    // The area of the active panel closed. The area tree builds its hosts again, so the first panel is known after the layout.
    private void OnActiveDetached(object? sender, VisualTreeAttachmentEventArgs e) => ActivateTheFirstPanelAfterLayout();

    private void ActivateTheFirstPanelAfterLayout()
    {
        if (window is null)
            return;

        window.LayoutUpdated -= OnLayoutUpdated;
        window.LayoutUpdated += OnLayoutUpdated;
    }

    // The layouts go on until a panel is active.
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (active?.GetVisualRoot() is null)
            ActivateTheFirstPanel();
        if (active?.GetVisualRoot() is not null && window is not null)
            window.LayoutUpdated -= OnLayoutUpdated;
    }

    // The Tempo strip is above the other panels and has no current item, so it is never the first one.
    private void ActivateTheFirstPanel()
    {
        if (Panels().FirstOrDefault(panel => panel.Choice != PanelChoice.Tempo) is { } first)
            Activate(first);
    }

    private void OnPointerMovedTunnel(object? sender, PointerEventArgs e)
    {
        if (e.Pointer.Captured is not null || AreKeysHeld() || IsTextBoxFocused() || !IsInFront())
            return;

        var source = e.Source as Visual;
        var panel = source is null ? null : PanelOf(source);
        if (panel is null)
        {
            Deactivate();
            return;
        }

        if (ReferenceEquals(panel, active) && !IsOverItemWithNoFocus(source))
            return;

        FocusPanel(panel);
    }

    // A tree or a section can come into the active panel after the focus found no target there.
    private bool IsOverItemWithNoFocus(Visual? source) =>
        !HasFocusedControl()
        && (source?.FindAncestorOfType<PanelProjectTree>(includeSelf: true) is not null || source?.FindAncestorOfType<Expander>(includeSelf: true) is not null);

    private void OnPointerExited(object? sender, PointerEventArgs e) => ActivateTheLastPanel();

    private void OnHeldEnded()
    {
        if (window?.IsPointerOver == false)
            ActivateTheLastPanel();
        CheckTheFocus();
    }

    // The pointer is outside the window, so the panel that was active last keeps the keys.
    private void ActivateTheLastPanel()
    {
        if (active is not null || AreKeysHeld())
            return;

        if (lastActive?.GetVisualRoot() is not null)
            Activate(lastActive);
        else
            ActivateTheFirstPanel();

        foundNoTarget = false;
        CheckTheFocus();
    }

    private bool IsTextBoxFocused() => window?.FocusManager?.GetFocusedElement() is Visual focused && IsInTextBox(focused);

    // The panel of the press becomes active, also when a control handles the press.
    private void OnPointerPressedTunnel(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is Visual source && PanelOf(source) is { } panel)
            Activate(panel);
    }

    // Tab with no focus would jump to the first control of the window. A section title takes its arrows before a list around it.
    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab && !HasFocusedControl())
        {
            e.Handled = true;
            return;
        }

        if (FocusedControl() is { } focused && PanelCurrentItem.IsTitle(focused))
            MoveInPanel(focused, e);
    }

    // A list of assets moves the focus itself. Its first and its last asset leave the key to this method.
    private void OnKeyDownBubble(object? sender, KeyEventArgs e)
    {
        if (FocusedControl() is { } focused && PanelCurrentItem.IsItem(focused))
            MoveInPanel(focused, e);
    }

    // Up and Down move the focus to the item above and below in the panel.
    private void MoveInPanel(Control focused, KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || AreKeysHeld() || PanelOf(focused) is not { } panel)
            return;

        Control? next;
        switch (e.Key)
        {
            case Key.Down: next = PanelCurrentItem.After(panel, focused); break;
            case Key.Up: next = PanelCurrentItem.Before(panel, focused); break;
            default: return;
        }

        e.Handled = true;
        if (next is ContentControlNearView place)
            next = place.ShowNow();
        if (next is null)
            return;

        next.Focus(NavigationMethod.Directional);
        next.BringIntoView();
    }

    private Control? FocusedControl() => window?.FocusManager?.GetFocusedElement() as Control;

    // The visible side panels, in the reading order of the area tree (AreaTree.Leaves).
    public IReadOnlyList<PanelSide> Panels()
    {
        if (window?.GetVisualDescendants().OfType<PanelAreas>().FirstOrDefault() is not { Tree: { } areaTree } areas)
            return [];

        return areaTree.Leaves()
            .Select(leaf => areas.HostOf(leaf)?.Child as PanelSide)
            .OfType<PanelSide>()
            .Where(panel => panel.IsEffectivelyVisible)
            .ToList();
    }

    // A press in a panel gives the panel the focus, also on a part that takes no focus: the surface or an empty space.
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not Visual source || PanelOf(source) is not { } panel || FocusedPanel() == panel)
            return;

        FocusPanel(panel);
    }

    private void OnGotFocus(object? sender, GotFocusEventArgs e)
    {
        if (ReferenceEquals(e.Source, window))
        {
            CheckTheFocus();
            return;
        }

        foundNoTarget = false;
        if (e.Source is not Control control || PanelOf(control) is not { } panel)
            return;

        lastFocused[panel] = control;
        if (control.FindAncestorOfType<IFocusTarget>(includeSelf: true) is { } target)
            lastTargets[panel] = target;
        else
            lastTargets.Remove(panel);
        Activate(panel);
    }

    private static PanelSide? PanelOf(Visual visual) =>
        visual as PanelSide ?? visual.FindAncestorOfType<PanelSide>();

    private PanelSide? FocusedPanel() =>
        window?.FocusManager?.GetFocusedElement() is Visual focused ? PanelOf(focused) : null;

    // The panel becomes active and its current item gets the focus. With no current item, no control has the focus.
    public void FocusPanel(PanelSide panel)
    {
        Activate(panel);
        if (TryFocusCurrentItem(panel))
            return;

        foundNoTarget = true;
        window?.FocusManager?.ClearFocus();
    }

    // The control that had the focus last gives its safe item, so no key changes a value or types a text by accident.
    private bool TryFocusCurrentItem(PanelSide panel)
    {
        var last = LastFocusedOf(panel) is { } focused ? PanelCurrentItem.ItemOf(focused) : null;
        var target = TargetOf(panel)?.FocusTarget(last) ?? last ?? PanelCurrentItem.FirstOf(panel);
        return target is not null && target.Focus(NavigationMethod.Tab);
    }

    private Control? LastFocusedOf(PanelSide panel) =>
        lastFocused.TryGetValue(panel, out var last) && PanelCurrentItem.CanFocus(last) && panel.IsVisualAncestorOf(last) ? last : null;

    // The tree of the panel, else the part that held the last focused control.
    private IFocusTarget? TargetOf(PanelSide panel)
    {
        if (panel.GetVisualDescendants().OfType<PanelProjectTree>().FirstOrDefault() is { } shownTree)
            return shownTree;

        if (lastTargets.TryGetValue(panel, out var target) && target is Visual part && panel.IsVisualAncestorOf(part))
            return target;

        return null;
    }

    private static bool IsInTextBox(Visual element) =>
        element is TextBox || element.FindAncestorOfType<TextBox>() is not null;
}
