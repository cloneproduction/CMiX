// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Toggles;

namespace CMiX.Studio.Avalonia.Views.Controls.Presets
{
    // Shows the preset of a filter and applies a preset from its dropdown. The DataContext is the filter.
    // The selection lives while the control is in the visual tree. The control is hidden when the filter type has no preset.
    public partial class SelectorPreset : UserControl
    {
        private PresetSelection? selection;

        public SelectorPreset()
        {
            InitializeComponent();
            list.Picked += OnPicked;
        }

        // For the tests.
        internal PresetSelection? Selection => selection;

        internal ToggleButtonPopup Toggle => toggle;

        internal ListGroupedSearch List => list;

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            Rebuild();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Rebuild();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Release();
        }

        private void Rebuild()
        {
            Release();
            if (VisualRoot == null || DataContext is not IControl filter)
                return;

            var context = WindowContext.Of(this);
            var manager = ManagerOf(filter);
            if (context == null || manager == null)
                return;

            selection = new PresetSelection(filter, manager, context.FactoryPresets, context.PresetFiles);
            toggle.DataContext = selection;
            IsVisible = selection.HasPresets;
        }

        private void Release()
        {
            IsVisible = false;
            toggle.DataContext = null;
            selection?.Dispose();
            selection = null;
        }

        // The filter list above the selector: the first ListCardModifier whose manager holds the filter.
        private PrefabManager? ManagerOf(IControl filter) =>
            this.GetVisualAncestors()
                .OfType<ListCardModifier>()
                .Select(cards => cards.DataContext as PrefabManager)
                .FirstOrDefault(manager => manager != null && manager.ManagerData.Items.Contains(filter));

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            if (selection != null && e.Item.Value is Preset preset)
                selection.ApplyPresetCommand.Execute(preset);
        }
    }
}
