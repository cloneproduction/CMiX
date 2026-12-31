// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace CMiX.UI.VisualTree;

// Makes a control set on a property a logical child of its owner, so its bindings apply also in a tab that is not open, and it leaves the window with its owner.
public static class LogicalPanelContent
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("AvaloniaProperty", "AVP1001")]
    public static StyledProperty<Control?> Register<TOwner>(string name, Func<TOwner, IAvaloniaList<ILogical>> childrenOf)
        where TOwner : Control
    {
        var property = AvaloniaProperty.Register<TOwner, Control?>(name);
        Track(property, childrenOf);
        return property;
    }

    public static void Track<TOwner>(AvaloniaProperty property, Func<TOwner, IAvaloniaList<ILogical>> childrenOf)
        where TOwner : Control
    {
        property.Changed.AddClassHandler<TOwner>((owner, e) =>
        {
            if (e.OldValue is ILogical oldChild && oldChild.LogicalParent == owner)
                childrenOf(owner).Remove(oldChild);

            if (e.NewValue is ILogical newChild && newChild.LogicalParent is null)
                childrenOf(owner).Add(newChild);
        });
    }
}
