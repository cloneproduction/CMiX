// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures a drag of the Alpha slider of a layer that shows 50 filters in the inspector, then one tick of the beat animations.
// A step of the drag writes the value and a release makes the undo step, and each filter with a preset compares itself after an undo step.
// With the sync on, a step or a release ends when its message is back from the store. The store is in memory.
// The measured part holds the input and the layout, and no drawing of a frame.
public class ValueMeasureTests
{
    private const int WarmUpTurns = 5;

    [MeasureFact]
    public Task Drag_ASliderAndTickTheBeats_WritesTheTimes() => UiThread.Run(() =>
    {
        // The end of a drag places the cursor. The real one stays where it is.
        using var cursor = new CursorSpy();
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        var store = new InMemorySyncStore();
        using var screen = MeasuredScreen.Show(project, services => MeasuredSync.UseStore(services, store));
        new Measures(screen, store, run).Run();
    }

    private sealed class Measures(MeasuredScreen screen, InMemorySyncStore store, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private const int Filters = 50;

        // Longer than the time between two messages of a drag, so each step sends its value.
        private static readonly TimeSpan SendInterval = TimeSpan.FromMilliseconds(20);

        // A drag starts after a few pixels.
        private const double DragStart = 10;

        private readonly Layer layer = AddLayerWithFilters(screen.Compositions[0]);
        private readonly Mosaic modulated = MeasuredScreen.LayersOf(screen.Compositions[0])[1].TextureModifierManager.ManagerData.Items.OfType<Mosaic>().Single();

        // The Alpha slider of the layer in the inspector. A search of it in the 50 filter views is slow.
        private SliderCMiX alpha = null!;
        private Border track = null!;

        // Null while the sync is off.
        private MeasuredSync? sync;

        private IReadOnlyList<Blur> LayerFilters => layer.TextureModifierManager.ManagerData.Items.Cast<Blur>().ToList();

        public void Run()
        {
            // The large project measures every case. The other one shows whether the copy grows with the project.
            if (screen.Project == MeasuredProject.Medium)
            {
                MeasureSnapshot();
                return;
            }

            var preset = LayerFilters[^1].PresetName.Value;
            Inspect(layer);
            alpha = screen.Inspector.GetVisualDescendants().OfType<SliderCMiX>().Single(slider => slider.DataContext == layer.Compositing.Opacity);
            track = alpha.GetVisualDescendants().OfType<Border>().First(part => part.Name == "sliderBorder");

            MeasureDrags("sync off", preset);
            // The delay is longer than the measure, so no copy of the project comes in a step.
            using (sync = MeasuredSync.Start(screen.Provider, store, TimeSpan.FromHours(1)))
                MeasureDrags("sync on", preset);
            sync = null;
            MeasureSnapshot();
            MeasureTicks();
        }

        private static Layer AddLayerWithFilters(Composition composition)
        {
            composition.LayerManager.Edits.AddItem(typeof(Layer));
            var added = MeasuredScreen.LayersOf(composition)[^1];
            for (var i = 0; i < Filters; i++)
                added.TextureModifierManager.Edits.AddItem(typeof(Blur));
            return added;
        }

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action check) =>
            new() { Project = screen.Project.Name, Name = name, Prepare = prepare, Act = _ => act(), Check = _ => check() };

        private void MeasureDrags(string syncState, string preset)
        {
            foreach (var count in new[] { 0, Filters })
            {
                GivePreset(count, preset);
                Settle();
                var name = $"{Filters} filters, {count} with a preset, {syncState}";
                MeasureSteps($"Drag a slider one step, {name}");
                MeasureRelease($"Release a slider, {name}");
            }
        }

        private void GivePreset(int count, string preset)
        {
            for (var i = 0; i < Filters; i++)
                LayerFilters[i].PresetName.Value = i < count ? preset : null;
            screen.UndoManager.Clear();
            var selectors = screen.Inspector.GetVisualDescendants().OfType<SelectorPreset>().ToList();
            Assert.Equal(Filters, selectors.Count);
            Assert.Equal(count, selectors.Count(selector => selector.ShaderPreset!.CurrentPreset is not null));
        }

        private void MeasureSteps(string name)
        {
            var start = PressTheSlider();
            var before = 0f;
            var entries = 0;
            var point = start;
            run([Measure(name,
                number =>
                {
                    Settle();
                    Thread.Sleep(SendInterval);
                    before = layer.Compositing.Opacity.Value;
                    entries = store.Entries.Count;
                    point = start.WithX(start.X + number + 1);
                },
                () =>
                {
                    screen.Input.Drag(point);
                    PumpToTheEnd();
                },
                () =>
                {
                    Assert.True(layer.Compositing.Opacity.Value > before);
                    Assert.Equal(layer.Compositing.Opacity.Value, (float)alpha.Value);
                    Assert.Equal(0, screen.UndoManager.StepCount);
                    AssertSent(entries + 1);
                })]);
            screen.Input.Release(point);
            PumpToTheEnd();
        }

        private void MeasureRelease(string name)
        {
            var start = default(Point);
            run([Measure(name,
                _ => start = PressTheSlider(),
                () =>
                {
                    screen.Input.Release(start);
                    PumpToTheEnd();
                },
                () =>
                {
                    Assert.Equal(1, screen.UndoManager.StepCount);
                    Assert.True(layer.Compositing.Opacity.Value > 0);
                })]);
        }

        // The slider is at the start of its track and the pointer holds it. The value moved a little. Gives the place of the pointer.
        private Point PressTheSlider()
        {
            layer.Compositing.Opacity.Value = 0;
            screen.UndoManager.Clear();
            var press = track.TranslatePoint(new Point(DragStart, track.Bounds.Height / 2), screen.Window)!.Value;
            screen.MoveTo(press);
            screen.Input.Press(press);
            var start = press.WithX(press.X + DragStart);
            screen.Input.Drag(start);
            Settle();
            Assert.True(layer.Compositing.Opacity.Value > 0);
            Assert.Equal(0, screen.UndoManager.StepCount);
            return start;
        }

        // With the sync on, the work ends when every message is back from the store.
        private void PumpToTheEnd()
        {
            TestServiceProviderFactory.Pump();
            sync?.PumpUntil(() => sync.IsCaughtUp);
        }

        private void AssertSent(int entries)
        {
            if (sync is null)
                return;

            Assert.Equal(entries, store.Entries.Count);
        }

        // After a value, the peer copies the project on the UI thread and writes it to the store.
        private void MeasureSnapshot()
        {
            var delay = TimeSpan.FromMilliseconds(20);
            using var writer = MeasuredSync.Start(screen.Provider, store, delay);
            var snapshot = writer.SnapshotId;
            run([Measure("Copy the project for the store, after a value",
                number =>
                {
                    Settle();
                    layer.Compositing.Opacity.Value = (number + 1) / 1000f;
                    writer.PumpUntil(() => writer.IsCaughtUp);
                    snapshot = writer.SnapshotId;
                    // The timer of the peer posts the copy, and the UI thread runs it in the measured part.
                    Thread.Sleep(3 * delay);
                },
                TestServiceProviderFactory.Pump,
                () =>
                {
                    writer.PumpUntil(() => writer.SnapshotId > snapshot);
                    Assert.Equal(writer.LastEntryId, writer.SnapshotId);
                })]);
        }

        private void MeasureTicks()
        {
            var beats = screen.Provider.GetRequiredService<BeatAnimations>();
            beats.Attach();
            foreach (var count in new[] { 0, 20, 100 })
            {
                while (modulated.ModulatorManager.ManagerData.Items.Count < count)
                    modulated.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
                Inspect(modulated);
                Settle();

                var graphs = screen.Inspector.GetVisualDescendants().OfType<EditorCurve>().Where(graph => graph.IsEffectivelyVisible).ToList();
                Assert.Equal(count, graphs.Count);
                List<double> before = [];
                run([Measure($"Tick the beats, {count} modulators shown",
                    _ =>
                    {
                        Settle();
                        before = graphs.Select(graph => graph.Playhead).ToList();
                    },
                    () =>
                    {
                        beats.Tick();
                        TestServiceProviderFactory.Pump();
                    },
                    () => Assert.All(graphs.Zip(before), graph => Assert.NotEqual(graph.Second, graph.First.Playhead)))]);
            }
        }

        private void Inspect(IControl item)
        {
            screen.Tree.Inspector.Inspect(screen.NodeOf(item));
            TestServiceProviderFactory.Pump();
        }

        private void Settle()
        {
            screen.Settle();
            PumpToTheEnd();
            TestWindows.StopPendingTimers();
        }
    }
}
