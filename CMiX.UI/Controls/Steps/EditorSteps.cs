// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Themes;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Steps;

// Shows the values of the steps as bars in a graph, with the look of a slider for each bar.
// The control holds the steps, the columns and the hover. StepsDrag takes the pointer, and StepsBars draws the bars with Y up.
// The template draws the outline over them.
public class EditorSteps : EditorGraphBase, IValueText, IValuePresets
{
    internal const double Minimum = 0;
    internal const double Maximum = 1;

    // The editor shows the actions on a bar. A drag shows the hints of StepsDrag.
    private static readonly IReadOnlyList<KeyHint> IdleHints =
    [
        ValueKeyHints.Change,
        new KeyHint(ValueKeyHints.AltDrag, "paint") { Modifiers = KeyModifiers.Alt },
        new KeyHint(ValueKeyHints.Click, "select"),
        ValueKeyHints.Step,
        ValueKeyHints.Menu,
    ];

    private const string LineThicknessKey = "OutlineStrokeThickness";
    private const string ColumnHoverBrushKey = "SurfaceInputHoverBrush";
    private const string ColumnPressedBrushKey = "SurfaceInputPressedBrush";
    private const string MiddleLineBrushKey = "OutlineInputBrush";
    private const string ActiveOutlineBrushKey = "OutlineActiveBrush";

    private readonly StepsDrag _drag;
    private int _hoveredIndex = -1;
    private int _pressedIndex = -1;

    static EditorSteps()
    {
        AffectsRender<EditorSteps>(StepsProperty, PlayheadProperty, IsPlayheadDimmedProperty, IsBipolarProperty, BackgroundProperty, CornerRadiusProperty);
    }

    // The default steps are made per control, so two editors never share them.
    public EditorSteps()
    {
        _drag = new StepsDrag(this);
        SetCurrentValue(StepsProperty, new StepsEdit());
        ContextMenuGuard.Install(this);
        ShowKeyHints();
    }

    public static readonly StyledProperty<StepsEdit?> StepsProperty =
        AvaloniaProperty.Register<EditorSteps, StepsEdit?>(nameof(Steps), defaultBindingMode: BindingMode.TwoWay);
    public StepsEdit? Steps
    {
        get => GetValue(StepsProperty);
        set => SetValue(StepsProperty, value);
    }

    // The phase from 0 to 1 that lights the bar of its step. NaN or a negative value lights none.
    public static readonly StyledProperty<double> PlayheadProperty =
        AvaloniaProperty.Register<EditorSteps, double>(nameof(Playhead), double.NaN);
    public double Playhead
    {
        get => GetValue(PlayheadProperty);
        set => SetValue(PlayheadProperty, value);
    }

    // A dimmed playhead lights the bar of its step faintly.
    public static readonly StyledProperty<bool> IsPlayheadDimmedProperty =
        AvaloniaProperty.Register<EditorSteps, bool>(nameof(IsPlayheadDimmed));
    public bool IsPlayheadDimmed
    {
        get => GetValue(IsPlayheadDimmedProperty);
        set => SetValue(IsPlayheadDimmedProperty, value);
    }

    // A bipolar graph shows the middle line, and each bar grows from it.
    public static readonly StyledProperty<bool> IsBipolarProperty =
        AvaloniaProperty.Register<EditorSteps, bool>(nameof(IsBipolar));
    public bool IsBipolar
    {
        get => GetValue(IsBipolarProperty);
        set => SetValue(IsBipolarProperty, value);
    }

    // The preset patterns of the menu, after Reset, Copy and Paste.
    public static readonly StyledProperty<IReadOnlyList<StepPatternPreset>?> PresetsProperty =
        AvaloniaProperty.Register<EditorSteps, IReadOnlyList<StepPatternPreset>?>(nameof(Presets));
    public IReadOnlyList<StepPatternPreset>? Presets
    {
        get => GetValue(PresetsProperty);
        set => SetValue(PresetsProperty, value);
    }

    bool IValueText.CanCopyValueText() => Steps is not null;

    string IValueText.CopyValueText()
    {
        if (Steps is null)
            return string.Empty;
        return StepsText.Format(Steps);
    }

    bool IValueText.CanPasteValueText(string? text) => StepsText.TryParse(text, out _);

    // A bound owner keeps its instance and sees the paste through Changed.
    void IValueText.PasteValueText(string? text)
    {
        if (!StepsText.TryParse(text, out var parsed))
            return;

        LoadValues(parsed);
    }

    IReadOnlyList<string> IValuePresets.PresetNames()
    {
        var presets = Presets;
        if (presets is null)
            return [];
        return presets.Select(preset => preset.Name).ToArray();
    }

    void IValuePresets.LoadPreset(int index)
    {
        var presets = Presets;
        if (presets is null || index < 0 || index >= presets.Count)
            return;

        LoadValues(presets[index].Values);
    }

    private void LoadValues(IReadOnlyList<float> values)
    {
        if (Steps is null)
            Steps = new StepsEdit();
        Steps.Load(values);
    }

    // The index of the column under the pointer, or -1.
    internal int HoveredIndex
    {
        get => _hoveredIndex;
        private set
        {
            if (_hoveredIndex == value)
                return;
            _hoveredIndex = value;
            InvalidateVisual();
        }
    }

    // The index of the pressed bar, or -1.
    internal int PressedIndex
    {
        get => _pressedIndex;
        set
        {
            if (_pressedIndex == value)
                return;
            _pressedIndex = value;
            InvalidateVisual();
        }
    }

