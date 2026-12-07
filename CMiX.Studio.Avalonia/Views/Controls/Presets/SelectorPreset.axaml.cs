// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Modes;
using CMiX.UI.Popups.Input;

namespace CMiX.Studio.Avalonia.Views.Controls.Presets
{
    // Shows the preset of a filter. Its dropdown applies a preset, saves the filter as a user preset and removes a user preset. The DataContext is the filter.
    // The selection lives while the control is in the visual tree. The control is hidden when the filter type has no preset.
    public partial class SelectorPreset : UserControl
    {
        private const string SaveCaption = "Save preset";

        private PresetSelection? selection;

        // The text of the name box when its edit started. An edit that ends with this text saves nothing.
        private string editStartText = string.Empty;

        public SelectorPreset()
        {
            InitializeComponent();
            saveName.Text = SaveCaption;
            list.Picked += OnPicked;
            saveEntry.PointerReleased += OnSaveEntryReleased;
            saveEntry.AddHandler(PopupPressDrag.PickEvent, OnSaveEntryPicked);
            saveName.AddHandler(TextEdit.EndedEvent, OnSaveNameEnded);
            toggle.IsCheckedChanged += OnToggleCheckedChanged;
        }

        // For the tests.
        internal PresetSelection? Selection => selection;

        internal ToggleButtonPopup Toggle => toggle;

        internal ListGroupedSearch List => list;

        internal ContentControl SaveEntry => saveEntry;

        internal TextBoxEditable SaveName => saveName;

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
            list.TrailingContent = RemoveButtonOf;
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

        // Shows the selector, opens the dropdown and starts the edit of a new name, as the Save preset entry does.
        // The selector of a type with no preset shows until the dropdown closes.
        public void BeginSave()
        {
            if (selection == null)
                return;

            IsVisible = true;
            toggle.Open();
            // The edit starts after the layout of the dropdown: a size change of the dropdown ends an edit.
            Dispatcher.UIThread.Post(() => StartSaveEdit(), DispatcherPriority.Background);
        }

        // An open dropdown reads the presets again. A closed dropdown shows the selector only when the filter type has a preset.
        private void OnToggleCheckedChanged(object? sender, RoutedEventArgs e)
        {
            if (selection == null)
                return;

            if (toggle.IsChecked == true)
            {
                selection.Refresh();
                return;
            }

            IsVisible = selection.HasPresets;
        }

        // The filter list above the selector: the first ListCardModifier whose manager holds the filter.
        private PrefabManager? ManagerOf(IControl filter) =>
            this.GetVisualAncestors()
                .OfType<ListCardModifier>()
                .Select(cards => cards.DataContext as PrefabManager)
                .FirstOrDefault(manager => manager != null && manager.ManagerData.Items.Contains(filter));

        // The button at the end of the entry of a user preset: a click removes the preset. A factory preset gets no button.
        private Control? RemoveButtonOf(PickerItem item)
        {
            if (selection == null || item.Value is not Preset preset || !selection.CanRemove(preset))
                return null;

            return new ButtonIcon { IconKey = "Sub", Command = selection.RemovePresetCommand, CommandParameter = preset };
        }

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            if (selection != null && e.Item.Value is Preset preset)
                selection.ApplyPresetCommand.Execute(preset);
        }

        private void OnSaveEntryReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton == MouseButton.Left && StartSaveEdit())
                e.Handled = true;
        }

        private void OnSaveEntryPicked(object? sender, RoutedEventArgs e)
        {
            if (StartSaveEdit())
                e.Handled = true;
        }

        // The edit of a new name starts with an empty text. False when an edit runs already.
        private bool StartSaveEdit()
        {
            if (saveName.IsEditing)
                return false;

            saveName.Text = string.Empty;
            editStartText = string.Empty;
            saveName.IsEditing = true;
            return true;
        }

        // A commit writes the typed text to Text. A cancel keeps the text of the start.
        // A name that is not accepted keeps the edit open with the text, so the user can change it.
        private void OnSaveNameEnded(object? sender, RoutedEventArgs e)
        {
            var name = saveName.Text;
            if (selection == null || string.IsNullOrEmpty(name) || name == editStartText)
            {
                ShowSaveCaption();
                return;
            }

            if (!selection.IsNameAccepted(name))
            {
                editStartText = name;
                // TextEdit clears the focus after Ended, so the edit starts again after that.
                Dispatcher.UIThread.Post(RestartSaveEdit);
                return;
            }

            selection.SavePresetCommand.Execute(name);
            ShowSaveCaption();
            toggle.IsChecked = false;
        }

        private void RestartSaveEdit()
        {
            if (toggle.IsChecked != true)
            {
                ShowSaveCaption();
                return;
            }

            saveName.IsEditing = true;
        }

        private void ShowSaveCaption()
        {
            saveName.Text = SaveCaption;
            editStartText = string.Empty;
        }
    }
}
