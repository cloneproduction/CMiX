// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // Opens the Add panel beside the Add entry of a menu, after the pointer rests on the entry for the delay.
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

        // Wires the Add entry of a built menu to the Add panel. The pointer resting on the entry, a click and the Right key open the panel.
        // The panel is a child of the menu in PopupClose: a pick in the panel closes the menu too, and the pointer on the panel is near
        // the menu. The pointer on another entry closes only the panel. The menu looks after the panel only while it is open, because
        // one panel serves many menus.
        public static void WireTo(ContextMenu menu, MenuItem addItem, MenuItemAddPanel addPanel)
        {
            PanelAddHover? hover = null;
            hover = new PanelAddHover(addPanel.Panel, addItem, PopupSubmenu.OpenDelay, () => hover!.OpenBesideMenu(menu, addPanel));
            addItem.Click += (_, _) => hover.OpenBesideMenu(menu, addPanel);
            addItem.PointerEntered += (_, _) => hover.Schedule();
            addItem.PointerExited += (_, _) =>
            {
                if (!addPanel.Panel.IsOpen)
                    hover.Stop();
            };
            addItem.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Right)
                {
                    hover.OpenBesideMenu(menu, addPanel);
                    e.Handled = true;
                }
            };

            foreach (var item in menu.ItemsSource?.OfType<MenuItem>() ?? Enumerable.Empty<MenuItem>())
            {
                if (!ReferenceEquals(item, addItem))
                    item.PointerEntered += (_, _) => hover.Close();
            }

            // The Add entry can open under the pointer (see MenuAnchor), and then no enter comes.
            menu.Opened += (_, _) =>
            {
                if (MenuAnchor.GetIsAnchor(addItem))
                    hover.Schedule();
            };
            menu.Closed += (_, _) =>
            {
                hover.Close();
                hover.Dispose();
            };
        }

        public void Schedule()
        {
            if (_timer is null)
            {
                _timer = new DispatcherTimer { Interval = _delay };
                _timer.Tick += OnTick;
            }

            _timer.Stop();
            _timer.Start();
        }

        public void Stop() => _timer?.Stop();

        // The panel goes beside the card of the menu, not beside the entry, because the entry is inside the padding of the card.
        public void Open(IReadOnlyList<TreeAddGroup> groups)
        {
            var anchor = PopupAnchor.Entry(_item, PopupAnchoring.CardAround(_item) ?? _item);
            _panel.Open(PopupPlace.BesideEntry, anchor, groups, new PanelAddOptions(null) { ShowsTip = true, PassThrough = _item.FindAncestorOfType<PopupFrame>() });
        }

        // Opens the panel beside the menu, with its search field on the Add entry.
        private void OpenBesideMenu(ContextMenu menu, MenuItemAddPanel addPanel)
        {
            Stop();
            if (!menu.IsOpen || _panel.IsOpen)
                return;

            var groups = addPanel.Groups();
            if (groups.Count == 0)
                return;

            Open(groups);
        }

        public void Close()
        {
            Stop();
            _panel.Close();
        }

        public void Dispose()
        {
            if (_timer is null)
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
