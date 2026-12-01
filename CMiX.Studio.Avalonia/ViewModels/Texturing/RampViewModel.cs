// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;
using CoreRamp = CMiX.Core.Colors.Ramp;
using CoreRampStop = CMiX.Core.Colors.RampStop;
using UiRamp = CMiX.UI.Controls.ColorRamp.Ramp;
using UiRampStop = CMiX.UI.Controls.ColorRamp.RampStop;

namespace CMiX.Studio.Avalonia.ViewModels.Texturing
{
    // Keeps the ramp of the editor and the Core ramp value the same, in both directions.
    // An edit that gives equal stops writes nothing: the value drops an equal ramp, and the editor drops equal stops.
    public sealed class RampViewModel : ObservableObject, IDraggable, IDisposable
    {
        private readonly GenericValue<CoreRamp> value;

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

        // A drag of a handle is one undo step and one send, as a drag of a number.
        public IValueDrag BeginDrag() => value.BeginDrag();

        private void OnEditorChanged(object? sender, EventArgs e) =>
            value.Value = new CoreRamp(Editor.Stops.Select(stop => new CoreRampStop(stop.Position, stop.Color)).ToList());

        private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<CoreRamp>.Value))
                LoadEditor();
        }

        private void LoadEditor()
        {
            if (value.Value != null)
                Editor.Load(value.Value.Stops.Select(stop => new UiRampStop(stop.Position, stop.Color)).ToList());
        }

        public void Dispose()
        {
            Editor.Changed -= OnEditorChanged;
            value.PropertyChanged -= OnValueChanged;
        }
    }
}
