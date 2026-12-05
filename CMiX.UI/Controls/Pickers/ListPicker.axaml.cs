// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Data;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers
{
    // Entries to pick from, at most ComboBoxVisibleItems at once. The owner moves HighlightedItem.
    public partial class ListPicker : ListPickerBase
    {
        static ListPicker()
        {
            HighlightedItemProperty.Changed.AddClassHandler<ListPicker>((list, _) => list.ShowHighlight());
        }

        public ListPicker()
        {
            InitializeComponent();
            PART_Items.ItemTemplate = new FuncDataTemplate<object>((item, _) => ItemButton(item));
        }

        public static readonly StyledProperty<object?> HighlightedItemProperty =
            AvaloniaProperty.Register<ListPicker, object?>(nameof(HighlightedItem));

        public object? HighlightedItem
        {
            get => GetValue(HighlightedItemProperty);
            set => SetValue(HighlightedItemProperty, value);
        }

        private Button ItemButton(object item)
        {
            var entry = new Button { CommandParameter = item };

            if (ThemeResource.Find<ControlTheme>(this, "ButtonItem") is { } theme)
                entry.Theme = theme;

            entry.Bind(Button.CommandProperty, new Binding(nameof(ItemCommand)) { Source = this });
            entry.Classes.Set("highlighted", ReferenceEquals(item, HighlightedItem));

            // The click runs the command first. Picked follows after it, so a host that closes its popup does not cut the command.
            entry.Click += (_, _) => Dispatcher.UIThread.Post(RaisePicked);

            // Only a real move of the mouse counts. An entry that scrolls under a still pointer does not take the highlight.
            entry.PointerMoved += (_, _) => HighlightedItem = item;

            if (string.IsNullOrEmpty(IconPath))
            {
                if (string.IsNullOrEmpty(TextPath))
                    entry.Content = item.ToString();
                else
                    entry.Bind(ContentControl.ContentProperty, new Binding(TextPath) { Source = item });

                return entry;
            }

            // The icon, then the text. The icon has the size of the icons of the buttons.
            var icon = new AppIcon { VerticalAlignment = VerticalAlignment.Center };
            icon.Bind(AppIcon.IconKeyProperty, new Binding(IconPath) { Source = item });
            icon.Size = ThemeResource.Get(this, "IconSize", icon.Size);

            var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            if (string.IsNullOrEmpty(TextPath))
                text.Text = item.ToString();
            else
                text.Bind(TextBlock.TextProperty, new Binding(TextPath) { Source = item });

            entry.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = ThemeResource.Get(this, "SpacingMD", 8.0), Children = { icon, text } };
            return entry;
        }

        private void ShowHighlight()
        {
            Button? highlighted = null;

            foreach (var entry in PART_Items.GetVisualDescendants().OfType<Button>())
            {
                var isHighlighted = HighlightedItem != null && ReferenceEquals(entry.CommandParameter, HighlightedItem);
                entry.Classes.Set("highlighted", isHighlighted);
                if (isHighlighted)
                    highlighted = entry;
            }

            // The scroll moves after the layout, so an entry that was just made has its place.
            if (highlighted != null)
                Dispatcher.UIThread.Post(() => highlighted.BringIntoView(), DispatcherPriority.Loaded);
        }
    }
}
