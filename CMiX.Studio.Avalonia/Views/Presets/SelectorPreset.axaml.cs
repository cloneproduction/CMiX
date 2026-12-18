// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Wheel;

namespace CMiX.Studio.Avalonia.Views.Presets
{
    // Shows the preset of a shader. Its dropdown applies a preset, saves the shader as a user preset and removes a user preset. The DataContext is the shader.
    // The shader preset lives while the control is in the visual tree. The control is hidden until it has a shader preset.
    // The list of the shader comes from PresetList.Manager.
    public partial class SelectorPreset : UserControl
    {
        private ShaderPreset? shaderPreset;

        public SelectorPreset()
        {
            InitializeComponent();
            list.TrailingContent = RemoveButtonOf;
            list.Picked += OnPicked;
            addPreset.Click += OnAddPresetClick;
            newName.KeyDown += OnNewNameKeyDown;
            toggle.IsCheckedChanged += OnToggleCheckedChanged;
            toggle.PointerWheelChanged += OnWheel;
        }

        // For the tests.
        internal ShaderPreset? ShaderPreset => shaderPreset;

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

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == PresetList.ManagerProperty)
                Rebuild();
        }

        private void Rebuild()
        {
            Release();
            if (VisualRoot is null || DataContext is not TextureShaderBase item)
                return;

            var context = WindowContext.Of(this);
            var manager = ManagerOf(item);
            if (context is null || manager is null)
                return;

            shaderPreset = new ShaderPreset(item, manager, context.Presets);
            toggle.DataContext = shaderPreset;
            IsVisible = true;
        }

        private void Release()
        {
            IsVisible = false;
            toggle.DataContext = null;
            shaderPreset?.Dispose();
            shaderPreset = null;
        }

        // Opens the dropdown, puts the focus in the name field and selects its text.
        public void BeginSave()
        {
            if (shaderPreset is null)
                return;

            toggle.Open();
            // The list takes the focus when it opens, so the field takes it after that.
            Dispatcher.UIThread.Post(FocusNewName, DispatcherPriority.Background);
        }

        // An open dropdown compares the shader with its preset again and puts the default name into the name field.
        private void OnToggleCheckedChanged(object? sender, RoutedEventArgs e)
        {
            if (shaderPreset is null || toggle.IsChecked != true)
                return;

            shaderPreset.Refresh();
            shaderPreset.ResetNewPresetName();
        }

        // The list above the selector, when it holds the shader.
        private PrefabManager? ManagerOf(IControl item)
        {
            var manager = PresetList.GetManager(this);
            if (manager is null || !manager.ManagerData.Items.Contains(item))
                return null;

            return manager;
        }

        // The button at the end of the entry of a user preset: a click removes the preset. A factory preset gets no button.
        private Control? RemoveButtonOf(PickerItem item)
        {
            if (shaderPreset is null || item.Value is not Preset preset || !shaderPreset.CanRemove(preset))
                return null;

            return new ButtonIcon { IconKey = "Sub", Command = shaderPreset.RemovePresetCommand, CommandParameter = preset };
        }

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            if (shaderPreset is not null && e.Item.Value is Preset preset)
                shaderPreset.ApplyPreset(preset);
        }

        // Ctrl and the wheel over the closed box apply the preset before or after. A plain wheel goes on to the panel around.
        private void OnWheel(object? sender, PointerWheelEventArgs e)
        {
            if (shaderPreset is null || toggle.IsChecked == true || !WheelStepRules.IsStepFor(toggle, e))
                return;

            shaderPreset.StepPreset(e.Delta.Y);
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

        // A saved preset closes the list. A refused name keeps the list open and selects the text of the field.
        private void Save()
        {
            if (shaderPreset is null)
                return;

            if (shaderPreset.TrySavePreset(newName.Text ?? string.Empty))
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
