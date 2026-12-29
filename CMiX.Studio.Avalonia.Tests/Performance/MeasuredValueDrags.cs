// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.Core.Colors;
using CMiX.Core.Compositing;
using CMiX.Core.Curves;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Steps;
using Xunit;
using Color = Avalonia.Media.Color;
using EditorCurve = CMiX.UI.Controls.Curves.EditorCurve;
using EditorRamp = CMiX.UI.Controls.ColorRamp.EditorRamp;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The drags of the editors of the inspector: the color disc, a point of a curve, a stop of a ramp and a bar of a step pattern.
// Each one has a filter of its own. A path has 100 moves, ends where it starts, and each move changes the value.
internal sealed class MeasuredValueDrags
{
    public const int Moves = 100;

    // A drag starts after a few pixels. The press is this far from the start of the path.
    public static readonly Vector PressToStart = new(8, 8);

    private const double CircleRadius = 40;
    private const int DraggedPoint = 1;
    private const int DraggedStop = 1;
    private const int DraggedBar = 7;

    // A color with a full brightness: on black, the disc changes nothing.
    private const string StartColor = "#FFFF8000";

    private static readonly Curve StartCurve = new(
    [
        new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f),
        new CurvePoint(0.5f, 0.5f, CurvePointShape.Smooth, 0f),
        new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0f),
    ]);

    private static readonly Ramp StartRamp = new(
    [
        new RampStop(0f, "#FF000000"),
        new RampStop(0.5f, "#FFFF0000"),
        new RampStop(1f, "#FFFFFFFF"),
    ]);

    private readonly MeasuredScreen screen;
    private readonly MeasuredInspector inspector;
    private readonly PrefabManager filters;

    public MeasuredValueDrags(MeasuredScreen screen, MeasuredInspector inspector)
    {
        this.screen = screen;
        this.inspector = inspector;
        var layer = (Layer)MeasuredKinds.Add(screen.Compositions[0].LayerManager, typeof(Layer));
        filters = layer.TextureModifierManager;
    }

    public IReadOnlyList<MeasuredValueDrag> All() => [OnTheDisc(), OfAPoint(), OfAStop(), OfABar()];

    private MeasuredValueDrag OnTheDisc()
    {
        var filter = (Mosaic)MeasuredKinds.Add(filters, typeof(Mosaic));
        SelectorColor Selector() => inspector.PartOf<SelectorColor>(filter.Background);
        return new MeasuredValueDrag
        {
            Name = "the color disc",
            Item = filter,
            TakeBack = () => filter.Background.Value = StartColor,
            Start = () =>
            {
                var swatch = Selector().FindControl<ToggleButton>("popupToggle")!;
                if (swatch.IsChecked != true)
                {
                    inspector.AimAt(swatch);
                    inspector.Click();
                    Assert.True(swatch.IsChecked);
                }

                inspector.Settle();
                var disc = screen.Window.GetVisualDescendants().OfType<ColorPickerWheel>().Single(MeasuredInspector.IsShown);
                return PointIn(disc, disc.Bounds.Width / 2 + CircleRadius, disc.Bounds.Height / 2);
            },
            Path = OnACircle,
            Value = () => filter.Background.Value,
            Shows = () => Selector().SelectedColor == Color.Parse(filter.Background.Value),
        };
    }

    private MeasuredValueDrag OfAPoint()
    {
        var filter = (Mosaic)MeasuredKinds.Add(filters, typeof(Mosaic));
        var modulator = (CurveModulator)MeasuredKinds.Add(filter.ModulatorManager, typeof(CurveModulator));
        EditorCurve Editor() => EditorOf<EditorCurve>();
        return new MeasuredValueDrag
        {
            Name = "a point of a curve",
            Item = filter,
            TakeBack = () => modulator.Curve.Value = StartCurve,
            Start = () =>
            {
                var editor = InView(Editor());
                var point = StartCurve.Points[DraggedPoint];
                return PointIn(editor, point.X * editor.Bounds.Width, (1 - point.Y) * editor.Bounds.Height) + PressToStart;
            },
            Path = OnACircle,
            Value = () => modulator.Curve.Value,
            Shows = () =>
            {
                var shown = Editor().Curve!.Points[DraggedPoint];
                var point = modulator.Curve.Value.Points[DraggedPoint];
                return shown.X == point.X && shown.Y == point.Y;
            },
        };
    }

    private MeasuredValueDrag OfAStop()
    {
        var filter = (GradientMap)MeasuredKinds.Add(filters, typeof(GradientMap));
        filter.RampIsExpanded = true;
        Control Handle() => EditorOf<EditorRamp>().GetVisualDescendants().OfType<Canvas>().Single(part => part.Name == "PART_Handles").Children[DraggedStop];
        return new MeasuredValueDrag
        {
            Name = "a stop of a ramp",
            Item = filter,
            TakeBack = () => filter.Ramp.Value = StartRamp,
            Start = () =>
            {
                var handle = InView(Handle());
                return PointIn(handle, handle.Bounds.Width / 2, handle.Bounds.Height / 2) + PressToStart;
            },
            Path = moves => new Vector(LeftAndRight(moves), 0),
            Value = () => filter.Ramp.Value,
            Shows = () =>
            {
                var handle = Handle();
                var width = handle.GetVisualParent<Canvas>()!.Bounds.Width - handle.Bounds.Width;
                return Math.Abs(Canvas.GetLeft(handle) - filter.Ramp.Value.Stops[DraggedStop].Position * width) < 0.01;
            },
        };
    }

    private MeasuredValueDrag OfABar()
    {
        var filter = (Mosaic)MeasuredKinds.Add(filters, typeof(Mosaic));
        var modulator = (StepModulator)MeasuredKinds.Add(filter.ModulatorManager, typeof(StepModulator));
        var pattern = modulator.Steps.Value;
        EditorSteps Editor() => EditorOf<EditorSteps>();
        return new MeasuredValueDrag
        {
            Name = "a bar of a step pattern",
            Item = filter,
            TakeBack = () => modulator.Steps.Value = pattern,
            Start = () =>
            {
                var editor = InView(Editor());
                var column = editor.ColumnBox(DraggedBar);
                return PointIn(editor, column.Center.X, column.Center.Y) + PressToStart;
            },
            Path = moves => new Vector(0, LeftAndRight(moves)),
            Value = () => modulator.Steps.Value,
            Shows = () => Editor().Steps!.Values[DraggedBar] == modulator.Steps.Value.Values[DraggedBar],
        };
    }

    private T EditorOf<T>() where T : Control => inspector.Editor.GetVisualDescendants().OfType<T>().Single(MeasuredInspector.IsShown);

    private T InView<T>(T part) where T : Control
    {
        part.BringIntoView();
        inspector.Settle();
        return part;
    }

    private Point PointIn(Control part, double x, double y) => part.TranslatePoint(new Point(x, y), screen.Window)!.Value;

    // The start is the right end of the circle.
    private static Vector OnACircle(int moves)
    {
        var angle = 2 * Math.PI * moves / Moves;
        return new Vector(CircleRadius * (Math.Cos(angle) - 1), CircleRadius * Math.Sin(angle));
    }

    // One pixel for each move: a quarter of the way in one direction, half of it back, and a quarter to the start.
    private static double LeftAndRight(int moves)
    {
        const int quarter = Moves / 4;
        if (moves <= quarter)
            return moves;
        if (moves <= 3 * quarter)
            return 2 * quarter - moves;
        return moves - Moves;
    }
}
