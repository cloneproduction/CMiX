// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the duplicate of the middle layer of a composition and its undo, in the main window (see MeasuredTreeDuplicate).
public class TreeDuplicateLayerMeasureTests
{
    private const int WarmUpTurns = 3;

    [MeasureFact]
    public Task Duplicate_ALayer_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        var stack = screen.Compositions[0].LayerManager;
        var layer = stack.ManagerData.Items[stack.ManagerData.Items.Count / 2];
        run(new MeasuredTreeDuplicate(screen).MeasuresOf("a layer", stack, layer, MeasuredTreeDuplicate.AssertIsCopyOfLayer));
    }
}
