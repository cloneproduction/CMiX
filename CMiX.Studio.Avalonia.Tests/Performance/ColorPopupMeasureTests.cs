// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.ColorPicker;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the open of the color popup of a Mosaic in the inspector, with a click on the swatch: the first time in the process, the first time
// for a shown filter, and later. The measured part holds the input, the picker and its layout, and no drawing of a frame and no fade.
public class ColorPopupMeasureTests
{
    private const int WarmUpTurns = 5;

    [MeasureFact]
    public Task Open_TheColorPopup_WritesTheTimes() => UiThread.Run(() =>
    {
        BuiltViews.AssertNone();
        RunOn(MeasuredProject.Small, measures =>
        {
            measures.FirstOpen("the first time in the process").RunWithNoWarmUp(1);
            ActionMeasure.WarmUp(measures.EveryOpen(), WarmUpTurns);
        });
        RunOn(MeasuredProject.Medium, measures => ActionMeasure.RunInTurn(measures.EveryOpen()));
        RunOn(MeasuredProject.Large, measures => ActionMeasure.RunInTurn(measures.EveryOpen()));
    });

    private static void RunOn(MeasuredProject project, Action<Measures> run)
    {
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen));
    }

    private sealed class Measures(MeasuredScreen screen)
    {
        private readonly MeasuredInspector inspector = new(screen);
        private readonly IReadOnlyList<IControl> filters = MeasuredScreen.LayersOf(screen.Compositions[0])[0].TextureModifierManager.ManagerData.Items;

        private Mosaic Mosaic => filters.OfType<Mosaic>().Single();
        private ToggleButton Swatch => inspector.PartOf<SelectorColor>(Mosaic.Background).FindControl<ToggleButton>("popupToggle")!;

        // The inspector makes a new view for a filter that it shows after a filter of another type.
        public ActionMeasure FirstOpen(string time) => Open(time, () =>
        {
            inspector.Show(filters.OfType<Blur>().Single());
            inspector.Show(Mosaic);
        });

        public IReadOnlyList<ActionMeasure> EveryOpen() =>
        [
            FirstOpen("the first time for a shown filter"),
            Open("after the first time", () =>
            {
                Swatch.IsChecked = false;
                TestServiceProviderFactory.Pump();
            }),
        ];

        private ActionMeasure Open(string time, Action close) => new()
        {
            Project = screen.Project.Name,
            Name = $"Open the color popup, {time}",
            Prepare = _ =>
            {
                close();
                inspector.AimAt(Swatch);
                Assert.False(Swatch.IsChecked);
                Assert.Empty(ShownPickers());
            },
            Act = _ => inspector.Click(),
            Check = _ =>
            {
                Assert.True(Swatch.IsChecked);
                Assert.Equal(Color.Parse(Mosaic.Background.Value), Assert.Single(ShownPickers()).SelectedColor);
            },
        };

        private List<ColorPickerFull> ShownPickers() =>
            screen.Window.GetVisualDescendants().OfType<ColorPickerFull>().Where(MeasuredInspector.IsShown).ToList();
    }
}
