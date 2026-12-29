// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Presets;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures one step of the preset of a Mosaic with Ctrl and the wheel, in the inspector: the filter alone, then in a layer that shows 50 of them.
// Mosaic has 17 presets, so the steps go down the list and up again. Each step is an undo step, and each shown filter compares itself with its preset.
// The measured part holds the input and the layout, and no drawing of a frame.
public class PresetStepMeasureTests
{
    // The way down the list and up again.
    private const int WarmUpTurns = 32;

    [MeasureFact]
    public Task Step_ThePresets_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, action => ActionMeasure.WarmUp([action], WarmUpTurns));
        RunOn(MeasuredProject.Medium, action => action.Run());
        RunOn(MeasuredProject.Large, action => action.Run());
    });

    private static void RunOn(MeasuredProject project, Action<ActionMeasure> run)
    {
        using var screen = MeasuredScreen.Show(project);
        new Measures(screen, run).Run();
    }

    private sealed class Measures(MeasuredScreen screen, Action<ActionMeasure> run)
    {
        private const int Filters = 50;

        private readonly IReadOnlyList<Preset> presets = screen.Provider.GetRequiredService<PresetRepository>().For(typeof(MosaicModel));
        private readonly MeasuredInspector inspector = new(screen);

        public void Run()
        {
            var filter = MeasuredScreen.LayersOf(screen.Compositions[0])[0].TextureModifierManager.ManagerData.Items.OfType<Mosaic>().Single();
            inspector.Show(filter);
            MeasureSteps(filter, 1);

            var layer = (Layer)MeasuredKinds.Add(screen.Compositions[0].LayerManager, typeof(Layer));
            var filters = Enumerable.Range(0, Filters).Select(_ => (Mosaic)MeasuredKinds.Add(layer.TextureModifierManager, typeof(Mosaic))).ToList();
            inspector.Show(layer);
            MeasureSteps(filters[0], Filters);
        }

        private void MeasureSteps(Mosaic filter, int shown)
        {
            screen.Provider.GetRequiredService<PresetApplier>().ApplyPreset(filter, presets[0]);
            TestServiceProviderFactory.Pump();
            var selectors = Selectors();
            Assert.Equal(shown, selectors.Count);
            Assert.All(selectors, selector => Assert.NotNull(selector.ShaderPreset!.CurrentPreset));
            var selector = selectors.Single(part => ReferenceEquals(part.DataContext, filter));
            inspector.AimAt(selector.Toggle);
            var point = screen.PointOn(selector.Toggle);

            run(new ActionMeasure
            {
                Project = screen.Project.Name,
                Name = $"Step a preset with Ctrl and the wheel, filters shown: {shown}",
                Prepare = number =>
                {
                    screen.UndoManager.Clear();
                    inspector.Settle();
                    Assert.Equal(presets[PlaceAt(number)].Name, filter.PresetName.Value);
                },
                Act = number =>
                {
                    if (PlaceAt(number + 1) > PlaceAt(number))
                        screen.Input.CtrlWheelDown(point);
                    else
                        screen.Input.CtrlWheelUp(point);
                    TestServiceProviderFactory.Pump();
                },
                Check = number =>
                {
                    var preset = presets[PlaceAt(number + 1)];
                    Assert.Equal(preset.Name, filter.PresetName.Value);
                    Assert.True(PresetComparer.AreSame(preset.Model, filter.ToModel()));
                    Assert.Equal(preset.Name, selector.ShaderPreset!.DisplayName);
                    Assert.Equal(1, screen.UndoManager.StepCount);
                },
            });
        }

        private List<SelectorPreset> Selectors() =>
            inspector.Editor.GetVisualDescendants().OfType<SelectorPreset>().Where(MeasuredInspector.IsShown).ToList();

        // The place in the list after this number of steps: from the first preset to the last one, and back.
        private int PlaceAt(int steps)
        {
            var last = presets.Count - 1;
            return last - Math.Abs(last - steps % (2 * last));
        }
    }
}
