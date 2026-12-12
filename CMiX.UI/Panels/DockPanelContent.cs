// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;

namespace CMiX.UI.Panels
{
    // The parts of a box of ControlHeightMD: an icon, the chevron, a text. Its style sets the gap between the parts and the padding of a text.
    // A text part at the start or the end of the panel has its text one gap from that edge, as far in as the ink of an icon.
    public class DockPanelContent : DockPanel
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            var inset = TextInset();
            return base.MeasureOverride(availableSize.Deflate(inset)).Inflate(inset);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var inset = TextInset();
            base.ArrangeOverride(finalSize.Deflate(inset));
            if (inset.Left > 0)
            {
                foreach (var child in Children)
                {
                    var slot = LayoutInformation.GetPreviousArrangeBounds(child);
                    if (child.IsVisible && slot.HasValue)
                    {
                        child.Arrange(slot.Value.Translate(new Vector(inset.Left, 0)));
                    }
                }
            }
            return finalSize;
        }

        private Thickness TextInset()
        {
            var start = TextOf(PartAt(Dock.Left));
            var end = TextOf(PartAt(Dock.Right));
            var left = start == null ? 0 : Math.Max(0, HorizontalSpacing - start.Padding.Left);
            var right = end == null ? 0 : Math.Max(0, HorizontalSpacing - end.Padding.Right);
            return new Thickness(left, 0, right, 0);
        }

        // The visible part at the edge: the first part docked at it, else the part that fills.
        private Control? PartAt(Dock edge)
        {
            var fill = LastChildFill ? Children.Count - 1 : Children.Count;
            for (var i = 0; i < Children.Count; i++)
            {
                var child = Children[i];
                if (!child.IsVisible)
                {
                    continue;
                }
                if (i >= fill || GetDock(child) == edge)
                {
                    return child;
                }
            }
            return null;
        }

        // A centred text touches no edge.
        private static TextBlock? TextOf(Control? part)
        {
            if (part is TextBlock block && block.HorizontalAlignment != HorizontalAlignment.Center)
            {
                return block;
            }
            if (part is ContentPresenter presenter && presenter.HorizontalContentAlignment != HorizontalAlignment.Center)
            {
                presenter.ApplyTemplate();
                return presenter.Child as TextBlock;
            }
            return null;
        }
    }
}
