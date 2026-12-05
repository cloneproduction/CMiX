// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;

namespace CMiX.Studio.Avalonia.Views
{
    // Keeps one entry still on the screen while cards close above it, and puts the anchor back in each frame of the slide.
    internal sealed class TreeScrollAnchor : TreeBehavior
    {
        // At a scale of 125% or 150% the scroll rounds to pixels, so a smaller change would scroll again at each frame.
        private const double MinMove = 0.5;

        private readonly FrameHold hold = new();

        private PanelTreeEntries Entries => Context.Entries;

        private ScrollViewer Scroller => Context.Scroller;

        // The entry of the node, when the whole entry is in view.
        public AnchoredEntry? CaptureEntry(TreeNode node)
        {
            if (Entries.EntryOf(node) is not { } entry)
                return null;

            var top = TopInView(entry);
            return top >= 0 && top + entry.Box.Bounds.Height <= Scroller.Viewport.Height ? new AnchoredEntry(node, top) : null;
        }

        // The first entry with its top in view.
        public AnchoredEntry? CaptureFirstEntryInView()
        {
            foreach (var entry in EntriesInOrder())
                if (entry.DataContext is TreeNode node && TopInView(entry) >= 0)
                    return new AnchoredEntry(node, TopInView(entry));

            return null;
        }

        public void KeepStill(AnchoredEntry? anchor, Func<IReadOnlyList<TreeNode>> close)
        {
            hold.Stop();
            var closed = close();
            Entries.ApplyTreeChanges();
            if (anchor is not { } kept)
                return;

            Scroller.UpdateLayout();
            Place(kept);
            if (closed.Count > 0 && TopLevel.GetTopLevel(Scroller) is { } top)
                hold.Run(top, () => Place(kept), () => IsSliding(kept));
        }

        public void EndHold() => hold.Stop();

        private void Place(AnchoredEntry kept)
        {
            if (Entries.EntryOf(kept.Node) is not { } entry)
                return;

            var top = TopInView(entry);
            var offset = Context.ClampOffset(Scroller.Offset.Y + top - kept.Top);
            if (Math.Abs(offset - Scroller.Offset.Y) >= MinMove)
                Context.ScrollTo(offset);
        }

        private bool IsSliding(AnchoredEntry kept) =>
            Entries.EntryOf(kept.Node) is { Place: { } place } entry && Math.Abs(TreeEntrySlide.ShownTopOf(entry) - place.Y) >= MinMove;

        private IEnumerable<EntryTree> EntriesInOrder() =>
            Entries.Layout.Places.Select(place => Entries.RealizedEntryOf(place.Key)).OfType<EntryTree>();

        // From the top of the entry and the offset, not from the screen, so a step before the next layout reads the new offset.
        private double TopInView(EntryTree entry) => Entries.Bounds.Y + TreeEntrySlide.ShownTopOf(entry) - Scroller.Offset.Y;
    }
}
