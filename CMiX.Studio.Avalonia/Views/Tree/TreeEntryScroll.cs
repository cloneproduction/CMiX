// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree.Layout;

namespace CMiX.Studio.Avalonia.Views.Tree;

// Finds the scroller around the panel of the entries, gives the entry window and hears each scroll.
internal sealed class TreeEntryScroll
{
    private readonly Control panel;
    private readonly Action scrolled;

    private ScrollViewer? scroller;

    public TreeEntryScroll(Control panel, Action scrolled)
    {
        this.panel = panel;
        this.scrolled = scrolled;
    }

    // With no scroller, every entry has a control.
    public TreeEntryWindow Window => scroller is null ? TreeEntryWindow.All : TreeEntryWindow.Around(ViewTop, ViewHeight);

    private double ViewTop => (scroller?.Offset.Y ?? 0) - panel.Bounds.Y;

    // Before the first layout the scroller has no viewport, so the window height stands for it.
    private double ViewHeight => scroller is { Viewport.Height: > 0 } shown ? shown.Viewport.Height : TopLevel.GetTopLevel(panel)?.ClientSize.Height ?? 0;

    public bool IsViewIn(TreeEntryWindow window) => window.Holds(ViewTop, ViewHeight);

    public void Attach()
    {
        scroller = panel.FindAncestorOfType<ScrollViewer>();
        if (scroller is not null)
            scroller.ScrollChanged += OnScrollChanged;
    }

    public void Detach()
    {
        if (scroller is not null)
            scroller.ScrollChanged -= OnScrollChanged;
        scroller = null;
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => scrolled();
}
