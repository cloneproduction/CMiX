// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups;

namespace CMiX.Studio.Avalonia.Views
{
    // Opens the Add panel at the right of the Add row of a menu, after the pointer rests on the row for the delay.
    internal sealed class AddPanelHover : IDisposable
    {
        private readonly AddPanel _panel;
        private readonly Control _item;
        private readonly TimeSpan _delay;
        private readonly Action _due;
        private DispatcherTimer? _timer;

        public AddPanelHover(AddPanel panel, Control item, TimeSpan delay, Action due)
        {
            _panel = panel;
            _item = item;
            _delay = delay;
            _due = due;
        }

        public void Schedule()
        {
            if (_timer == null)
            {
                _timer = new DispatcherTimer { Interval = _delay };
                _timer.Tick += OnTick;
            }

            _timer.Stop();
            _timer.Start();
        }

        public void Stop() => _timer?.Stop();

        // The panel keeps away from the card of the menu, not from the row, because the row is inside the padding of the card.
        public void Open(IReadOnlyList<TreeAddGroup> groups)
        {
            Stop();
            _panel.Open(_item, PopupSide.Right, groups, null, CardEdgeRect(_item), _item.FindAncestorOfType<PopupFrame>());
        }

        public void Close()
        {
            Stop();
            _panel.Close();
        }

        public void Dispose()
        {
            if (_timer == null)
                return;

            _timer.Stop();
            _timer.Tick -= OnTick;
            _timer = null;
        }

        private void OnTick(object? sender, EventArgs e)
        {
            Stop();
            _due();
        }

        // The rectangle of the row, made wider up to the right edge of the visible card of the menu.
        private static Rect CardEdgeRect(Control row)
        {
            var rect = PopupAnchoring.RectOf(row);
            if (row.FindAncestorOfType<PopupFrame>() is not { } frame || TopLevel.GetTopLevel(row) is not { } top
                || frame.TranslatePoint(new Point(frame.Bounds.Width, 0), top) is not { } corner)
                return rect;

            var edge = corner.X - PopupFrame.ShadowMargin.Right;
            return new Rect(rect.X, rect.Y, Math.Max(rect.Width, edge - rect.X), rect.Height);
        }
    }
}
