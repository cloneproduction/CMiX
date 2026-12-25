// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Vectors;

// The DataContext of a drag of a vector editor is the value it edits, so a drag belongs to that value.
public class EditorVectorTests
{
    private sealed class Vector
    {
        public Field X { get; } = new();
        public Field Y { get; } = new();
        public Field Z { get; } = new();
    }

    private sealed class Field
    {
        public double Value { get; set; }
    }

    [AvaloniaFact]
    public void Caption_OfAVector3_NamesEachRowWithNoSpaceBefore()
    {
        var editor = new EditorVector3 { Caption = "Position", DataContext = new Vector(), Width = 200 };
        TestWindow.Show(editor, 300, 100);
        Dispatcher.UIThread.RunJobs();

        var drags = editor.GetVisualDescendants().OfType<DragValue>().ToList();

        Assert.Equal(["Position X", "Y", "Z"], drags.Select(drag => drag.Caption));
        Assert.Equal([null, "Position Y", "Position Z"], drags.Select(ControlTitle.GetText));
    }

    [AvaloniaFact]
    public void Show_AnInteger2_GivesEachDragItsOwnValueAsDataContext()
    {
        var vector = new Vector();
        var editor = new EditorInteger2 { DataContext = vector, Width = 200 };
        TestWindow.Show(editor, 300, 100);
        Dispatcher.UIThread.RunJobs();

        var drags = editor.GetVisualDescendants().OfType<DragValueInteger>().ToList();

        Assert.Equal(2, drags.Count);
        Assert.Same(vector.X, drags[0].DataContext);
        Assert.Same(vector.Y, drags[1].DataContext);
    }

    [AvaloniaFact]
    public void Show_AVector2_GivesEachDragItsOwnValueAsDataContext()
    {
        var vector = new Vector();
        var editor = new EditorVector2 { DataContext = vector, Width = 200 };
        TestWindow.Show(editor, 300, 100);
        Dispatcher.UIThread.RunJobs();

        var drags = editor.GetVisualDescendants().OfType<DragValue>().ToList();

        Assert.Equal(2, drags.Count);
        Assert.Same(vector.X, drags[0].DataContext);
        Assert.Same(vector.Y, drags[1].DataContext);
    }
}
