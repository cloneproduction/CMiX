// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // Opens the Add panel beside the Add row of a menu, after the pointer rests on the row for the delay.
    internal sealed class PanelAddHover : IDisposable
    {
        private readonly PanelAdd _panel;
        private readonly Control _item;
        private readonly TimeSpan _delay;
        private readonly Action _due;
        private DispatcherTimer? _timer;

        public PanelAddHover(PanelAdd panel, Control item, TimeSpan delay, Action due)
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

        // The panel goes beside the card of the menu, not beside the row, because the row is inside the padding of the card.
        public void Open(IReadOnlyList<TreeAddGroup> groups)
        {
            var anchor = PopupAnchor.Row(_item, PopupAnchoring.CardAround(_item) ?? _item);
            _panel.Open(PopupPlace.BesideRow, anchor, groups, new PanelAddOptions(null) { ShowsTip = true, PassThrough = _item.FindAncestorOfType<PopupFrame>() });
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
    }
}
