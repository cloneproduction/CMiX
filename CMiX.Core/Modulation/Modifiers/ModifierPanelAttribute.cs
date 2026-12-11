// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class ModifierPanelAttribute : Attribute
    {
        public Type PanelOwner { get; }
        public ModifierPanelAttribute(Type panelOwner) => PanelOwner = panelOwner;
    }
}
