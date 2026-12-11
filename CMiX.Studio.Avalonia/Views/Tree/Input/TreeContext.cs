// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Tree.Input.Focus;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Tree.Input
{
    // What the behaviors of the tree share: the named controls of the view, its lifetime, its state and its Add panel.
    internal sealed class TreeContext
    {
        public TreeContext(PanelProjectTree owner)
        {
            Owner = owner;
            Entries = owner.Entries;
            Scroller = owner.Scroller;
            HintStrip = owner.HintStrip;
            EndRoomSpace = owner.EndRoomSpace;
            DragNote = owner.DragNote;
            Lifetime = new TreeViewLifetime();
            State = new TreeViewState();
            Focus = new TreeFocus(owner);
        }

        private PanelAdd? panelAdd;

        public PanelProjectTree Owner { get; }

        public PanelTreeEntries Entries { get; }

        public ScrollViewer Scroller { get; }

        public KeyHintStrip HintStrip { get; }

        public Control EndRoomSpace { get; }

        public TextBlock DragNote { get; }

        public TreeViewLifetime Lifetime { get; }

        public TreeViewState State { get; }

        public TreeFocus Focus { get; }

        // The one Add panel of the window. The context keeps the panel it found first, so a behavior unwatches the panel it watched.
        public PanelAdd PanelAdd => panelAdd ??= PanelAdd.Of(Owner) ?? throw new InvalidOperationException("The tree is not in a window.");

        public TreeInputOwner InputOwner { get; set; }

        public bool IsMenuOpen => Scroller.ContextMenu?.IsOpen == true || PanelAdd.IsOpen;

        // The offset of the scroller is read now, so the point is right also in a scroll that the layout has not shown yet.
        public TreePoint ToEntries(Point inScroller) => new(inScroller.X - Entries.Bounds.X, inScroller.Y + Scroller.Offset.Y - Entries.Bounds.Y);

        public double ClampOffset(double y) => Math.Clamp(y, 0, Math.Max(0, Scroller.Extent.Height - Scroller.Viewport.Height));

        public void ScrollTo(double y) => Scroller.Offset = Scroller.Offset.WithY(ClampOffset(y));

        public T Part<T>() where T : TreeBehavior => Interaction.GetBehaviors(Owner).OfType<T>().Single();
    }
}
