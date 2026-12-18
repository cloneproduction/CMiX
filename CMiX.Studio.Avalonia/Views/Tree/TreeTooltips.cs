// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Tree
{
    // The tooltip service of Avalonia does not open the tooltips of the entries in the running app,
    // so the tree switches it off for its entries and does the same work here.
    internal sealed class TreeTooltips
    {
        internal const double WakeDistance = 4;

        private readonly DispatcherTimer timer = new();
        private readonly Control entries;
        private Control? hovered;
        private Control? open;
        private TopLevel? keySource;

        private Point? lastPoint;

        private Point? keyPoint;

        private bool isMuted;

        public TreeTooltips(Control entries)
        {
            this.entries = entries;
            ToolTip.SetServiceEnabled(entries, false);
            entries.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            entries.AddHandler(InputElement.PointerPressedEvent, (_, _) => Hover(null), RoutingStrategies.Tunnel, handledEventsToo: true);
            entries.PointerExited += (_, _) => Hover(null);
            entries.AttachedToVisualTree += (_, _) => ListenToKeys(TopLevel.GetTopLevel(entries));
            entries.DetachedFromVisualTree += (_, _) => ListenToKeys(null);
            ListenToKeys(TopLevel.GetTopLevel(entries));
            timer.Tick += (_, _) => Show();
        }

        // For the tests.
        internal Control? Hovered => hovered;

        internal Control? Open => open;

        internal bool IsMuted => isMuted;

        // Also the keys that a key binding or the tree handles close the tooltip.
        private void ListenToKeys(TopLevel? topLevel)
        {
            if (ReferenceEquals(topLevel, keySource))
                return;

            keySource?.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            keySource = topLevel;
            keySource?.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        private void OnKeyDown(object? sender, KeyEventArgs e) => Mute();

        internal void Mute()
        {
            Hover(null);
            isMuted = true;
            keyPoint = lastPoint;
        }

        private void OnMoved(object? sender, PointerEventArgs e)
        {
            var point = e.GetPosition(entries);
            lastPoint = point;
            if (isMuted)
            {
                if (keyPoint is not { } from)
                {
                    keyPoint = point;
                    return;
                }

                var delta = point - from;
                if (delta.X * delta.X + delta.Y * delta.Y <= WakeDistance * WakeDistance)
                    return;

                isMuted = false;
                keyPoint = null;
            }

            Hover(HostOf(e.Source as Visual));
        }

        internal static Control? HostOf(Visual? visual)
        {
            for (var current = visual; current is not null; current = current.GetVisualParent())
                if (current is Control control && ToolTip.GetTip(control) is not null && (control.IsEffectivelyEnabled || ToolTip.GetShowOnDisabled(control)))
                    return control;

            return null;
        }

        internal void Hover(Control? host)
        {
            if (ReferenceEquals(host, hovered))
                return;

            timer.Stop();
            Close();
            hovered = host;
            if (host is null)
                return;

            var delay = ToolTip.GetShowDelay(host);
            if (delay <= 0)
            {
                Show();
                return;
            }

            timer.Interval = TimeSpan.FromMilliseconds(delay);
            timer.Start();
        }

        internal void Show()
        {
            timer.Stop();
            if (hovered is not { } host || !host.IsAttachedToVisualTree())
                return;

            ToolTip.SetIsOpen(host, true);
            open = host;
        }

        private void Close()
        {
            if (open is null)
                return;

            ToolTip.SetIsOpen(open, false);
            open = null;
        }
    }
}
