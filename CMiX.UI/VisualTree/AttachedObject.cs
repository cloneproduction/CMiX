// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;

namespace CMiX.UI.VisualTree;

// The one object of a window or a control, kept on an attached property.
public static class AttachedObject
{
    // Gives the object of the owner. The first call makes it.
    public static T GetOrMake<TOwner, T>(this TOwner owner, AttachedProperty<T?> property, Func<TOwner, T> make)
        where TOwner : AvaloniaObject
        where T : class
    {
        if (owner.GetValue(property) is { } known)
            return known;

        var made = make(owner);
        owner.SetValue(property, made);
        return made;
    }
}
