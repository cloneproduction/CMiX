// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace CMiX.UI.Panels
{
    // A StackPanel whose controls take their positions in their order. A hidden control is not part of the stack.
    public class StackPanelPositioned : StackPanel, IPanelPositioned
    {
        static StackPanelPositioned()
        {
            IsVisibleProperty.Changed.AddClassHandler<Control>((child, _) => (child.GetVisualParent() as StackPanelPositioned)?.UpdateChildPositions());
        }

        public StackPanelPositioned()
        {
            // Avalonia panels have no OnVisualChildrenChanged; the children collection raises changes instead.
            Children.CollectionChanged += (s, e) => UpdateChildPositions();
        }

        void IPanelPositioned.UpdateChildPositions() => UpdateChildPositions();

        private void UpdateChildPositions()
        {
            var children = Children.OfType<Control>().ToList();
            if (Orientation == Orientation.Vertical)
                ChildPositions.AssignColumn(children);
            else
                ChildPositions.AssignRow(this, children);
        }
    }
}
