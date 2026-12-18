// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    public partial class SelectorPrefab : ListPrefab
    {
        public SelectorPrefab()
        {
            InitializeComponent();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not PrefabManager selector)
                return;
            var newItem = (sender as SelectingItemsControl)?.SelectedItem as IControl;
            if (newItem == null || ReferenceEquals(newItem, selector.SelectedItem))
                return;
            Dispatcher.UIThread.Post(() =>
            {
                selector.SelectedItem = newItem;
                // The manager can refuse the item. The box then shows the real selection again.
                if (!ReferenceEquals(selector.SelectedItem, newItem) && sender is SelectingItemsControl box)
                    box.SelectedItem = selector.SelectedItem;
            });
        }
    }
}
