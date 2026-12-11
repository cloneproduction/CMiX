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
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Wheel;

namespace CMiX.Studio.Avalonia.Views.Presets
{
    // Shows the preset of a filter. Its dropdown applies a preset, saves the filter as a user preset and removes a user preset. The DataContext is the filter.
    // The filter preset lives while the control is in the visual tree. The control is hidden when the filter type has no preset.
    public partial class SelectorPreset : UserControl
    {
        private FilterPreset? filterPreset;

        public SelectorPreset()
        {
            InitializeComponent();
            list.Picked += OnPicked;
            addPreset.Click += OnAddPresetClick;
            newName.KeyDown += OnNewNameKeyDown;
            newName.GotFocus += OnNewNameGotFocus;
            toggle.IsCheckedChanged += OnToggleCheckedChanged;
            toggle.PointerWheelChanged += OnWheel;
        }

        // For the tests.
        internal FilterPreset? FilterPreset => filterPreset;

        internal ToggleButtonPopup Toggle => toggle;

        internal ListGroupedSearch List => list;

        internal TextBox NewName => newName;

        internal ButtonIcon AddPreset => addPreset;

        internal TextBlock NameWarningLine => nameWarningLine;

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
            if (VisualRoot == null || DataContext is not TextureFilterBase filter)
                return;

            var context = WindowContext.Of(this);
            var manager = ManagerOf(filter);
            if (context == null || manager == null)
                return;

            filterPreset = new FilterPreset(filter, manager, context.FactoryPresets, context.PresetFiles);
            list.TrailingContent = RemoveButtonOf;
            toggle.DataContext = filterPreset;
            IsVisible = filterPreset.HasPresets;
        }

        private void Release()
        {
            IsVisible = false;
            toggle.DataContext = null;
            filterPreset?.Dispose();
            filterPreset = null;
        }

        // Shows the selector, opens the dropdown, puts the focus in the name field and selects its text.
        // The selector of a type with no preset shows until the dropdown closes.
        public void BeginSave()
        {
            if (filterPreset == null)
                return;

            IsVisible = true;
            toggle.Open();
            // The list takes the focus when it opens, so the field takes it after that.
            Dispatcher.UIThread.Post(FocusNewName, DispatcherPriority.Background);
        }

        // An open dropdown reads the presets again and puts the default name into the name field. A closed dropdown shows the selector only when the filter type has a preset.
        private void OnToggleCheckedChanged(object? sender, RoutedEventArgs e)
        {
            if (filterPreset == null)
                return;

            if (toggle.IsChecked == true)
            {
                filterPreset.Refresh();
                filterPreset.ResetNewPresetName();
                return;
            }

            IsVisible = filterPreset.HasPresets;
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
            if (filterPreset == null || item.Value is not Preset preset || !filterPreset.CanRemove(preset))
                return null;

            return new ButtonIcon { IconKey = "Sub", Command = filterPreset.RemovePresetCommand, CommandParameter = preset };
        }

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            if (filterPreset != null && e.Item.Value is Preset preset)
                filterPreset.ApplyPresetCommand.Execute(preset);
        }

        // Ctrl and the wheel over the closed box apply the preset before or after. A plain wheel goes on to the panel around.
        private void OnWheel(object? sender, PointerWheelEventArgs e)
        {
            if (filterPreset == null || toggle.IsChecked == true || !WheelStepRules.IsStepFor(toggle, e))
                return;

            filterPreset.StepPreset(e.Delta.Y);
            e.Handled = true;
        }

        private void OnAddPresetClick(object? sender, RoutedEventArgs e) => Save();

        // Enter in the name field saves the preset.
        private void OnNewNameKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            Save();
            e.Handled = true;
        }

        // A focus in the name field selects its text, so the first key replaces it.
        // A press places the caret after the focus, so the text is selected again after the press.
        private void OnNewNameGotFocus(object? sender, GotFocusEventArgs e)
        {
            newName.SelectAll();
            if (e.NavigationMethod == NavigationMethod.Pointer)
                Dispatcher.UIThread.Post(newName.SelectAll);
        }

        // A saved preset closes the list. A refused name keeps the list open and selects the text of the field.
        private void Save()
        {
            if (filterPreset == null)
                return;

            if (filterPreset.TrySavePreset(newName.Text ?? string.Empty))
            {
                toggle.IsChecked = false;
                return;
            }

            FocusNewName();
        }

        private void FocusNewName()
        {
            newName.Focus();
            newName.SelectAll();
        }
    }
}
