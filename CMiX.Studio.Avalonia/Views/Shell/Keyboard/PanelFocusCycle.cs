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
using CMiX.UI.KeyHints;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Views.Shell.Keyboard;

// Moves the keyboard focus between the panels of the main window (Window.NextPanel, Window.PreviousPanel) and to the tree
// (Tree.Focus). The panels are the visible side panels (PanelSide), in the reading order of the area tree. A press in a panel
// gives it the focus. Each panel has a current item (IFocusTarget): the cursor entry of the tree. A panel with no such part has its
// last focused control. With no current item, a click and a key pick its first control, and the pointer picks nothing.
// One panel is the active area, as in Cubase: it has the class active. The pointer that goes into a panel, a press in it, Ctrl+Tab,
// Ctrl+Shift+Tab and the focus of a control in a panel make that panel active. The active area stays when the focus goes to a popup.
// When the active panel leaves the window, the first panel becomes active.
// The last change wins. After a change by a key, the pointer takes the keys back when it goes into a panel or moves more than
// MoveDistance. A panel can take nothing from the pointer (PanelChoice.TakesKeysFromPointer). The pointer over no panel changes nothing.
// When no control has the focus, the current item of the active panel gets it. A popup, a temporary mode and another window in
// front keep the keys. A text box keeps them from the pointer.
public sealed class PanelFocusCycle
{
    // A shorter move after a key is a shake of the hand.
    public const double MoveDistance = 12;

    private const string ActiveClass = "active";

    private readonly ProjectTree tree;
    private readonly Dictionary<PanelSide, Control> lastFocused = [];
    private readonly Dictionary<PanelSide, IFocusTarget> lastTargets = [];
    private TopLevel? window;
    private PanelSide? active;
    private PanelSide? pointed;
    private Point pointerPlace;

    // The place of the pointer when a key changed the panel. Null when the pointer can take the keys.
    private Point? placeAtKeyChange;

    private bool checkIsPosted;

    // The active panel has no current item, so no control has the focus. The next control with the focus clears it.
    private bool foundNoTarget;

    public PanelFocusCycle(ProjectTree tree)
    {
        this.tree = tree;
        NextPanelCommand = new RelayCommand(() => MoveBy(1));
        PreviousPanelCommand = new RelayCommand(() => MoveBy(-1));
        FocusTreeCommand = new RelayCommand(FocusTree);
    }

    public IRelayCommand NextPanelCommand { get; }
    public IRelayCommand PreviousPanelCommand { get; }

    // The focus goes to the cursor entry of the tree, in the panel that shows the tree (see ProjectTree.FocusTree).
    public IRelayCommand FocusTreeCommand { get; }

    // The main window calls this once. The cycle then records the focused control of each panel, and Escape goes back to the tree.
    // The first panel becomes active.
    public void Attach(TopLevel mainWindow)
    {
        window = mainWindow;
        mainWindow.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerMovedEvent, OnPointerMovedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerPressedEvent, OnPointerPressedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble);
        mainWindow.AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        mainWindow.AddHandler(InputElement.KeyDownEvent, OnKeyDownBubble, RoutingStrategies.Bubble);

        mainWindow.LayoutUpdated += OnFocusCanBeLost;
        if (mainWindow is Window main)
            main.Activated += OnFocusCanBeLost;
        if (KeyHintPointer.Of(mainWindow) is { } hints)
            hints.HeldEnded += CheckTheFocus;

        Panels();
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

        if (active is not null)
        {
            active.Classes.Set(ActiveClass, false);
            active.DetachedFromVisualTree -= OnActiveDetached;
        }

        active = panel;
        panel.Classes.Set(ActiveClass, true);
        panel.DetachedFromVisualTree += OnActiveDetached;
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

