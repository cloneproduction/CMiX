// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace CMiX.UI.VisualTree
{
    // Makes a control set on a property a logical child of its owner, so its bindings apply also in a tab that is not open.
    public static class LogicalPanelContent
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("AvaloniaProperty", "AVP1001")]
        public static StyledProperty<Control?> Register<TOwner>(string name) where TOwner : Control
        {
            var property = AvaloniaProperty.Register<TOwner, Control?>(name);
            Track<TOwner>(property);
            return property;
        }

        public static void Track<TOwner>(AvaloniaProperty property) where TOwner : Control
        {
            property.Changed.AddClassHandler<TOwner>((owner, e) =>
            {
                if (e.OldValue is ILogical oldChild && oldChild.LogicalParent == owner)
                    ((ISetLogicalParent)oldChild).SetParent(null);

                if (e.NewValue is ILogical newChild && newChild.LogicalParent == null)
                    ((ISetLogicalParent)newChild).SetParent(owner);
            });
        }
    }
}
