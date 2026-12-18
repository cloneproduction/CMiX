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
using CMiX.Studio.Avalonia.Areas;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Tree;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Views.Keyboard
{
    // Moves the keyboard focus between the panels of the main window (Window.NextPanel, Window.PreviousPanel) and to the tree
    // (Tree.Focus). The panels are the visible side panels (PanelSide), in the reading order of the area tree. A press in a panel
    // gives it the focus. Each panel keeps its last focused control. The focus goes back to that control, else to the first control
    // of the panel that can take the focus.
    // One panel is the active area, as in Cubase: it has the class active. A press in a panel, Ctrl+Tab, Ctrl+Shift+Tab and the focus
    // of a control in a panel make that panel active. The active area stays when the focus goes to a popup or to the window. When the
    // active panel leaves the window, the first panel becomes active.
    public sealed class PanelFocusCycle
    {
        private const string ActiveClass = "active";

        private readonly ProjectTree tree;
        private readonly Dictionary<PanelSide, Control> lastFocused = new();
        private TopLevel? window;
        private PanelSide? active;

        public PanelFocusCycle(ProjectTree tree)
        {
            this.tree = tree;
            NextPanelCommand = new RelayCommand(() => MoveBy(1));
            PreviousPanelCommand = new RelayCommand(() => MoveBy(-1));
            FocusTreeCommand = new RelayCommand(tree.FocusTree);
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
            mainWindow.AddHandler(InputElement.PointerPressedEvent, OnPointerPressedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
            mainWindow.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble);
            mainWindow.AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
            mainWindow.AddHandler(InputElement.KeyDownEvent, OnKeyDownBubble, RoutingStrategies.Bubble);

            Panels();
            if (active is null)
                ActivateTheFirstPanelAfterLayout();
        }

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

            tree.FocusTree();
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
                return new List<PanelSide>();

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
            if (e.Source is not Control control || PanelOf(control) is not { } panel)
                return;

            lastFocused[panel] = control;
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
            if (lastFocused.TryGetValue(panel, out var last) && CanFocus(last) && panel.IsVisualAncestorOf(last) && last.Focus(NavigationMethod.Tab))
                return;

            FocusFirst(panel);
        }

        // The first control of the content of the panel, else of its bar. In a panel of the tree, the focus then goes to the cursor entry.
        private void FocusFirst(PanelSide panel)
        {
            Visual content = panel.FindControl<ContentControl>("content") is { } found ? found : panel;
            var first = FirstFocusable(content) ?? FirstFocusable(panel);
            if (first is null || !first.Focus(NavigationMethod.Tab))
                return;

            if (panel.GetVisualDescendants().OfType<PanelProjectTree>().Any())
                tree.FocusTree();
        }

        private static InputElement? FirstFocusable(Visual root) =>
            root.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(CanFocus);

        private static bool CanFocus(InputElement element) =>
            element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible && element.GetVisualRoot() is not null;
    }
}