    // Panels makes the first panel active when the active panel is not one of them. The layouts go on until a panel is active.
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        Panels();
        if (active?.GetVisualRoot() is not null && window is not null)
            window.LayoutUpdated -= OnLayoutUpdated;
    }

    private void OnPointerMovedTunnel(object? sender, PointerEventArgs e)
    {
        pointerPlace = e.GetPosition(window);
        if (placeAtKeyChange is { } place && Point.Distance(place, pointerPlace) > MoveDistance)
            placeAtKeyChange = null;

        if (e.Pointer.Captured is not null || AreKeysHeld() || IsTextBoxFocused() || !IsInFront())
            return;

        var panel = e.Source is Visual source ? PanelOf(source) : null;
        var isEntered = !ReferenceEquals(panel, pointed);
        pointed = panel;
        if (panel is null || panel.Choice?.TakesKeysFromPointer != true)
            return;

        if (ReferenceEquals(panel, active) && !IsOverTreeWithNoFocus(e.Source as Visual))
            return;

        if (!isEntered && placeAtKeyChange is not null)
            return;

        Activate(panel);
        if (TryFocusCurrentItem(panel))
            return;

        foundNoTarget = true;
        window?.FocusManager?.ClearFocus();
    }

    // A tree can come back into the active panel after the focus found no target there.
    private bool IsOverTreeWithNoFocus(Visual? source) =>
        !HasFocusedControl() && source?.FindAncestorOfType<PanelProjectTree>(includeSelf: true) is not null;

    private bool IsTextBoxFocused() => window?.FocusManager?.GetFocusedElement() is Visual focused && IsInTextBox(focused);

    private void FocusTree()
    {
        placeAtKeyChange = pointerPlace;
        tree.FocusTree();
    }

    // The pointer of the press is recorded, and the panel of the press becomes active, also when a control handles the press.
    private void OnPointerPressedTunnel(object? sender, PointerPressedEventArgs e)
    {
        lastPointer = e.Pointer;
        if (e.Source is Visual source && PanelOf(source) is { } panel)
            Activate(panel);
    }

    // The pointer of the last press. While it has a capture, a drag runs.
    private IPointer? lastPointer;

    // True when the Escape that goes down now started where no editor takes it. The state is read before the controls see the key:
    // an editor can end its edit on Escape and not mark the key as handled.
    private bool escapeToTree;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e) =>
        escapeToTree = e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && !e.Handled && CanGoBackToTree();

    // Escape that no control handled puts the focus on the cursor entry of the tree. Escape backs out one level only: a text box,
    // a popup, a drag and the tree itself keep their Escape.
    private void OnKeyDownBubble(object? sender, KeyEventArgs e)
    {
        var goBack = escapeToTree;
        escapeToTree = false;
        if (!goBack || e.Key != Key.Escape)
            return;

        FocusTree();
        e.Handled = true;
    }

    private bool CanGoBackToTree()
    {
        if (lastPointer?.Captured is not null)
            return false;

        if (window?.FocusManager?.GetFocusedElement() is not Visual focused || ReferenceEquals(focused, window))
            return true;

        return ReferenceEquals(focused.GetVisualRoot(), window)
            && focused is not TextBox && focused.FindAncestorOfType<TextBox>() is null
            && focused is not PanelProjectTree && focused.FindAncestorOfType<PanelProjectTree>() is null;
    }

    // The visible side panels, in the reading order of the area tree (AreaTree.Leaves). A Tempo panel is not in the cycle.
    // When the active panel is not one of them, the first panel becomes active.
    public IReadOnlyList<PanelSide> Panels()
    {
        if (window?.GetVisualDescendants().OfType<PanelAreas>().FirstOrDefault() is not { Tree: { } areaTree } areas)
            return [];

        var panels = areaTree.Leaves()
            .Select(leaf => areas.HostOf(leaf)?.Child as PanelSide)
            .OfType<PanelSide>()
            .Where(panel => panel.IsEffectivelyVisible && panel.Choice != PanelChoice.Tempo)
            .ToList();

        if (panels.Count > 0 && (active is null || IndexOf(panels, active) < 0))
            Activate(panels[0]);

        return panels;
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

    // The step counts from the active panel. Panels makes a panel active when there is a panel.
    private void MoveBy(int step)
    {
        var panels = Panels();
        if (panels.Count == 0 || active is null)
            return;

        placeAtKeyChange = pointerPlace;
        var next = (IndexOf(panels, active) + step + panels.Count) % panels.Count;
        FocusPanel(panels[next]);
    }

    private static int IndexOf(IReadOnlyList<PanelSide> panels, PanelSide panel)
    {
        for (var i = 0; i < panels.Count; i++)
            if (ReferenceEquals(panels[i], panel))
                return i;

        return -1;
    }

    // The panel becomes active, also when it has no control that can take the focus.
    public void FocusPanel(PanelSide panel)
    {
        Activate(panel);
        if (LastFocusedOf(panel) is { } last && IsInTextBox(last) && last.Focus(NavigationMethod.Tab))
            return;

        if (!TryFocusCurrentItem(panel))
            FocusFirst(panel);
    }

    // A text box is never the current item: the next key would type into it.
    private bool TryFocusCurrentItem(PanelSide panel)
    {
        var last = LastFocusedOf(panel);
        if (last is not null && IsInTextBox(last))
            last = null;

        if (TargetOf(panel)?.FocusTarget(last) is { } target && target.Focus(NavigationMethod.Tab))
            return true;

        return last is not null && last.Focus(NavigationMethod.Tab);
    }

    // Only a key or a click picks a control that the user did not use: with the pointer, Space would press it by accident.
    private void FocusFirst(PanelSide panel)
    {
        Visual content = panel.FindControl<ContentControl>("content") is { } found ? found : panel;
        var first = FirstFocusable(content) ?? FirstFocusable(panel);
        first?.Focus(NavigationMethod.Tab);
    }

    private Control? LastFocusedOf(PanelSide panel) =>
        lastFocused.TryGetValue(panel, out var last) && CanFocus(last) && panel.IsVisualAncestorOf(last) ? last : null;

    // The tree of the panel, else the part that held the last focused control.
    private IFocusTarget? TargetOf(PanelSide panel)
    {
        if (panel.GetVisualDescendants().OfType<PanelProjectTree>().FirstOrDefault() is { } shownTree)
            return shownTree;

        if (lastTargets.TryGetValue(panel, out var target) && target is Visual part && panel.IsVisualAncestorOf(part))
            return target;

        return null;
    }

    private static InputElement? FirstFocusable(Visual root) =>
        root.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(element => CanFocus(element) && !IsInTextBox(element));

    private static bool IsInTextBox(Visual element) =>
        element is TextBox || element.FindAncestorOfType<TextBox>() is not null;

    private static bool CanFocus(InputElement element) =>
        element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible && element.GetVisualRoot() is not null;
}
