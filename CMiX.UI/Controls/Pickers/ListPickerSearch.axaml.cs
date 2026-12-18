// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.UI.Search;

namespace CMiX.UI.Controls.Pickers
{
    // An ListPicker under a search field. The entries are the items whose text holds the search text, in any case.
    // The filter reads item names when the text changes. PickerKeys holds Down, Up, Home, End, Enter and Escape.
    public partial class ListPickerSearch : ListPickerBase, IPickerEntries
    {
        private readonly PickerKeys _keys;
        private INotifyCollectionChanged? _watched;

        static ListPickerSearch()
        {
            ItemsSourceProperty.Changed.AddClassHandler<ListPickerSearch>((list, e) => list.WatchItems(e.NewValue as INotifyCollectionChanged));
            SearchTextProperty.Changed.AddClassHandler<ListPickerSearch>((list, _) => list.Filter());
            TextPathProperty.Changed.AddClassHandler<ListPickerSearch>((list, _) => list.Filter());
        }

        public ListPickerSearch()
        {
            _keys = new PickerKeys(this);
            InitializeComponent();
            PART_Search.KeyDown += _keys.OnKeyDown;

            // A click on an entry is a pick of the whole control.
            PART_List.Picked += (_, _) => RaisePicked();
        }

        public static readonly StyledProperty<string> SearchTextProperty =
            AvaloniaProperty.Register<ListPickerSearch, string>(nameof(SearchText), string.Empty);

        public string SearchText
        {
            get => GetValue(SearchTextProperty);
            set => SetValue(SearchTextProperty, value);
        }

        // The items that match the search text, in the order of the source.
        public ObservableCollection<object> Matches { get; } = new();

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // Each time the list appears it starts without a filter, with the cursor in the field.
            SearchText = string.Empty;
            if (_watched is not null)
                _watched.CollectionChanged += OnItemsChanged;

            Filter();
            PART_Search.FocusWhenShown();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            // The source list can outlive the control, so it must not keep the handler.
            if (_watched is not null)
                _watched.CollectionChanged -= OnItemsChanged;

            base.OnDetachedFromVisualTree(e);
        }

        // The control listens to the source only while it is attached.
        private void WatchItems(INotifyCollectionChanged? items)
        {
            if (_watched is not null)
                _watched.CollectionChanged -= OnItemsChanged;

            _watched = items;

            if (this.IsAttachedToVisualTree() && _watched is not null)
                _watched.CollectionChanged += OnItemsChanged;

            Filter();
        }

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Filter();

        private void Filter()
        {
            Matches.Clear();

            var any = false;
            if (ItemsSource is not null)
            {
                foreach (var item in ItemsSource)
                {
                    any = true;
                    if (IsMatch(item))
                        Matches.Add(item);
                }
            }

            // The field and the line exist after the XAML is loaded.
            if (PART_NoMatch is not null)
                PART_NoMatch.IsVisible = any && Matches.Count == 0;

            // A new filter starts on the first entry.
            _keys.Reset(0);
        }

        private bool IsMatch(object item) =>
            SearchRules.Matches(SearchText, TextOf(item));

        // The text at the path of the item, such as Name.Value.
        private string TextOf(object item)
        {
            if (string.IsNullOrEmpty(TextPath))
                return item.ToString() ?? string.Empty;

            object? value = item;
            foreach (var part in TextPath.Split('.'))
            {
                if (value is null)
                    break;
                value = value.GetType().GetProperty(part)?.GetValue(value);
            }
            return value?.ToString() ?? string.Empty;
        }

        // The index of the entry that Enter picks, in the entries that match. It is -1 when no entry matches.
        public int HighlightedIndex => HighlightedItem is null ? -1 : Matches.IndexOf(HighlightedItem);

        // The inner list holds the highlight, so the mouse and the keys move the same entry.
        private object? HighlightedItem => PART_List?.HighlightedItem;

        // The list scrolls to the entry.
        private void Highlight(int index)
        {
            if (PART_List is not null)
                PART_List.HighlightedItem = index < 0 || index >= Matches.Count ? null : Matches[index];
        }

        int IPickerEntries.Count => Matches.Count;

        int IPickerEntries.Highlighted => HighlightedIndex;

        bool IPickerEntries.Searching => !string.IsNullOrEmpty(SearchText);

        bool IPickerEntries.IsUsable(int index) => true;

        void IPickerEntries.Highlight(int index) => Highlight(index);

        void IPickerEntries.ClearSearch() => SearchText = string.Empty;

        bool IPickerEntries.TryActivate(int index)
        {
            if (index < 0 || ItemCommand is not { } command || !command.CanExecute(Matches[index]))
                return false;

            command.Execute(Matches[index]);
            RaisePicked();
            return true;
        }
    }
}
