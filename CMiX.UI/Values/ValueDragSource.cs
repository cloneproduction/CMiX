// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Values
{
    // Gives the value that an editor drags to the handler of the application. Without a handler no drag opens.
    public static class ValueDragSource
    {
        public static Func<object?, IValueDrag?>? BeginDragHandler { get; set; }

        public static IValueDrag? BeginDrag(object? value) => BeginDragHandler?.Invoke(value);
    }
}
