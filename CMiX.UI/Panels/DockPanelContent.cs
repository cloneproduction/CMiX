// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;

namespace CMiX.UI.Panels
{
    // The parts of a box of ControlHeightMD: an icon, the chevron, a text. Its style sets the gap between the parts and the padding of a text.
    // A text part at the start or the end of the panel has its text one gap from that edge, as far in as the ink of an icon.
    // A text part is a TextBlock, a presenter of a text, a text box, or a Border that pads a text.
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
            var left = 0.0;
            var right = 0.0;
            if (TextSpaceOf(PartAt(Dock.Left)) is Thickness start)
            {
                left = Math.Max(0, HorizontalSpacing - start.Left);
            }
            if (TextSpaceOf(PartAt(Dock.Right)) is Thickness end)
            {
                right = Math.Max(0, HorizontalSpacing - end.Right);
            }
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

        // The space between the edges of a text part and its text. Null when the part is not a text part. A centred text touches no edge.
        private static Thickness? TextSpaceOf(Control? part)
        {
            if (part is TextBlock block && block.HorizontalAlignment != HorizontalAlignment.Center)
            {
                return block.Padding;
            }
            if (part is ContentPresenter presenter && presenter.HorizontalContentAlignment != HorizontalAlignment.Center)
            {
                presenter.ApplyTemplate();
                if (presenter.Child is TextBlock shown)
                {
                    return shown.Padding;
                }
            }
            if (part is TextBox box && box.TextAlignment != TextAlignment.Center)
            {
                return box.BorderThickness + box.Padding;
            }
            if (part is ScrollViewer viewer && HoldsTextPresenter(viewer.Content))
            {
                return viewer.Margin + viewer.Padding;
            }
            if (part is Border border && border.HorizontalAlignment != HorizontalAlignment.Center && HoldsText(border.Child))
            {
                return border.Padding;
            }
            return null;
        }

        // A Border that pads a text as a text box pads its text: a TextBlock, or a presenter that shows one.
        private static bool HoldsText(Control? child)
        {
            if (child is TextBlock)
            {
                return true;
            }
            if (child is ContentPresenter presenter)
            {
                presenter.ApplyTemplate();
                return presenter.Child is TextBlock;
            }
            return false;
        }

        // The text of a text box: a TextPresenter, alone or in a panel with the placeholder.
        private static bool HoldsTextPresenter(object? content)
        {
            if (content is TextPresenter)
            {
                return true;
            }
            return content is Panel panel && panel.Children.Any(child => child is TextPresenter);
        }
    }
}
