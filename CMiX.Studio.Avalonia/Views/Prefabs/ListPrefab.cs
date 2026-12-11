// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    // The properties of a list of prefabs that every such list has: the items and the content of its Add panel.
    public class ListPrefab : UserControl
    {
        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<ListPrefab>(nameof(AddContent));
        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
            AvaloniaProperty.Register<ListPrefab, IEnumerable>(nameof(ItemsSource));
        public IEnumerable ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }
    }
}
