// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;

namespace CMiX.UI.Panels
{
    // A horizontal DockPanel. The controls take their positions in the order that they show on screen:
    // left side, then the control that fills, then the right side. A Popup and a hidden control are not part of the row.
    public class DockPanelPositioned : DockPanel
    {
        static DockPanelPositioned()
        {
            IsVisibleProperty.Changed.AddClassHandler<Control>((child, _) => (child.GetVisualParent() as DockPanelPositioned)?.UpdateChildPositions());
        }

        public DockPanelPositioned()
        {
            // Avalonia panels have no OnVisualChildrenChanged; the children collection raises changes instead.
            Children.CollectionChanged += (s, e) => UpdateChildPositions();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == PositionedControl.PositionProperty)
                UpdateChildPositions();
        }

        private void UpdateChildPositions() =>
            ChildPositions.AssignRow(ScreenOrder(), PositionedControl.GetPosition(this));

        private List<Control> ScreenOrder()
        {
            var row = Children.OfType<Control>().Where(child => child is not Popup).ToList();
            var filler = LastChildFill ? row.LastOrDefault() : null;
            var docked = row.Where(child => child != filler).ToList();

            var left = docked.Where(child => GetDock(child) != Dock.Right);
            var right = docked.Where(child => GetDock(child) == Dock.Right).Reverse();

            return left.Concat(filler is null ? [] : [filler]).Concat(right).ToList();
        }
    }
}
