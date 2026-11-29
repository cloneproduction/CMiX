// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.Specialized;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Number;
using CMiX.UI.Menus;

namespace CMiX.UI.Controls.Parts
{
    // The shared parts of a captioned control that picks one item with an inner SelectingItemsControl.
    public abstract class SelectorCaptioned : UserControlCaptioned, IValueText
    {
        private SelectingItemsControl? _inner;

        // The subclass calls this once in its constructor, after InitializeComponent.
        protected void Follow(SelectingItemsControl? inner)
        {
            _inner = inner;
            ContextMenuGuard.Install(this, sideContent: () => new[] { TrailingContent });
            ValueMenu.Follow(this, ResetCommandProperty);

            if (_inner != null)
            {
                _inner.AddHandler(PointerPressedEvent, BlockOtherThanLeftPress, RoutingStrategies.Tunnel);
                _inner.PropertyChanged += OnInnerPropertyChanged;
                _inner.SelectionChanged += OnInnerSelectionChanged;
            }
        }

        // A press that is not a left press opens the Reset menu and does not select or press the inner control.
        private void BlockOtherThanLeftPress(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                e.Handled = true;
        }

        // Copy and Paste work for items that are an enum, a string or a number. Other items have no text that names them.
        private static bool HasText(object? item) => item is System.Enum or string || item?.GetType().IsPrimitive == true;

        private object? ItemWithText(string? text) =>
            string.IsNullOrWhiteSpace(text) || ItemsSource == null
                ? null
                : ItemsSource.Cast<object?>().FirstOrDefault(item => HasText(item) && string.Equals(item!.ToString(), text.Trim(), System.StringComparison.OrdinalIgnoreCase));

        bool IValueText.CanCopyValueText() => HasText(SelectedItem);

        string IValueText.CopyValueText() => SelectedItem?.ToString() ?? string.Empty;

        bool IValueText.CanPasteValueText(string? text) => ItemWithText(text) != null;

        void IValueText.PasteValueText(string? text)
        {
            var item = ItemWithText(text);
            if (item != null)
                SelectedItem = item;
        }

        // ItemsSource and SelectedItem bind independently through ElementName, with no ordering
        // guarantee. If ItemsSource is empty (or momentarily empty - see below) when SelectedItem
        // is set, the inner control cannot find the item and clears its own selection. The XAML
        // binding on the inner control is one-way (wrapper -> inner only, see OnInnerSelectionChanged
        // below for why), so that spurious clear cannot echo back into the bound view model on its
        // own - but nothing re-tries the selection once the item is findable again either, so that
        // is done explicitly here.
        private INotifyCollectionChanged? _observedItemsSource;

        static SelectorCaptioned()
        {
            ItemsSourceProperty.Changed.AddClassHandler<SelectorCaptioned>((selector, e) => selector.OnItemsSourceChanged(e));
        }

        // A bound ObservableCollection whose contents mutate in place (Clear then re-Add, as
        // OutputMappingManager.RebuildEnabledItems does when a slot's IsEnabled toggles) never
        // raises this property's own Changed event - the ItemsSource reference itself never
        // changes, only its contents do, transiently emptying the list along the way. Track the
        // collection's own change notifications too so the selection gets reasserted once it
        // settles, not just when a whole new ItemsSource is assigned.
        private void OnItemsSourceChanged(AvaloniaPropertyChangedEventArgs e) => ResubscribeItemsSource();

        // Detaching and reattaching the control (a side effect of unrelated sibling UI changes)
        // does not raise the ItemsSource property's own Changed event either, so the reattach
        // path below also needs this, reading the current ItemsSource value directly.
        private void ResubscribeItemsSource()
        {
            if (_observedItemsSource != null)
                _observedItemsSource.CollectionChanged -= OnItemsCollectionChanged;

            _observedItemsSource = ItemsSource as INotifyCollectionChanged;
            if (_observedItemsSource != null)
                _observedItemsSource.CollectionChanged += OnItemsCollectionChanged;

            ReassertSelection();
        }

        private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => ReassertSelection();

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ResubscribeItemsSource();
        }

        // The subscription above is otherwise never released: a project-lifetime collection like
        // OutputMappingManager.EnabledItems outlives any one view that binds to it (the panel gets
        // torn down and recreated on every tab switch), so without this the collection keeps this
        // discarded control's handler alive for the rest of the session.
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (_observedItemsSource != null)
            {
                _observedItemsSource.CollectionChanged -= OnItemsCollectionChanged;
                _observedItemsSource = null;
            }
        }

        private void ReassertSelection()
        {
            var selected = SelectedItem;
            if (selected == null || _inner == null) return;
            // A pending selection has the item but no index: it must be set again.
            if (_inner.SelectedIndex >= 0 && Equals(_inner.SelectedItem, selected))
                return;
            _inner.SelectedItem = null;
            _inner.SelectedItem = selected;
        }

        // The inner control's SelectedItem binding is intentionally one-way. A plain TwoWay
        // binding echoes every internal reset - including the spurious "item not found in an
        // as-yet-empty ItemsSource" clear described above - straight back up into the bound view
        // model, silently wiping out the real selection. Only a genuine pick (AddedItems non-empty)
        // should propagate outward, so that path is handled explicitly here instead.
        private void OnInnerSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count > 0)
                SelectedItem = e.AddedItems[0];
        }

        // The inner control gets its items through a binding. It can get them after the selection
        // was set on it, and then it shows nothing. So the selection is set again when its items change.
        private void OnInnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ItemsControl.ItemsSourceProperty)
                ReassertSelection();
        }

        public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
            AvaloniaProperty.Register<SelectorCaptioned, IEnumerable>(nameof(ItemsSource));
        public IEnumerable ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        // Optional; when unset the inner control falls back to its default item rendering
        // (ToString()), which is fine for enum items but does not react to a bound property
        // changing after the item is rendered. Set this when items carry an editable display
        // value (e.g. a Name) so the dropdown stays live.
        public static readonly StyledProperty<IDataTemplate> ItemTemplateProperty =
            AvaloniaProperty.Register<SelectorCaptioned, IDataTemplate>(nameof(ItemTemplate));
        public IDataTemplate ItemTemplate
        {
            get => GetValue(ItemTemplateProperty);
            set => SetValue(ItemTemplateProperty, value);
        }

        public static readonly StyledProperty<object?> SelectedItemProperty =
            AvaloniaProperty.Register<SelectorCaptioned, object?>(nameof(SelectedItem), null, defaultBindingMode: BindingMode.TwoWay);
        public object? SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<SelectorCaptioned, ICommand?>(nameof(ResetCommand));
        public ICommand? ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        // Reserves space on the right for a control like ButtonModulatorAssign, so a ComboBox
        // with a trailing button lines up with a plain one - see DragValue.TrailingContent for
        // the same mechanism on the other value editors.
        public static readonly StyledProperty<object> TrailingContentProperty =
            AvaloniaProperty.Register<SelectorCaptioned, object>(nameof(TrailingContent));
        public object TrailingContent
        {
            get => GetValue(TrailingContentProperty);
            set => SetValue(TrailingContentProperty, value);
        }
    }
}
