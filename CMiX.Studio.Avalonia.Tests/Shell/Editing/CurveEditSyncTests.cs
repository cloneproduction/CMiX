// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CoreCurve = CMiX.Core.Curves.Curve;
using CoreCurvePoint = CMiX.Core.Curves.CurvePoint;
using CoreCurvePointShape = CMiX.Core.Curves.CurvePointShape;
using EditCurvePointShape = CMiX.UI.Controls.Curves.CurvePointShape;

namespace CMiX.Studio.Avalonia.Tests.Shell.Editing;

public class CurveEditSyncTests
{
    private static GenericValue<CoreCurve> CreateActiveCurve(IServiceProvider provider)
    {
        var value = provider.GetRequiredService<GenericValue<CoreCurve>>();
        value.Value = CoreCurve.Identity();
        value.SetDefaults();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return value;
    }

    private static float[] Xs(CoreCurve curve) => curve.Points.Select(point => point.X).ToArray();

    private static float[] EditorXs(CurveEditSync sync) => sync.Editor.Points.Select(point => point.X).ToArray();

    private static CoreCurve WithMiddlePoint() => new(
    [
        new CoreCurvePoint(0f, 0f, CoreCurvePointShape.Smooth, 0f),
        new CoreCurvePoint(0.5f, 0.25f, CoreCurvePointShape.Hold, 0f),
        new CoreCurvePoint(1f, 1f, CoreCurvePointShape.Smooth, 0f),
    ]);

    [AvaloniaFact]
    public void Create_FromAValue_ShowsItsPointsInTheEditor()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        value.Value = WithMiddlePoint();

        using var sync = new CurveEditSync(value);

        Assert.Equal([0f, 0.5f, 1f], EditorXs(sync));
        Assert.Equal(EditCurvePointShape.Hold, sync.Editor.Points[1].Shape);
    }

    [AvaloniaFact]
    public void Add_InTheEditor_WritesOneValue()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActiveCurve(provider);
        using var sync = new CurveEditSync(value);

        sync.Editor.Add(0.5f, 0.25f);

        Assert.Equal([0f, 0.5f, 1f], Xs(value.Value));
        Assert.Equal(1, provider.GetRequiredService<UndoManager>().StepCount);
    }

    [AvaloniaFact]
    public void Load_OfAnEqualCurve_WritesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActiveCurve(provider);
        using var sync = new CurveEditSync(value);
        var before = value.Value;

        sync.Editor.Load(CurveEditSync.PointsOf(CoreCurve.Identity()));

        Assert.Same(before, value.Value);
        Assert.False(provider.GetRequiredService<UndoManager>().CanUndo);
    }

    [AvaloniaFact]
    public void Select_InTheEditor_WritesNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var value = CreateActiveCurve(provider);
        using var sync = new CurveEditSync(value);
        var before = value.Value;

        sync.Editor.Select(0);

        Assert.Same(before, value.Value);
        Assert.False(provider.GetRequiredService<UndoManager>().CanUndo);
    }

    [AvaloniaFact]
    public void SetShape_OfASelectedPoint_KeepsTheSelection()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        value.Value = WithMiddlePoint();
        using var sync = new CurveEditSync(value);
        sync.Editor.Select(1);

        sync.Editor.SetShape(EditCurvePointShape.Corner);

        Assert.Equal(CoreCurvePointShape.Corner, value.Value.Points[1].Shape);
        Assert.Equal([1], sync.Editor.Selection);
    }

    [AvaloniaFact]
    public void Undo_OfOneEdit_LoadsTheOldCurveInTheEditor()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActiveCurve(provider);
        using var sync = new CurveEditSync(value);

        sync.Editor.Add(0.5f, 0.25f);
        undoManager.Undo();

        Assert.Equal(CoreCurve.Identity(), value.Value);
        Assert.Equal([0f, 1f], EditorXs(sync));
    }

    [AvaloniaFact]
    public void Reset_AfterAnEdit_GivesTheDefaultInBoth()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        using var sync = new CurveEditSync(value);
        sync.Editor.Add(0.5f, 0.25f);

        sync.ResetCommand.Execute(null);

        Assert.Equal(CoreCurve.Identity(), value.Value);
        Assert.Equal([0f, 1f], EditorXs(sync));
    }

    [AvaloniaFact]
    public void Value_WithUnequalEndsInALoopingEditor_LinksTheEndsInBoth()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        value.Value = CoreCurve.Flat(0.5f);
        using var sync = new CurveEditSync(value);
        sync.Editor.IsLooping = true;

        value.Value = WithMiddlePoint();

        var linked = new CoreCurve(
        [
            new CoreCurvePoint(0f, 0f, CoreCurvePointShape.Smooth, 0f),
            new CoreCurvePoint(0.5f, 0.25f, CoreCurvePointShape.Hold, 0f),
            new CoreCurvePoint(1f, 0f, CoreCurvePointShape.Smooth, 0f),
        ]);
        Assert.Equal(linked, CurveEditSync.CurveOf(sync.Editor.Points));
        Assert.Equal(linked, value.Value);
    }

    [AvaloniaFact]
    public void Dispose_ThenAnEdit_WritesNothing()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        var sync = new CurveEditSync(value);
        var before = value.Value;

        sync.Dispose();
        sync.Editor.Add(0.5f, 0.25f);

        Assert.Same(before, value.Value);
    }

    [Fact]
    public void PointsOf_EachShape_KeepsTheShapeOfTheSameName()
    {
        Assert.Equal(Enum.GetNames<CoreCurvePointShape>(), Enum.GetNames<EditCurvePointShape>());
        foreach (var shape in Enum.GetValues<CoreCurvePointShape>())
        {
            var curve = new CoreCurve([new CoreCurvePoint(0f, 0f, shape, 0.5f), new CoreCurvePoint(1f, 1f, shape, 0f)]);

            var points = CurveEditSync.PointsOf(curve);

            Assert.Equal(shape.ToString(), points[0].Shape.ToString());
            Assert.Equal(curve, CurveEditSync.CurveOf(points));
        }
    }
}
