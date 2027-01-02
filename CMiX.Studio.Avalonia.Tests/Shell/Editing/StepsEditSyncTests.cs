// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using StepsEdit = CMiX.UI.Controls.Steps.StepsEdit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Editing;

public class StepsEditSyncTests
{
    private static GenericValue<StepPattern> CreateActivePattern(IServiceProvider provider)
    {
        var value = provider.GetRequiredService<GenericValue<StepPattern>>();
        value.Value = PatternOf(0.5f);
        value.SetDefaults();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return value;
    }

    private static StepPattern PatternOf(float each) => new(Enumerable.Repeat(each, StepPattern.ValueCount).ToArray());

    private static StepPattern PresetNamed(string name) => StepPatternPresets.All.Single(preset => preset.Name == name).Pattern;

    [AvaloniaFact]
    public void Create_FromAValue_ShowsItsValuesInTheEditor()
    {
        var value = CreateActivePattern(TestServiceProviderFactory.Create());
        value.Value = PresetNamed("Ramp up");

        using var sync = new StepsEditSync(value);

        Assert.Equal(PresetNamed("Ramp up").Values, sync.Editor.Values);
    }

    [AvaloniaFact]
    public void SetValue_InTheEditor_WritesOneValue()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActivePattern(provider);
        using var sync = new StepsEditSync(value);

        sync.Editor.SetValue(2, 0.75f);

        Assert.Equal(0.75f, value.Value.Values[2]);
        Assert.Equal(0.5f, value.Value.Values[3]);
        Assert.Equal(1, provider.GetRequiredService<UndoManager>().StepCount);
    }

    [AvaloniaFact]
    public void ResetActiveValue_AfterTwoEdits_BringsBackOnlyTheActiveBar()
    {
        var value = CreateActivePattern(TestServiceProviderFactory.Create());
        using var sync = new StepsEditSync(value);
        sync.Editor.SetValue(2, 0.75f);
        sync.Editor.SetValue(3, 0.75f);
        sync.Editor.Select(2);

        sync.ResetActiveValueCommand.Execute(null);

        Assert.Equal(0.5f, value.Value.Values[2]);
        Assert.Equal(0.75f, value.Value.Values[3]);
    }

    [AvaloniaFact]
    public void Value_SetFromOutside_LoadsTheEditor()
    {
        var value = CreateActivePattern(TestServiceProviderFactory.Create());
        using var sync = new StepsEditSync(value);

        value.Value = PresetNamed("Triangle");

        Assert.Equal(PresetNamed("Triangle").Values, sync.Editor.Values);
    }

    [AvaloniaFact]
    public void Drag_OfOneBar_IsOneUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActivePattern(provider);
        using var sync = new StepsEditSync(value);

        using (sync.BeginDrag())
        {
            sync.Editor.SetValue(0, 0.6f);
            sync.Editor.SetValue(0, 0.7f);
            sync.Editor.SetValue(0, 0.8f);
        }

        Assert.Equal(0.8f, value.Value.Values[0]);
        Assert.Equal(1, undoManager.StepCount);
    }

    [AvaloniaFact]
    public void Paint_OfFourBars_IsOneUndoStepAndUndoPutsTheFourBack()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActivePattern(provider);
        using var sync = new StepsEditSync(value);

        using (sync.BeginDrag())
        {
            for (var index = 0; index < 4; index++)
                sync.Editor.SetValue(index, 0.1f * (index + 1));
        }

        Assert.Equal(1, undoManager.StepCount);
        undoManager.Undo();

        Assert.Equal(PatternOf(0.5f), value.Value);
        Assert.Equal(PatternOf(0.5f).Values, sync.Editor.Values);
    }

    [AvaloniaFact]
    public void Apply_OfAValueFromThePeer_LoadsTheEditorAndWritesNothingBack()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActivePattern(provider);
        using var sync = new StepsEditSync(value);
        var outOfRange = PatternOf(1.5f);

        provider.GetRequiredService<ISyncTarget>().Apply(new MessageValueChanged(value.ID, new GenericValueModel<StepPattern>(outOfRange)));

        Assert.Same(outOfRange, value.Value);
        Assert.Equal(PatternOf(1f).Values, sync.Editor.Values);
        Assert.False(provider.GetRequiredService<UndoManager>().CanUndo);
    }

    [AvaloniaFact]
    public void SetCount_AndASelect_WritesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActivePattern(provider);
        using var sync = new StepsEditSync(value);
        var before = value.Value;

        sync.Editor.SetCount(4);
        sync.Editor.Select(2);

        Assert.Same(before, value.Value);
        Assert.False(provider.GetRequiredService<UndoManager>().CanUndo);
    }

    [AvaloniaFact]
    public void Dispose_ThenAnEdit_WritesNothing()
    {
        var value = CreateActivePattern(TestServiceProviderFactory.Create());
        var sync = new StepsEditSync(value);
        var before = value.Value;

        sync.Dispose();
        sync.Editor.SetValue(0, 0.9f);

        Assert.Same(before, value.Value);
    }

    [Fact]
    public void ValueCount_OfTheEditorAndOfTheCorePattern_AreEqual()
    {
        Assert.True(StepsEdit.ValueCount == StepPattern.ValueCount,
            $"{nameof(StepsEdit)}.ValueCount is {StepsEdit.ValueCount}, {nameof(StepPattern)}.ValueCount is {StepPattern.ValueCount}.");
    }

    [AvaloniaFact]
    public void SetValue_OnAPatternOfDifferentValues_KeepsEveryOtherValue()
    {
        var value = CreateActivePattern(TestServiceProviderFactory.Create());
        using var sync = new StepsEditSync(value);
        var rising = Enumerable.Range(0, StepPattern.ValueCount).Select(index => (float)index / StepPattern.ValueCount).ToArray();
        value.Value = new StepPattern(rising);

        sync.Editor.SetValue(0, 1f);

        Assert.Equal(rising.Skip(1).Prepend(1f), value.Value.Values);
    }

    [Fact]
    public void PresetsOf_TheCorePresets_GivesTheFivePresetsInOrder()
    {
        var presets = StepsEditSync.PresetsOf(StepPatternPresets.All);

        Assert.Equal(["Ramp up", "Ramp down", "Triangle", "Alternate", "Flat"], presets.Select(preset => preset.Name));
        Assert.Equal(StepPatternPresets.All.Select(preset => preset.Pattern.Values), presets.Select(preset => preset.Values));
    }
}
