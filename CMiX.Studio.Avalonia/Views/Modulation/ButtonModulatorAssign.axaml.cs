// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Modulation;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    public partial class ButtonModulatorAssign : UserControlModulatable
    {
        static ButtonModulatorAssign()
        {
            ModulatorManagerProperty.Changed.AddClassHandler<ButtonModulatorAssign>((c, e) => c.Rows.Watch(c.ModulatorManager));
        }

        public ButtonModulatorAssign()
        {
            InitializeComponent();
            ((MenuFlyout)assignButton.Flyout!).Opening += (s, e) => Rows.Rebuild();
        }

        // The rows of the menu. The menu binds them.
        public ModulatorAssignRows Rows { get; } = new();

        protected override void OnDataContextChanged(System.EventArgs e)
        {
            base.OnDataContextChanged(e);
            Rows.ShowFor(DataContext as IModulatorBindable);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Rows.Watch(ModulatorManager);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Rows.Unwatch();
        }
    }
}
