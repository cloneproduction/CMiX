// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Themes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.UI.Gallery
{
    // The curve editors (EditorCurve): a tone curve with its channels and a time curve that plays on the beat.
    public partial class MainWindow
    {
        private const double TempoBpm = 120;

        // The preset points are copies of CurvePresets in CMiX.Core. The Gallery does not reference CMiX.Core.
        private static readonly IReadOnlyList<CurvePreset> TonePresets = new[]
        {
            new CurvePreset("Linear", new[] { Smooth(0f, 0f), Smooth(1f, 1f) }),
            new CurvePreset("Contrast", new[] { Smooth(0f, 0f), Smooth(0.25f, 0.15f), Smooth(0.75f, 0.85f), Smooth(1f, 1f) }),
            new CurvePreset("Soft contrast", new[] { Smooth(0f, 0f), Smooth(0.25f, 0.21f), Smooth(0.75f, 0.79f), Smooth(1f, 1f) }),
            new CurvePreset("Fade", new[] { Smooth(0f, 0.12f), Smooth(0.5f, 0.52f), Smooth(1f, 0.92f) }),
            new CurvePreset("Invert", new[] { Smooth(0f, 1f), Smooth(1f, 0f) }),
            new CurvePreset("Posterize 4", new[]
            {
                Hold(0f, 0f), Hold(0.25f, 0.333f), Hold(0.5f, 0.667f), Hold(0.75f, 1f), Smooth(1f, 1f),
            }),
        };

        private static readonly IReadOnlyList<CurvePreset> TimePresets = new[]
        {
            new CurvePreset("Ramp up", new[] { Corner(0f, 0f), Hold(0.999f, 1f), Smooth(1f, 0f) }),
            new CurvePreset("Ramp down", new[] { Corner(0f, 1f), Corner(1f, 0f) }),
            new CurvePreset("Triangle", new[] { Corner(0f, 0f), Corner(0.5f, 1f), Corner(1f, 0f) }),
            new CurvePreset("Sine", new[] { Smooth(0f, 0.5f), Smooth(0.25f, 1f), Smooth(0.5f, 0.5f), Smooth(0.75f, 0f), Smooth(1f, 0.5f) }),
            new CurvePreset("Square", new[] { Hold(0f, 1f), Hold(0.5f, 0f), Smooth(1f, 1f) }),
            new CurvePreset("Steps", new[] { Hold(0f, 0.2f), Hold(0.25f, 0.8f), Hold(0.5f, 0.45f), Hold(0.75f, 1f), Smooth(1f, 0.2f) }),
        };

        private static readonly IReadOnlyList<CurvePointShape> Shapes = new[] { CurvePointShape.Smooth, CurvePointShape.Corner, CurvePointShape.Hold };

        private static CurvePoint Smooth(float x, float y) => new(x, y, CurvePointShape.Smooth, 0f);

        private static CurvePoint Corner(float x, float y) => new(x, y, CurvePointShape.Corner, 0f);

        private static CurvePoint Hold(float x, float y) => new(x, y, CurvePointShape.Hold, 0f);

        // The Value axis with the channels Master, Red, Green, Blue and Alpha. The other channels are ghosts under the picked one.
        private Control CurveEditorTone()
        {
            var names = new[] { "Master", "Red", "Green", "Blue", "Alpha" };
            var letters = new[] { "M", "R", "G", "B", "A" };
            // The tokens Red, Green and Blue come with step 3.2 of the curve editor plan. Until then the Gallery parses the colors.
            var brushes = new IBrush[]
            {
                Brush("TextBrush"),
                new SolidColorBrush(Color.Parse("#E06C6C")),
                new SolidColorBrush(Color.Parse("#6CC27A")),
                new SolidColorBrush(Color.Parse("#6C9CE0")),
                Brush("TextMutedBrush"),
            };
            var channels = names.Select(_ => CurveEdit.Identity()).ToArray();
            foreach (var channel in channels)
                channel.PointShapes = Shapes;

            var editor = new EditorCurve
            {
                Axis = CurveAxis.Value,
                Caption = "Curve",
                Presets = TonePresets,
                Width = 300,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            editor.ResetCommand = new RelayCommand(() => editor.Curve?.Load(CurveEdit.Identity().Points));

            var shapeRow = TogglesShape(Shapes, () => editor.Curve);
            var selected = Header(string.Empty);
            void ShowSelected()
            {
                selected.Text = SelectedPointText(editor.Curve);
                ShowShape(shapeRow, editor.Curve);
            }

            var snap = ToggleSnap();
            snap.IsCheckedChanged += (_, _) => SetSnapping(editor.Curve, snap.IsChecked == true);

            void Pick(int index)
            {
                editor.Curve = channels[index];
                editor.CurveBrush = brushes[index];
                editor.Ghosts = channels.Where((_, i) => i != index).Select(channel => channel.Points).ToArray();
                snap.IsChecked = channels[index].IsSnapping;
                ShowSelected();
            }

            foreach (var channel in channels)
                channel.Changed += (_, _) => ShowSelected();
            editor.KeyUp += (_, _) => snap.IsChecked = editor.Curve?.IsSnapping == true;
            Pick(0);

            var options = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            options.Children.Add(snap);

            var holder = new StackPanel { Spacing = 4, Margin = new Thickness(8) };
            holder.Children.Add(TogglesExclusive(letters, names, 0, Pick));
            holder.Children.Add(shapeRow);
            holder.Children.Add(editor);
            holder.Children.Add(selected);
            holder.Children.Add(options);
            return Frame("Curve editor: Tone", "curvetone", holder);
        }

        // The Time axis with a loop, the shapes of the points, the beats and a playhead that plays at 120 BPM.
        private Control CurveEditorTime()
        {
            var curve = CurveEdit.Identity();
            curve.PointShapes = Shapes;
            curve.IsLooping = true;
            curve.Load(TimePresets[2].Points);

            var editor = new EditorCurve
            {
                Axis = CurveAxis.Time,
                Caption = "Curve",
                Presets = TimePresets,
                Curve = curve,
                CurveBrush = Brush("TextBrush"),
                Width = 400,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            editor.ResetCommand = new RelayCommand(() => curve.Load(CurveEdit.Identity().Points));

            var shapeRow = TogglesShape(Shapes, () => curve);
            curve.Changed += (_, _) => ShowShape(shapeRow, curve);

            var loop = new ToggleButton { Content = "Loop", IsChecked = true };
            loop.IsCheckedChanged += (_, _) => curve.IsLooping = loop.IsChecked == true;

            var snap = ToggleSnap();
            snap.IsCheckedChanged += (_, _) => curve.IsSnapping = snap.IsChecked == true;
            editor.KeyUp += (_, _) => snap.IsChecked = curve.IsSnapping;

            var beats = new DragValueInteger { Caption = "Beats", Minimum = 1, Maximum = 16, Value = editor.Beats, Width = 120 };
            beats.PropertyChanged += (_, e) =>
            {
                if (e.Property == DragValue.ValueProperty)
                    editor.Beats = (int)Math.Round(beats.Value);
            };

            var value = Header(string.Empty);
            var clock = new Stopwatch();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (_, _) =>
            {
                var loopSeconds = editor.Beats * 60 / TempoBpm;
                var phase = clock.Elapsed.TotalSeconds / loopSeconds % 1;
                editor.Playhead = phase;
                value.Text = "Value " + CurveEditMath.TimeAt(curve.Points, (float)phase).ToString("0.000", CultureInfo.InvariantCulture);
            };

            var play = new ToggleButton { Content = "Play" };
            play.IsCheckedChanged += (_, _) =>
            {
                if (play.IsChecked == true)
                {
                    clock.Restart();
                    timer.Start();
                    return;
                }

                timer.Stop();
                editor.Playhead = double.NaN;
                value.Text = string.Empty;
            };

            var options = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            options.Children.Add(loop);
            options.Children.Add(snap);
            options.Children.Add(beats);
            options.Children.Add(play);
            options.Children.Add(value);

            var holder = new StackPanel { Spacing = 4, Margin = new Thickness(8) };
            holder.Children.Add(shapeRow);
            holder.Children.Add(editor);
            holder.Children.Add(options);
            return Frame("Curve editor: Time", "curvetime", holder);
        }

        private static void SetSnapping(CurveEdit? curve, bool isSnapping)
        {
            if (curve != null)
                curve.IsSnapping = isSnapping;
        }

        private static string SelectedPointText(CurveEdit? curve)
        {
            if (curve == null || curve.Selection.Count == 0)
                return "No point selected";

            var point = curve.Points[curve.Selection[0]];
            return "In " + point.X.ToString("0.000", CultureInfo.InvariantCulture) + "   Out " + point.Y.ToString("0.000", CultureInfo.InvariantCulture);
        }

        // A row with one toggle for each shape. A click gives the shape to the selected points of the curve.
        private static StackPanel TogglesShape(IReadOnlyList<CurvePointShape> shapes, Func<CurveEdit?> curve)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            foreach (var shape in shapes)
            {
                var toggle = ToggleIcon(Icons.KeyOfValue(shape), shape.ToString());
                toggle.Tag = shape;
                toggle.Click += (_, _) =>
                {
                    var edit = curve();
                    edit?.SetShape(shape);
                    ShowShape(row, edit);
                };
                row.Children.Add(toggle);
            }

            return row;
        }

        // The toggle of the shape of the selected points is on. With no selection or with mixed shapes, no toggle is on.
        private static void ShowShape(StackPanel row, CurveEdit? curve)
        {
            var shape = SelectedShape(curve);
            foreach (var toggle in row.Children.OfType<ToggleButton>())
                toggle.IsChecked = Equals(toggle.Tag, shape);
        }

        private static CurvePointShape? SelectedShape(CurveEdit? curve)
        {
            if (curve == null || curve.Selection.Count == 0)
                return null;

            var shape = curve.Points[curve.Selection[0]].Shape;
            if (curve.Selection.Any(index => curve.Points[index].Shape != shape))
                return null;
            return shape;
        }

        // A toggle with an icon in a box, and its tooltip.
        private static ToggleButton ToggleIcon(string iconKey, string tip)
        {
            var toggle = new ToggleButton
            {
                Theme = Theme("ToggleButtonIconBoxed"),
                Width = 24,
                Height = 24,
                Content = new AppIcon { IconKey = iconKey },
            };
            ToolTip.SetTip(toggle, tip);
            return toggle;
        }

        private static ToggleButton ToggleSnap() => ToggleIcon("Snap", "Snap (" + CurveGestureDefaults.Snap + ")");

        // A row of toggles where one is on. A press on a toggle turns the others off and gives its index. Each toggle shows its text and has its name as tooltip.
        private static StackPanel TogglesExclusive(IReadOnlyList<string> texts, IReadOnlyList<string> names, int picked, Action<int> pick)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            var toggles = texts.Select((text, index) => new ToggleButton { Content = text, IsChecked = index == picked }).ToArray();
            for (var index = 0; index < toggles.Length; index++)
            {
                ToolTip.SetTip(toggles[index], names[index]);
                var chosen = index;
                toggles[index].Click += (_, _) =>
                {
                    for (var i = 0; i < toggles.Length; i++)
                        toggles[i].IsChecked = i == chosen;
                    pick(chosen);
                };
                row.Children.Add(toggles[index]);
            }

            return row;
        }
    }
}
