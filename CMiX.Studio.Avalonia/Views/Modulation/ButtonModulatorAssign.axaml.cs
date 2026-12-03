// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.Core.Modulation;
using CMiX.UI.Popups;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    public partial class ButtonModulatorAssign : UserControlModulatable
    {
        // One collection for the whole life of the menu: a new ItemsSource would not refresh the open menu.
        private readonly ObservableCollection<ModulatorOutputChoice> _choices = new();
        private INotifyCollectionChanged _observedItems;

        static ButtonModulatorAssign()
        {
            ModulatorManagerProperty.Changed.AddClassHandler<ButtonModulatorAssign>((c, e) => c.OnModulatorManagerChanged());
        }

        // The point of the press that opens the menu, in the coordinates of the window. It is null without a press.
        private Point? _pressedAt;

        public ButtonModulatorAssign()
        {
            InitializeComponent();
            Flyout.ItemsSource = _choices;
            Flyout.Opening += (s, e) => OnOpening();
            assignButton.AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            assignButton.AddHandler(PointerReleasedEvent, (s, e) => _pressedAt = null, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        private MenuFlyout Flyout => (MenuFlyout)assignButton.Flyout!;

        private void OnPressed(object? sender, PointerPressedEventArgs e) =>
            _pressedAt = CursorPoint.OfPointer(e.GetPosition(assignButton), assignButton);

        // The menu opens under the cursor on the dot, with the assigned row under the pointer (see MenuAnchor.IsCurrent).
        // A key gives no press, so the menu opens on the middle of the dot.
        private void OnOpening()
        {
            RebuildChoices();
            var point = _pressedAt ?? CursorPoint.OfFocus(assignButton, assignButton);
            PopupAnchoring.Use(Flyout, PopupPlace.UnderCursor, PopupAnchor.Point(point, null, assignButton));
        }

        private void OnModulatorManagerChanged()
        {
            WatchItems();
            RebuildChoices();
        }

        private void WatchItems()
        {
            UnwatchItems();
            _observedItems = ModulatorManager?.ManagerData?.Items;
            if (_observedItems != null)
                _observedItems.CollectionChanged += OnItemsCollectionChanged;
        }

        private void UnwatchItems()
        {
            if (_observedItems != null)
                _observedItems.CollectionChanged -= OnItemsCollectionChanged;
            _observedItems = null;
        }

        private void OnItemsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => RebuildChoices();

        protected override void OnDataContextChanged(System.EventArgs e)
        {
            base.OnDataContextChanged(e);
            RebuildChoices();
        }

        // The menu rows are built again each time the menu opens, so the assigned row is current.
        private void RebuildChoices()
        {
            _choices.Clear();

            var items = ModulatorManager?.ManagerData?.Items;
            if (items == null)
                return;

            foreach (var choice in ModulatorOutputChoice.ForBindable(items, DataContext as IModulatorBindable))
                _choices.Add(choice);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            OnModulatorManagerChanged();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            UnwatchItems();
        }
    }
}
