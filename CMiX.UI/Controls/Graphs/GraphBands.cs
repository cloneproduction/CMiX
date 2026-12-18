// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Graphs
{
    // Draws the bands of the Time axis of a graph. The control gives the tokens, the corners and the font.
    internal static class GraphBands
    {
        private const string CellLineBrushKey = "OutlinePanelBrush";
        private const string BandBrushKey = "SurfaceSubBandBrush";
        private const string BandLineBrushKey = "OutlineInputBrush";
        private const string LabelBrushKey = "TextMutedBrush";
        private const string LabelFontSizeKey = "FontSizeXS";
        private const string LabelInsetKey = "SpacingSM";

        // Every other band is darker. A faint line marks each cell, and a stronger line starts each band after the first.
        public static void DrawBands(TemplatedControl control, DrawingContext context, Rect box, TimeGrid grid, int columns, int rows, double thickness)
        {
            var bands = Bands(grid, box);
            for (var index = 1; index < bands.Count; index += 2)
                context.DrawRectangle(ThemeResource.Find<IBrush>(control, BandBrushKey), null, BandShape(control, bands[index], index == bands.Count - 1));

            var cellPen = new Pen(ThemeResource.Find<IBrush>(control, CellLineBrushKey), thickness);
            for (var i = 1; i < columns; i++)
            {
                var x = box.X + box.Width * i / columns;
                context.DrawLine(cellPen, new Point(x, box.Top), new Point(x, box.Bottom));
            }

            for (var i = 1; i < rows; i++)
            {
                var y = box.Y + box.Height * i / rows;
                context.DrawLine(cellPen, new Point(box.Left, y), new Point(box.Right, y));
            }

            var bandPen = new Pen(ThemeResource.Find<IBrush>(control, BandLineBrushKey), thickness);
            for (var index = 1; index < bands.Count; index++)
                context.DrawLine(bandPen, bands[index].TopLeft, bands[index].BottomLeft);
        }

        // Each band shows its start unit at its bottom left.
        public static void DrawLabels(TemplatedControl control, DrawingContext context, Rect box, TimeGrid grid)
        {
            var bands = Bands(grid, box);
            for (var index = 0; index < bands.Count; index++)
                DrawLabel(control, context, bands[index], Label(grid, index));
        }

        // The box of each band, from the left. The last band ends at the length, so it can be a part of a band.
        public static IReadOnlyList<Rect> Bands(TimeGrid grid, Rect box)
        {
            var bands = new List<Rect>();
            if (!grid.HasLength)
                return bands;

            var perBand = grid.UnitsPerBand;
            for (var index = 0; index * perBand < grid.Length; index++)
            {
                var left = box.X + box.Width * index * perBand / grid.Length;
                var right = box.X + box.Width * Math.Min(1, (index + 1) * perBand / grid.Length);
                bands.Add(new Rect(left, box.Top, right - left, box.Height));
            }
            return bands;
        }

        // The start unit of a band, the text of its label.
        public static string Label(TimeGrid grid, int index) =>
            (index * grid.UnitsPerBand).ToString(CultureInfo.InvariantCulture);

        // The last band takes the right corners of the graph, so its fill stays inside the round outline.
        private static RoundedRect BandShape(TemplatedControl control, Rect band, bool isLast)
        {
            if (!isLast)
                return new RoundedRect(band);

            var corners = control.CornerRadius;
            return new RoundedRect(band, new CornerRadius(0, corners.TopRight, corners.BottomRight, 0));
        }

        private static void DrawLabel(TemplatedControl control, DrawingContext context, Rect band, string text)
        {
            var inset = ThemeResource.Get(control, LabelInsetKey, 0d);
            var label = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(control.FontFamily),
                ThemeResource.Get(control, LabelFontSizeKey, 0d), ThemeResource.Find<IBrush>(control, LabelBrushKey));
            context.DrawText(label, new Point(band.Left + inset, band.Bottom - inset - label.Height));
        }
    }
}
