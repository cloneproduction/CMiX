// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Areas.Layout;
using CMiX.UI.Areas.Tree;

namespace CMiX.UI.Areas.Splitting
{
    // The highlight of the area that the split mode splits, and the line where the split goes. Its style gives the brushes.
    public class AreaSplitPreview : Panel
    {
        public static readonly StyledProperty<double> LineSizeProperty =
            AvaloniaProperty.Register<AreaSplitPreview, double>(nameof(LineSize));

        private Rect area;
        private SplitDirection direction;
        private double position;

        static AreaSplitPreview()
        {
            AffectsArrange<AreaSplitPreview>(LineSizeProperty);
        }

        public AreaSplitPreview()
        {
            Highlight.Classes.Add("highlight");
            Line.Classes.Add("line");
            Children.Add(Highlight);
            Children.Add(Line);
            IsVisible = false;
        }

        public double LineSize
        {
            get => GetValue(LineSizeProperty);
            set => SetValue(LineSizeProperty, value);
        }

        internal Border Highlight { get; } = new();

        internal Border Line { get; } = new() { IsHitTestVisible = false };

        // The highlight takes the pointer with the resize cursor of the edge that a commit makes.
        internal void Start(SplitDirection direction)
        {
            this.direction = direction;
            IsVisible = true;
            if (direction == SplitDirection.Horizontal)
            {
                Highlight.Cursor = new Cursor(StandardCursorType.SizeWestEast);
            }
            else
            {
                Highlight.Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
            }
        }

        internal void Show(Rect area, double position)
        {
            this.area = area;
            this.position = position;
            InvalidateArrange();
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var across = direction.Turn(area);
            Highlight.Arrange(area);
            Line.Arrange(direction.Turn(new Rect(position - LineSize / 2, across.Y, LineSize, across.Height)));
            return finalSize;
        }
    }
}
