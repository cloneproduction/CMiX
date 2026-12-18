// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Tree.Input
{
    // The key hints of the tree view, one set of hints per mode (TreeHintMode). The footer of the main window shows them.
    internal sealed class TreeHints : TreeBehavior
    {
        private ProjectTree? tree;
        private TopLevel? window;
        private TreeHintMode? shownMode;
        private TextBoxSearchTree? searchField;

        public TreeHintMode Mode
        {
            get
            {
                if (Part<TreeGrab>().IsGrabbing)
                    return TreeHintMode.Grab;

                if (Context.IsMenuOpen)
                    return TreeHintMode.Menu;

                if (Context.Focus.IsSearchFocused())
                    return TreeHintMode.Search;

                return tree?.IsSearchActive == true && Context.Owner.IsKeyboardFocusWithin ? TreeHintMode.Filter : TreeHintMode.Idle;
            }
        }

        // Only a new mode or a new gesture changes the text, so the text never changes for nothing.
        public void Update()
        {
            if (tree is not { } shown)
                return;

            var mode = Mode;
            if (mode != shownMode)
                Show(shown, mode);
        }

        protected override void OnWatch(ProjectTree watched)
        {
            tree = watched;
            watched.PropertyChanged += OnTreeChanged;
            watched.Shortcuts.PropertyChanged += OnShortcutsChanged;
            Part<TreeGrab>().GrabbingChanged += OnModeSourceChanged;
            Context.PanelAdd.Opened += OnModeSourceChanged;
            Context.PanelAdd.Closed += OnModeSourceChanged;
            AttachWindow(TopLevel.GetTopLevel(Context.Owner));
            Show(watched, Mode);
            Context.Lifetime.Post(ShowSearchHints, DispatcherPriority.Loaded);
        }

        protected override void OnUnwatch()
        {
            AttachWindow(null);
            if (searchField != null)
                KeyHintSource.SetHints(searchField, null);

            searchField = null;
            if (tree == null)
                return;

            tree.PropertyChanged -= OnTreeChanged;
            tree.Shortcuts.PropertyChanged -= OnShortcutsChanged;
            Part<TreeGrab>().GrabbingChanged -= OnModeSourceChanged;
            Context.PanelAdd.Opened -= OnModeSourceChanged;
            Context.PanelAdd.Closed -= OnModeSourceChanged;
            tree = null;
        }

        private void AttachWindow(TopLevel? attached)
        {
            window?.RemoveHandler(InputElement.GotFocusEvent, OnWindowFocusChanged);
            window?.RemoveHandler(InputElement.LostFocusEvent, OnWindowFocusChanged);
            window = attached;
            window?.AddHandler(InputElement.GotFocusEvent, OnWindowFocusChanged, RoutingStrategies.Bubble, handledEventsToo: true);
            window?.AddHandler(InputElement.LostFocusEvent, OnWindowFocusChanged, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        private void Show(ProjectTree shown, TreeHintMode mode)
        {
            shownMode = mode;
            KeyHintSource.SetHints(Context.Owner, TreeKeyHints.For(mode, shown.Shortcuts));
        }

        // The search field is in the bar of the side panel, outside the view. It shows the search hints, also while the pointer is away.
        // The bar shows the field after the layout, so the first call is posted.
        private void ShowSearchHints()
        {
            if (tree is not { } shown)
                return;

            searchField ??= Context.Owner.FindAncestorOfType<PanelSide>()?.GetVisualDescendants().OfType<TextBoxSearchTree>().FirstOrDefault();
            if (searchField != null)
                KeyHintSource.SetHints(searchField, TreeKeyHints.For(TreeHintMode.Search, shown.Shortcuts));
        }

        // The focus moves before the next control is known, so the check runs after the event.
        private void OnWindowFocusChanged(object? sender, RoutedEventArgs e) => Context.Lifetime.Post(Update, DispatcherPriority.Input);

        // The grab and the Add panel end while the view leaves the visual tree. The view then takes no new hints.
        private void OnModeSourceChanged(object? sender, EventArgs e)
        {
            if (Context.Lifetime.IsAttached)
                Update();
        }

        private void OnShortcutsChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (tree is not { } shown)
                return;

            Show(shown, Mode);
            ShowSearchHints();
        }

        private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ProjectTree.IsSearchActive))
                Update();
        }
    }
}
