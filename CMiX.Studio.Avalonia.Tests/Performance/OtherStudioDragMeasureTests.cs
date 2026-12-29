// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures this Studio while another Studio drags the Amount of a Blur, over a store in memory. The inspector shows the filter alone, then
// a layer with 50 of them. One frame takes the batch of one move and does its layout. The drawing, the work of the other Studio and the
// waits for the other threads are not in the time.
public class OtherStudioDragMeasureTests
{
    private const int Filters = 50;

    [MeasureFact]
    public Task Drag_InAnotherStudio_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, _ => { });
        RunOn(MeasuredProject.Medium, scene => scene.Write());
        RunOn(MeasuredProject.Large, scene => scene.Write());
    });

    private static void RunOn(MeasuredProject project, Action<FrameMeasure> isPlayed)
    {
        var store = new InMemorySyncStore();
        using var screen = MeasuredScreen.Show(project, services => MeasuredSync.UseStore(services, store));
        var layer = (Layer)MeasuredKinds.Add(screen.Compositions[0].LayerManager, typeof(Layer));
        var filters = Enumerable.Range(0, Filters).Select(_ => (Blur)MeasuredKinds.Add(layer.TextureModifierManager, typeof(Blur))).ToList();

        // The delay is longer than the measure, so no copy of the project comes in a frame.
        using var sync = MeasuredSync.StartOnQueue(screen.Provider, store, TimeSpan.FromHours(1));
        using var other = MeasuredOtherStudio.Join(store);
        var scenes = new Scenes(screen, sync, other, filters[0]);
        isPlayed(scenes.Play(filters[0], [filters[0]]));
        isPlayed(scenes.Play(layer, filters));
    }

    private sealed class Scenes(MeasuredScreen screen, MeasuredSync sync, MeasuredOtherStudio other, Blur filter)
    {
        private const int Frames = 100;

        // Longer than the time between two messages of a drag, so each move sends its value.
        private static readonly TimeSpan SendInterval = TimeSpan.FromMilliseconds(20);

        private readonly MeasuredInspector inspector = new(screen);

        public FrameMeasure Play(IControl shown, IReadOnlyList<Blur> filtersShown)
        {
            var scene = new FrameMeasure { Project = screen.Project.Name, Scene = $"Another Studio drags a slider, filters shown: {filtersShown.Count}" };
            var theirs = other.ValueOf(filter.Amount.ValueSource);
            theirs.Value = 0;
            other.CatchUp();
            sync.CatchUp(wait => wait());
            inspector.Show(shown);
            var sliders = inspector.Editor.GetVisualDescendants().OfType<SliderCMiX>().Where(MeasuredInspector.IsShown).ToList();
            Assert.All(filtersShown, blur => Assert.Contains(sliders, slider => ReferenceEquals(slider.DataContext, blur.Amount)));
            var amount = sliders.Single(slider => ReferenceEquals(slider.DataContext, filter.Amount));
            Assert.Equal(0, amount.Value);

            scene.StartCycle();
            using (theirs.BeginDrag())
            {
                for (var frame = 1; frame <= Frames; frame++)
                {
                    Thread.Sleep(SendInterval);
                    theirs.Value = frame / (float)Frames;
                    other.CatchUp();
                    inspector.Settle();
                    Assert.NotEqual(theirs.Value, (float)amount.Value);

                    scene.Step("take the batch", () => sync.CatchUp(scene.Wait));
                    scene.Step("layout", TestServiceProviderFactory.Pump);
                    scene.EndFrame();

                    Assert.Equal(theirs.Value, filter.Amount.Value);
                    Assert.Equal(theirs.Value, (float)amount.Value);
                    Assert.Equal(0, screen.UndoManager.StepCount);
                    Assert.Empty(sync.Error);
                }
            }

            return scene;
        }
    }
}
