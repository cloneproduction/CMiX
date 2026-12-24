// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation.BaseControls;
using CMiX.UI.Controls.Steps;
using CoreStepPatternPreset = CMiX.Core.Modulation.Modulators.StepPatternPreset;
using StepPatternPreset = CMiX.UI.Controls.Steps.StepPatternPreset;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the values of the step editor and the Core pattern value the same, in both directions.
// A load writes nothing back.
public sealed class StepsEditSync : EditSync<StepPattern, StepsEdit>
{
    private bool loading;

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

    public static StepPattern PatternOf(IReadOnlyList<float> values) => new(values.ToArray());

    public static IReadOnlyList<StepPatternPreset> PresetsOf(IReadOnlyList<CoreStepPatternPreset> presets) =>
        presets.Select(preset => new StepPatternPreset(preset.Name, preset.Pattern.Values)).ToList();

    protected override StepPattern ValueOf(StepsEdit editor) => PatternOf(editor.Values);

    // The edit clamps and pads the values, so a load must not write its own result back as a new value.
    protected override void Load(StepsEdit editor, StepPattern value)
    {
        loading = true;
        try
        {
            editor.Load(value.Values);
        }
        finally
        {
            loading = false;
        }
    }

    protected override bool CanWrite() => !loading;

    protected override void ShowActive()
    {
        OnPropertyChanged(nameof(ActiveCaption));
        OnPropertyChanged(nameof(ActiveValue));
    }
}
