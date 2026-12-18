// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation.Modulators;
using CMiX.UI.Controls.Steps;
using CommunityToolkit.Mvvm.ComponentModel;
using CoreStepPatternPreset = CMiX.Core.Modulation.Modulators.StepPatternPreset;
using StepPatternPreset = CMiX.UI.Controls.Steps.StepPatternPreset;

namespace CMiX.Studio.Avalonia.Editing
{
    // Keeps the values of the step editor and the Core pattern value the same, in both directions.
    // The edit writes only a pattern that differs from the value. A load writes nothing back.
    public sealed class StepsEditSync : ObservableObject, IDraggable, IDisposable
    {
        private readonly GenericValue<StepPattern> value;
        private bool loading;

        public StepsEditSync(GenericValue<StepPattern> value)
        {
            this.value = value;
            Editor = new StepsEdit();
            LoadEditor();
            Editor.Changed += OnEditorChanged;
            value.PropertyChanged += OnValueChanged;
        }

        public StepsEdit Editor { get; }

        public ICommand ResetCommand => value.ResetCommand;

        // A drag of a bar or a paint of many bars is one undo step and one send: the whole pattern is one value.
        public IValueDrag BeginDrag() => value.BeginDrag();

        // The caption of the field of the active bar: the number of the bar, from 1.
        public string ActiveCaption => (Editor.ActiveIndex + 1).ToString(CultureInfo.InvariantCulture);

        // The value of the active bar. A new value changes only the active bar.
        public double ActiveValue
        {
            get => Editor.Values[Editor.ActiveIndex];
            set => Editor.SetValue(Editor.ActiveIndex, (float)value);
        }

        public static StepPattern PatternOf(IReadOnlyList<float> values) => new(values.ToArray());

        public static IReadOnlyList<StepPatternPreset> PresetsOf(IReadOnlyList<CoreStepPatternPreset> presets) =>
            presets.Select(preset => new StepPatternPreset(preset.Name, preset.Pattern.Values)).ToList();

        private void OnEditorChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(ActiveCaption));
            OnPropertyChanged(nameof(ActiveValue));
            if (loading)
                return;

            WriteValue();
        }

        private void WriteValue()
        {
            var pattern = PatternOf(Editor.Values);
            if (pattern.Equals(value.Value))
                return;

            value.Value = pattern;
        }

        private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<StepPattern>.Value))
                LoadEditor();
        }

        // The edit clamps and pads the values, so a load must not write its own result back as a new value.
        private void LoadEditor()
        {
            if (value.Value == null)
                return;

            loading = true;
            try
            {
                Editor.Load(value.Value.Values);
            }
            finally
            {
                loading = false;
            }
        }

        public void Dispose()
        {
            Editor.Changed -= OnEditorChanged;
            value.PropertyChanged -= OnValueChanged;
        }
    }
}
