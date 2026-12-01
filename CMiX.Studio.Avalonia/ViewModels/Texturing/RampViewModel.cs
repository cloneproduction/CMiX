// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;
using CoreRamp = CMiX.Core.Colors.Ramp;
using CoreRampStop = CMiX.Core.Colors.RampStop;
using UiRamp = CMiX.UI.Controls.ColorRamp.Ramp;
using UiRampStop = CMiX.UI.Controls.ColorRamp.RampStop;

namespace CMiX.Studio.Avalonia.ViewModels.Texturing
{
    // Keeps the ramp of the editor and the Core ramp value the same, in both directions.
    public sealed class RampViewModel : ObservableObject, IDisposable
    {
        private readonly GenericValue<CoreRamp> value;
        private bool loading;

        public RampViewModel(GenericValue<CoreRamp> value)
        {
            this.value = value;
            Editor = UiRamp.Default();
            LoadEditor();
            Editor.Changed += OnEditorChanged;
            value.PropertyChanged += OnValueChanged;
        }

        public UiRamp Editor { get; }

        public ICommand ResetCommand => value.ResetCommand;

        private void OnEditorChanged(object? sender, EventArgs e)
        {
            if (loading)
                return;

            // A selection of another stop changes no stop and writes nothing.
            if (value.Value != null && IsSameStops(value.Value))
                return;

            value.Value = new CoreRamp(Editor.Stops.Select(stop => new CoreRampStop(stop.Position, stop.Color)).ToList());
        }

        private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<CoreRamp>.Value))
                LoadEditor();
        }

        private void LoadEditor()
        {
            if (value.Value == null)
                return;

            loading = true;
            try
            {
                Editor.Load(value.Value.Stops.Select(stop => new UiRampStop(stop.Position, stop.Color)).ToList());
            }
            finally
            {
                loading = false;
            }
        }

        private bool IsSameStops(CoreRamp ramp)
        {
            if (ramp.Stops.Count != Editor.Stops.Count)
                return false;

            for (var i = 0; i < ramp.Stops.Count; i++)
            {
                if (ramp.Stops[i].Position != Editor.Stops[i].Position || ramp.Stops[i].Color != Editor.Stops[i].Color)
                    return false;
            }
            return true;
        }

        public void Dispose()
        {
            Editor.Changed -= OnEditorChanged;
            value.PropertyChanged -= OnValueChanged;
        }
    }
}
