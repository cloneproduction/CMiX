// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the duplicate of a composition with all its layers and its undo, in the main window (see MeasuredTreeDuplicate).
// The composition of the large project has 50 layers.
public class TreeDuplicateCompositionMeasureTests
{
    private const int WarmUpTurns = 3;

    [MeasureFact]
    public Task Duplicate_AComposition_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        var compositions = screen.ViewModel.Project.CompositionManager;
        run(new MeasuredTreeDuplicate(screen).MeasuresOf($"a composition of {project.LayersPerComposition} layers", compositions,
            screen.Compositions[0], MeasuredTreeDuplicate.AssertIsCopyOfComposition));
    }
}
