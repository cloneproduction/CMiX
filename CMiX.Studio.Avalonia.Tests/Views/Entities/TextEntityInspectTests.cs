// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Controls.ColorPicker;
using Xunit;
using TextEntity = CMiX.Core.Entities.TextEntity;

namespace CMiX.Studio.Avalonia.Tests.Views.Entities;

// A click on a new Text shows it in the inspector and changes nothing in the project.
public class TextEntityInspectTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Select_ANewText_GivesNoUndoStepAndNoChangeToSave()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var row = screen.Rows<EntitiesGroup>().Single(node => node.Item is TextEntity);
        var text = (TextEntity)row.Item!;
        var project = screen.ViewModel.Project;
        var color = text.Color.Value;
        var steps = UndoCounts.StepsOf(screen.UndoManager);
        var hash = ProjectStateHash.ComputeWithoutSelection(project);

        screen.Select(row);

        var box = screen.Editor.GetVisualDescendants().OfType<SelectorColor>().Single(selector => selector.DataContext == text.Color);
        Assert.True(box.IsEffectivelyVisible);
        Assert.Equal(color, text.Color.Value);
        Assert.Equal(steps, UndoCounts.StepsOf(screen.UndoManager));
        Assert.Equal(hash, ProjectStateHash.ComputeWithoutSelection(project));
    }
}