    protected override IEditorData? Data => Steps;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StepsProperty)
            WatchData();
    }

    protected override void OnDataChanged() => InvalidateVisual();

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        HoveredIndex = ColumnAt(e.GetPosition(this).X);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        HoveredIndex = -1;
    }

    // The control is the one writer of its key hints.
    internal void ShowKeyHints() => KeyHintSource.SetHints(this, _drag.Hints ?? IdleHints);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _drag.Press(e);
    }

    // Ctrl and the wheel step the value of the bar under the pointer once per wheel event. A plain wheel goes on to the panel around.
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var steps = Steps;
        if (steps is null || !WheelStepRules.IsStepFor(this, e))
            return;

        var index = ColumnAt(e.GetPosition(this).X);
        if (index < 0)
            return;

        var step = WheelStepRules.SignedStep(e, (Maximum - Minimum) / WheelStepRules.WheelStepsPerRange);
        steps.SetValue(index, (float)Math.Clamp(steps.Values[index] + step, Minimum, Maximum));
        e.Handled = true;
    }

    // The graph has the height of the Time axis of the curve editor, for every count of steps.
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = GraphFrame.SizeOf(availableSize, GraphFrame.AspectTime);
        base.MeasureOverride(size);
        return size;
    }

    private Rect GraphBox() => GraphFrame.BoxOf(this);

    internal int Count => Steps?.Count ?? 0;

    // The index of the column at a place along X, or -1 outside the graph.
    internal int ColumnAt(double x)
    {
        if (x < 0 || x >= Bounds.Width)
            return -1;
        return ColumnNearest(x);
    }

    // The index of the column at a place along X. A place outside the graph gives the first or the last column, and -1 when there is no column.
    internal int ColumnNearest(double x)
    {
        var width = Bounds.Width;
        if (Count <= 0 || width <= 0)
            return -1;
        return Math.Clamp((int)Math.Floor(x / width * Count), 0, Count - 1);
    }

    // The full height box of the step at the index.
    internal Rect ColumnBox(int index)
    {
        var box = GraphBox();
        var left = box.X + box.Width * index / Count;
        var right = box.X + box.Width * (index + 1) / Count;
        return new Rect(left, box.Top, right - left, box.Height);
    }

    // The box of the fill of the bar at the index: inside its column, from the bottom, or from the middle line when bipolar.
    internal Rect BarBox(int index)
    {
        var steps = Steps;
        if (steps is null)
            return default;

        var box = GraphBox();
        var column = ColumnBox(index);
        var inset = ThemeResource.Get(this, LineThicknessKey, 0d);
        var top = box.Bottom - steps.Values[index] * box.Height;
        var start = box.Bottom;
        if (IsBipolar)
            start = box.Center.Y;

        return new Rect(column.Left + inset, Math.Min(top, start), Math.Max(0, column.Width - 2 * inset), Math.Abs(start - top));
    }

    // The brush of the column at the index, or null when the column shows the graph.
    internal IBrush? ColumnBrush(int index)
    {
        if (index == PressedIndex)
            return ThemeResource.Find<IBrush>(this, ColumnPressedBrushKey);
        if (index == HoveredIndex)
            return ThemeResource.Find<IBrush>(this, ColumnHoverBrushKey);
        return null;
    }

    // The pen of the outline of the column at the index. Only the active bar has an outline.
    internal IPen? ColumnOutlinePen(int index)
    {
        if (Steps is null || index != Steps.ActiveIndex)
            return null;
        return new Pen(ThemeResource.Find<IBrush>(this, ActiveOutlineBrushKey), ThemeResource.Get(this, LineThicknessKey, 0d));
    }

    internal int LitIndex()
    {
        var steps = Steps;
        if (steps is null)
            return -1;
        return steps.PlayheadIndexAt(Playhead);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var box = GraphBox();
        if (Steps is null || box.Width <= 0 || box.Height <= 0)
            return;

        var thickness = ThemeResource.Get(this, LineThicknessKey, 0d);
        var grid = TimeGrid.Steps(Count);
        GraphFrame.DrawBackground(this, context, box);
        GraphBands.DrawBands(this, context, box, grid, grid.Columns, GraphBands.Rows, thickness);
        DrawColumns(context, box);
        // The middle line covers the middle row line.
        if (IsBipolar)
        {
            var middle = new Pen(ThemeResource.Find<IBrush>(this, MiddleLineBrushKey), thickness);
            context.DrawLine(middle, new Point(box.Left, box.Center.Y), new Point(box.Right, box.Center.Y));
        }
        StepsBars.Draw(this, context, box, thickness);
        DrawActiveOutline(context, box, thickness);
    }

    private void DrawColumns(DrawingContext context, Rect box)
    {
        for (var index = 0; index < Count; index++)
        {
            var brush = ColumnBrush(index);
            if (brush is null)
                continue;
            var column = ColumnBox(index);
            context.DrawRectangle(brush, null, new RoundedRect(column, GraphFrame.CornersAt(CornerRadius, index, Count, column, box, 0)));
        }
    }

    // The outline of the active bar stays inside the outline of the graph, so the outline of the graph does not cover it.
    private void DrawActiveOutline(DrawingContext context, Rect box, double thickness)
    {
        var index = Steps!.ActiveIndex;
        var pen = ColumnOutlinePen(index);
        if (pen is null || index < 0 || index >= Count)
            return;

        var column = ColumnBox(index);
        var area = column.Intersect(box.Deflate(thickness)).Deflate(thickness / 2);
        context.DrawRectangle(null, pen, new RoundedRect(area, GraphFrame.CornersAt(CornerRadius, index, Count, column, box, thickness)));
    }
}
