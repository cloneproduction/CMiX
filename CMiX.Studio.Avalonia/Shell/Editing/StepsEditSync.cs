// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation.BaseControls;
using CMiX.UI.Controls.Steps;
using CommunityToolkit.Mvvm.Input;
using CoreStepPatternPreset = CMiX.Core.Modulation.Modulators.StepPatternPreset;
using StepPatternPreset = CMiX.UI.Controls.Steps.StepPatternPreset;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the values of the step editor and the Core pattern value the same, in both directions.
public sealed partial class StepsEditSync : EditSync<StepPattern, StepsEdit>
{
    public StepsEditSync(GenericValue<StepPattern> value)
        : base(value, new StepsEdit())
    {
        Start();
    }

    // The caption of the field of the active bar: the number of the bar, from 1.
    public string ActiveCaption => (Editor.ActiveIndex + 1).ToString(CultureInfo.InvariantCulture);

    // The value of the active bar. A new value changes only the active bar.
    public double ActiveValue
    {
        get => Editor.Values[Editor.ActiveIndex];
        set => Editor.SetValue(Editor.ActiveIndex, (float)value);
    }

    // Gives the active bar its value of the default pattern.
    [RelayCommand(CanExecute = nameof(CanResetActiveValue))]
    private void ResetActiveValue() => ActiveValue = DefaultValue!.Values[Editor.ActiveIndex];

    private bool CanResetActiveValue() => Editor.ActiveIndex < DefaultValue?.Values.Count;

    public static StepPattern PatternOf(IReadOnlyList<float> values) => new(values.ToArray());

    public static IReadOnlyList<StepPatternPreset> PresetsOf(IReadOnlyList<CoreStepPatternPreset> presets) =>
        presets.Select(preset => new StepPatternPreset(preset.Name, preset.Pattern.Values)).ToList();

    protected override StepPattern ValueOf(StepsEdit editor) => PatternOf(editor.Values);

    protected override void Load(StepsEdit editor, StepPattern value) => editor.Load(value.Values);

    internal override IReadOnlyList<int> Selection => [Editor.ActiveIndex];

    // The number of shown steps. The pattern always has the same number of values.
    internal override int PointCount => Editor.Count;

    protected override void Select(StepsEdit editor, IReadOnlyList<int> selection) => editor.Select(selection[0]);

    protected override void ShowActive()
    {
        OnPropertyChanged(nameof(ActiveCaption));
        OnPropertyChanged(nameof(ActiveValue));
    }
}
