// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Modulation;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    public partial class ButtonModulatorAssign : UserControlModulatable
    {
        static ButtonModulatorAssign()
        {
            ModulatorManagerProperty.Changed.AddClassHandler<ButtonModulatorAssign>((c, e) => c.Menu.Watch(c.ModulatorManager));
        }

        // A click opens the menu that assigns a modulator.
        public static readonly IReadOnlyList<KeyHint> Hints = new[] { new KeyHint("Click", "assign") };

        public ButtonModulatorAssign()
        {
            InitializeComponent();
            ((MenuFlyout)assignButton.Flyout!).Opening += (s, e) => Menu.Rebuild();
            KeyHintSource.SetHints(this, Hints);
        }

        // The entries of the menu. The menu binds them.
        public ModulatorAssignEntries Menu { get; } = new();

        protected override void OnDataContextChanged(System.EventArgs e)
        {
            base.OnDataContextChanged(e);
            Menu.ShowFor(DataContext as IModulatorBindable);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Menu.Watch(ModulatorManager);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Menu.Unwatch();
        }
    }
}
