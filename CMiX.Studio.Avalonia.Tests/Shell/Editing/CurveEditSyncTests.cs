// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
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
    public void ResetActiveXAndY_OfAMovedPoint_EachBringsBackItsOwnValue()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        value.Value = WithMiddlePoint();
        value.SetDefaults();
        using var sync = new CurveEditSync(value);
        sync.Editor.Select(1);
        sync.Editor.MoveActiveTo(0.75f, 0.875f);

        sync.ResetActiveXCommand.Execute(null);
        Assert.Equal((0.5, 0.875), (sync.ActiveX, sync.ActiveY));

        sync.ResetActiveYCommand.Execute(null);
        Assert.Equal((0.5, 0.25), (sync.ActiveX, sync.ActiveY));
        Assert.Equal(WithMiddlePoint(), value.Value);
    }

    [AvaloniaFact]
    public void ResetActiveY_WithNoActivePointOrAnAddedPoint_CannotRun()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create());
        using var sync = new CurveEditSync(value);
        Assert.False(sync.ResetActiveYCommand.CanExecute(null));

        sync.Editor.Select(1);
        Assert.True(sync.ResetActiveYCommand.CanExecute(null));

        sync.Editor.Add(0.5f, 0.25f);
        Assert.False(sync.ResetActiveYCommand.CanExecute(null));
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
    public void Load_OfTwoCurvesWithAShapeNotOffered_WritesNothingBackAndAnAddWritesOnce()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var syncTarget = provider.GetRequiredService<ISyncTarget>();
        var value = CreateActiveCurve(provider);
        using var sync = new CurveEditSync(value);
        sync.Editor.PointShapes = [EditCurvePointShape.Smooth];
        var changes = 0;
        value.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GenericValue<CoreCurve>.Value))
                changes++;
        };

        var first = WithMiddlePoint();
        syncTarget.Apply(new MessageValueChanged(value.ID, new GenericValueModel<CoreCurve>(first)));

        Assert.Same(first, value.Value);
        Assert.Equal(EditCurvePointShape.Smooth, sync.Editor.Points[1].Shape);
        Assert.Equal(1, changes);

        var second = new CoreCurve(
        [
            new CoreCurvePoint(0f, 0f, CoreCurvePointShape.Smooth, 0f),
            new CoreCurvePoint(0.25f, 0.75f, CoreCurvePointShape.Hold, 0f),
            new CoreCurvePoint(1f, 1f, CoreCurvePointShape.Smooth, 0f),
        ]);
        syncTarget.Apply(new MessageValueChanged(value.ID, new GenericValueModel<CoreCurve>(second)));

        Assert.Same(second, value.Value);
        Assert.Equal([0f, 0.25f, 1f], EditorXs(sync));
        Assert.Equal(2, changes);
        Assert.False(undoManager.CanUndo);

        sync.Editor.Add(0.75f, 0.5f);

        Assert.Equal([0f, 0.25f, 0.75f, 1f], Xs(value.Value));
        Assert.Equal(CoreCurvePointShape.Smooth, value.Value.Points[1].Shape);
        Assert.Equal(3, changes);
        Assert.Equal(1, undoManager.StepCount);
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
