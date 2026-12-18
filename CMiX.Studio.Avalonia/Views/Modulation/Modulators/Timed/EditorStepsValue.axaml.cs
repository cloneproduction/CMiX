// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Editing;
using CMiX.UI.Controls.Steps;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // Edits one step pattern with an EditorSteps, and under it the direction, the value of the active bar and the count.
    // The sync of the pattern lives while the control is in the visual tree.
    public partial class EditorStepsValue : UserControl
    {
        private StepsEditSync? stepsEditSync;
        private GenericValue<int>? watchedCount;

        public EditorStepsValue()
        {
            InitializeComponent();
            editor.DataContext = null;
            panelStep.DataContext = null;
            editor.Presets = StepsEditSync.PresetsOf(StepPatternPresets.All);
        }

        public static readonly StyledProperty<GenericValue<StepPattern>?> ValueProperty =
            AvaloniaProperty.Register<EditorStepsValue, GenericValue<StepPattern>?>(nameof(Value));
        public GenericValue<StepPattern>? Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        // The number of shown steps. The editor follows it.
        public static readonly StyledProperty<GenericValue<int>?> CountProperty =
            AvaloniaProperty.Register<EditorStepsValue, GenericValue<int>?>(nameof(Count));
        public GenericValue<int>? Count
        {
            get => GetValue(CountProperty);
            set => SetValue(CountProperty, value);
        }

        public static readonly StyledProperty<GenericValue<StepDirection>?> DirectionProperty =
            AvaloniaProperty.Register<EditorStepsValue, GenericValue<StepDirection>?>(nameof(Direction));
        public GenericValue<StepDirection>? Direction
        {
            get => GetValue(DirectionProperty);
            set => SetValue(DirectionProperty, value);
        }

        public static readonly StyledProperty<bool> IsBipolarProperty =
            EditorSteps.IsBipolarProperty.AddOwner<EditorStepsValue>();
        public bool IsBipolar
        {
            get => GetValue(IsBipolarProperty);
            set => SetValue(IsBipolarProperty, value);
        }

        public static readonly StyledProperty<double> PlayheadProperty =
            EditorSteps.PlayheadProperty.AddOwner<EditorStepsValue>();
        public double Playhead
        {
            get => GetValue(PlayheadProperty);
            set => SetValue(PlayheadProperty, value);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ValueProperty)
            {
                Rebuild();
                return;
            }

            if (change.Property == CountProperty)
                WatchCount();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Rebuild();
            WatchCount();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Release();
            UnwatchCount();
        }

        private void Rebuild()
        {
            Release();
            var value = Value;
            if (VisualRoot is null || value is null)
                return;

            stepsEditSync = new StepsEditSync(value);
            ApplyCount();
            editor.DataContext = stepsEditSync;
            panelStep.DataContext = stepsEditSync;
        }

        private void Release()
        {
            editor.DataContext = null;
            panelStep.DataContext = null;
            stepsEditSync?.Dispose();
            stepsEditSync = null;
        }

        private void WatchCount()
        {
            UnwatchCount();
            if (VisualRoot is null)
                return;

            watchedCount = Count;
            if (watchedCount is not null)
                watchedCount.PropertyChanged += Count_PropertyChanged;
            ApplyCount();
        }

        private void UnwatchCount()
        {
            if (watchedCount is not null)
                watchedCount.PropertyChanged -= Count_PropertyChanged;
            watchedCount = null;
        }

        private void Count_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<int>.Value))
                ApplyCount();
        }

        private void ApplyCount()
        {
            var count = Count;
            if (stepsEditSync is null || count is null)
                return;

            stepsEditSync.Editor.SetCount(count.Value);
        }
    }
}
