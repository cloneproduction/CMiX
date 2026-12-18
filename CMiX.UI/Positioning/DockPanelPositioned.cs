// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CMiX.UI.Positioning
{
    // A horizontal DockPanel. The controls take their positions in the order that they show on screen:
    // left side, then the control that fills, then the right side. A Popup and a hidden control are not part of the row.
    public class DockPanelPositioned : DockPanel, IPanelPositioned
    {
        public DockPanelPositioned()
        {
            // Avalonia panels have no OnVisualChildrenChanged; the children collection raises changes instead.
            Children.CollectionChanged += (s, e) => UpdateChildPositions();
        }

        void IPanelPositioned.UpdateChildPositions() => UpdateChildPositions();

        private void UpdateChildPositions() =>
            ChildPositions.AssignRow(this, ScreenOrder());

        // The last control waits in candidate: it fills when LastChildFill is set, else it docks like the others.
        private List<Control> ScreenOrder()
        {
            var left = new List<Control>();
            var right = new List<Control>();
            Control? candidate = null;
            foreach (var child in Children)
            {
                if (child is Popup)
                    continue;
                if (candidate is not null)
                    AddToSide(candidate, left, right);
                candidate = child;
            }

            if (candidate is not null)
            {
                if (LastChildFill)
                    left.Add(candidate);
                else
                    AddToSide(candidate, left, right);
            }

            left.AddRange(right);
            return left;
        }

        // A right control goes before the right controls already found: the first one is at the far right.
        private static void AddToSide(Control child, List<Control> left, List<Control> right)
        {
            if (GetDock(child) == Dock.Right)
                right.Insert(0, child);
            else
                left.Add(child);
        }
    }
}
