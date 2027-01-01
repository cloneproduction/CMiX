// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.UI.Controls.Steps;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// Edits one step pattern with an EditorSteps, and under it the direction, the value of the active bar, the count and Bipolar.
// The sync of the pattern lives while the control is in the visual tree.
public partial class EditorStepsValue : UserControl
{
    private readonly EditSyncLifetime<StepPattern, StepsEdit, StepsEditSync> editSyncLifetime;
    private GenericValue<int>? watchedCount;

    public EditorStepsValue()
    {
        editSyncLifetime = new(this, ValueProperty, CreateSync, Show, Hide);
        InitializeComponent();
        dragValueCount.Minimum = StepsEdit.MinimumCount;
        dragValueCount.Maximum = StepsEdit.ValueCount;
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

    // The number of shown steps. The editor follows its value. Set it before Value: the editor of the pattern before never gets the count of the next one.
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

    public static readonly StyledProperty<GenericValue<bool>?> BipolarProperty =
        AvaloniaProperty.Register<EditorStepsValue, GenericValue<bool>?>(nameof(Bipolar));
    public GenericValue<bool>? Bipolar
    {
        get => GetValue(BipolarProperty);
        set => SetValue(BipolarProperty, value);
    }

    public static readonly StyledProperty<double> PlayheadProperty =
        EditorSteps.PlayheadProperty.AddOwner<EditorStepsValue>();
    public double Playhead
    {
        get => GetValue(PlayheadProperty);
        set => SetValue(PlayheadProperty, value);
    }

    public static readonly StyledProperty<bool> IsPlayheadDimmedProperty =
        EditorSteps.IsPlayheadDimmedProperty.AddOwner<EditorStepsValue>();
    public bool IsPlayheadDimmed
    {
        get => GetValue(IsPlayheadDimmedProperty);
        set => SetValue(IsPlayheadDimmedProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CountProperty)
            WatchCount();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        WatchCount();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        UnwatchCount();
    }

    // The editor has its count before it gets the selection of its pattern back.
    private StepsEditSync CreateSync(GenericValue<StepPattern> value)
    {
        var sync = new StepsEditSync(value);
        if (Count is not null)
            sync.Editor.SetCount(Count.Value);
        return sync;
    }

    private void Show(StepsEditSync sync)
    {
        editor.DataContext = sync;
        panelStep.DataContext = sync;
    }

    private void Hide(StepsEditSync sync)
    {
        editor.DataContext = null;
        panelStep.DataContext = null;
    }

    private void WatchCount()
    {
        UnwatchCount();
        if (VisualRoot is null)
            return;

        watchedCount = Count;
        if (watchedCount is not null)
            watchedCount.PropertyChanged += Count_PropertyChanged;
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
        var sync = editSyncLifetime.Sync;
        var count = Count;
        if (sync is null || count is null)
            return;

        sync.Editor.SetCount(count.Value);
    }
}
