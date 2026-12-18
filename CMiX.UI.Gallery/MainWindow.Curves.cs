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
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.UI.Gallery
{
    // The curve editors (EditorCurve): a tone curve with its channels and a time curve that plays on the beat.
    // The gallery shows the EditorCurve alone. The tools of the points live in EditorCurveValue of the Studio.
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

            void Pick(int index)
            {
                editor.Curve = channels[index];
                editor.CurveBrush = brushes[index];
                editor.Ghosts = channels.Where((_, i) => i != index).Select(channel => channel.Points).ToArray();
            }

            Pick(0);

            var holder = new StackPanel { Spacing = 4, Margin = new Thickness(8) };
            holder.Children.Add(TogglesExclusive(letters, names, 0, Pick));
            holder.Children.Add(editor);
            return Frame("Curve editor: Tone", "curvetone", holder);
        }

        // The Time axis with a loop, the beats and a playhead that plays at 120 BPM.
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

            var loop = new ToggleButton { Content = "Loop", IsChecked = true };
            loop.IsCheckedChanged += (_, _) => curve.IsLooping = loop.IsChecked == true;

            var beats = new DragValueInteger { Caption = "Beats", Minimum = 1, Maximum = 16, Value = editor.Grid.Length, Width = 120 };
            beats.PropertyChanged += (_, e) =>
            {
                if (e.Property == DragValue.ValueProperty)
                    editor.Grid = TimeGrid.Beats(Math.Round(beats.Value));
            };

            var value = Header(string.Empty);
            var clock = new Stopwatch();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (_, _) =>
            {
                var loopSeconds = editor.Grid.Length * 60 / TempoBpm;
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
            options.Children.Add(beats);
            options.Children.Add(play);
            options.Children.Add(value);

            var holder = new StackPanel { Spacing = 4, Margin = new Thickness(8) };
            holder.Children.Add(editor);
            holder.Children.Add(options);
            return Frame("Curve editor: Time", "curvetime", holder);
        }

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
