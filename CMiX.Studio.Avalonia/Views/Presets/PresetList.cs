// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.Views.Presets
{
    // The list that holds the shader of a SelectorPreset. A list view sets it, and the controls inside it inherit it.
    public static class PresetList
    {
        public static readonly AttachedProperty<PrefabManager?> ManagerProperty =
            AvaloniaProperty.RegisterAttached<Control, PrefabManager?>("Manager", typeof(PresetList), inherits: true);

        public static void SetManager(Control host, PrefabManager? value) => host.SetValue(ManagerProperty, value);
        public static PrefabManager? GetManager(Control host) => host.GetValue(ManagerProperty);
    }
}
