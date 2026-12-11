// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    // The hide toggle of a list, on a group entry of the tree and on a list section. It sets Manager.Hidden: the engine draws nothing of the list.
    public partial class ToggleButtonListHide : UserControl
    {
        public static readonly StyledProperty<PrefabManager?> ManagerProperty =
            AvaloniaProperty.Register<ToggleButtonListHide, PrefabManager?>(nameof(Manager));

        public PrefabManager? Manager
        {
            get => GetValue(ManagerProperty);
            set => SetValue(ManagerProperty, value);
        }

        public ToggleButtonListHide()
        {
            InitializeComponent();
        }
    }
}
