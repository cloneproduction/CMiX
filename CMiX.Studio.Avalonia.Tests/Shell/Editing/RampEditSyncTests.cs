// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Core.Colors;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Editing;

public class RampEditSyncTests
{
    private static GenericValue<Ramp> CreateActiveRamp(IServiceProvider provider)
    {
        var value = provider.GetRequiredService<GenericValue<Ramp>>();
        value.Value = Ramp.Default();
        value.SetDefaults();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return value;
    }

    private static float[] Positions(Ramp ramp) => ramp.Stops.Select(stop => stop.Position).ToArray();

    private static float[] EditorPositions(RampEditSync ramp) => ramp.Editor.Stops.Select(stop => stop.Position).ToArray();

    [AvaloniaFact]
    public void Create_FromAValue_ShowsItsStopsInTheEditor()
    {
        var value = CreateActiveRamp(TestServiceProviderFactory.Create());
        value.Value = new Ramp([new RampStop(0f, "#FF000000"), new RampStop(0.3f, "#FFFF0000"), new RampStop(1f, "#FFFFFFFF")]);

        using var ramp = new RampEditSync(value);

        Assert.Equal([0f, 0.3f, 1f], EditorPositions(ramp));
        Assert.Equal("#FFFF0000", ramp.Editor.Stops[1].Color);
    }

    [AvaloniaFact]
    public void Add_InTheEditor_WritesANewRampWithThreeStops()
    {
        var value = CreateActiveRamp(TestServiceProviderFactory.Create());
        using var ramp = new RampEditSync(value);

        ramp.Editor.Add(0.5f);

        Assert.Equal([0f, 0.5f, 1f], Positions(value.Value));
        Assert.Equal(ramp.Editor.Stops[1].Color, value.Value.Stops[1].Color);
    }

    [AvaloniaFact]
    public void Select_InTheEditor_WritesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActiveRamp(provider);
        using var ramp = new RampEditSync(value);
        var before = value.Value;

        ramp.Editor.Select(0);

        Assert.Same(before, value.Value);
        Assert.False(provider.GetRequiredService<UndoManager>().CanUndo);
    }

    [AvaloniaFact]
    public void Write_OfTheValueFromOutside_RebuildsTheEditor()
    {
        var value = CreateActiveRamp(TestServiceProviderFactory.Create());
        using var ramp = new RampEditSync(value);
        var written = new Ramp([new RampStop(0f, "#FFFF0000"), new RampStop(0.75f, "#FF00FF00"), new RampStop(1f, "#FF0000FF")]);

        value.Value = written;

        Assert.Equal([0f, 0.75f, 1f], EditorPositions(ramp));
        Assert.Equal("#FF00FF00", ramp.Editor.Stops[1].Color);
        Assert.Same(written, value.Value);
    }

    [AvaloniaFact]
    public void Undo_OfOneEdit_GivesTheOldRampBackInBoth()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActiveRamp(provider);
        using var ramp = new RampEditSync(value);

        ramp.Editor.Add(0.5f);
        Assert.Equal(1, undoManager.StepCount);
        undoManager.Undo();

        Assert.Equal(Ramp.Default().Stops, value.Value.Stops);
        Assert.Equal([0f, 1f], EditorPositions(ramp));
    }

    [AvaloniaFact]
    public void Reset_AfterAnEdit_GivesTheDefaultInBoth()
    {
        var value = CreateActiveRamp(TestServiceProviderFactory.Create());
        using var ramp = new RampEditSync(value);
        ramp.Editor.Add(0.5f);

        ramp.ResetCommand.Execute(null);

        Assert.Equal(Ramp.Default().Stops, value.Value.Stops);
        Assert.Equal([0f, 1f], EditorPositions(ramp));
    }

    [AvaloniaFact]
    public void Value_SetToAnEqualRampAfterAnEdit_KeepsTheActiveStopAndWritesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActiveRamp(provider);
        using var ramp = new RampEditSync(value);
        ramp.Editor.Select(0);
        ramp.Editor.SetColor("#FFFF0000");
        var edited = value.Value;

        value.Value = new Ramp(edited.Stops.ToList());

        Assert.Equal("#FFFF0000", edited.Stops[0].Color);
        Assert.Equal(0, ramp.Editor.ActiveIndex);
        Assert.Same(edited, value.Value);
        Assert.Equal(1, provider.GetRequiredService<UndoManager>().StepCount);
    }

    [AvaloniaFact]
    public void Dispose_ThenTwoChangesOfTheValue_LoadsNothing()
    {
        var value = CreateActiveRamp(TestServiceProviderFactory.Create());
        var ramp = new RampEditSync(value);

        ramp.Dispose();

        value.Value = new Ramp([new RampStop(0f, "#FFFF0000"), new RampStop(0.75f, "#FF00FF00"), new RampStop(1f, "#FF0000FF")]);
        Assert.Equal([0f, 1f], EditorPositions(ramp));
        value.Value = new Ramp([new RampStop(0.25f, "#FFFF0000"), new RampStop(1f, "#FF0000FF")]);
        Assert.Equal([0f, 1f], EditorPositions(ramp));
    }

    [AvaloniaFact]
    public void Dispose_ThenTwoEdits_WritesNothing()
    {
        var value = CreateActiveRamp(TestServiceProviderFactory.Create());
        var ramp = new RampEditSync(value);
        var before = value.Value;

        ramp.Dispose();

        ramp.Editor.Add(0.5f);
        Assert.Same(before, value.Value);
        ramp.Editor.Add(0.75f);
        Assert.Same(before, value.Value);
    }
}
