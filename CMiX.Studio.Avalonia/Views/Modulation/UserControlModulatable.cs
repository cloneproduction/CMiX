// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Prefabs.Managers;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    public abstract class UserControlModulatable : UserControlCaptioned
    {
        public static readonly AttachedProperty<PrefabManager> ModulatorManagerProperty =
            AvaloniaProperty.RegisterAttached<UserControlModulatable, Control, PrefabManager>(nameof(ModulatorManager), inherits: true);

        public static PrefabManager GetModulatorManager(Control control) => control.GetValue(ModulatorManagerProperty);

        public static void SetModulatorManager(Control control, PrefabManager value) => control.SetValue(ModulatorManagerProperty, value);

        public PrefabManager ModulatorManager
        {
            get => GetValue(ModulatorManagerProperty);
            set => SetValue(ModulatorManagerProperty, value);
        }
    }
}
