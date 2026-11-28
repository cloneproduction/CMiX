// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Controls.Parts
{
    // Binds a property of a control to the live CornerRadiusAll. The resource is read again when the control attaches.
    internal static class CornerRadiusToken
    {
        private const string Key = "CornerRadiusAll";

        public static void Follow(Control owner, StyledProperty<CornerRadius> target) =>
            owner.Bind(target, owner.GetResourceObservable(Key));
    }
}
