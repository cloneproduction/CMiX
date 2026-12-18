// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Tree;

namespace CMiX.Studio.Avalonia.Views.Tree.Input
{
    // The last place of the pointer over the tree, in the control that holds its menus.
    internal sealed class TreeLastPointer : TreeBehavior
    {
        private WindowBase? window;
        private bool isForgotten;

        public Point Last { get; private set; }

        // False after the pointer leaves the tree or the window deactivates, until the pointer moves over the tree again.
        public bool IsOverTree => Context.State.IsPointerOverTree && !isForgotten;

        protected override void OnWatch(ProjectTree tree)
        {
            Context.Owner.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            window = TopLevel.GetTopLevel(Context.Owner) as WindowBase;
            if (window is not null)
                window.Deactivated += OnDeactivated;
        }

        protected override void OnUnwatch()
        {
            Context.Owner.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
            if (window is not null)
                window.Deactivated -= OnDeactivated;
            window = null;
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            Last = e.GetPosition(Context.Scroller);
            isForgotten = false;
        }

        private void OnDeactivated(object? sender, EventArgs e) => isForgotten = true;
    }
}
