// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Vectors;

using Parts = CMiX.UI.Tests.Support.Parts;

// The lowest value of the two fields.
public class EditorInteger2Tests
{
    private sealed class Vector
    {
        public NumberValue X { get; } = new(3);
        public NumberValue Y { get; } = new(3);
    }

    private static (Window Window, EditorInteger2 Editor, List<DragValueInteger> Fields) Show(EditorInteger2 editor)
    {
        editor.DataContext = new Vector();
        var window = TestWindow.ShowWithoutClips(editor, 300, 100);
        return (window, editor, editor.GetVisualDescendants().OfType<DragValueInteger>().ToList());
    }

    [AvaloniaFact]
    public void Minimum_Default_IsTheOneOfDragValue()
    {
        var expected = new DragValue().Minimum;

        var (_, editor, fields) = Show(new EditorInteger2());

        Assert.Equal(expected, editor.Minimum);
        Assert.Equal([expected, expected], fields.Select(field => field.Minimum));
    }

    [AvaloniaFact]
    public void Minimum_SetOnTheEditor_IsTheOneOfTheTwoFields()
    {
        var (_, editor, fields) = Show(new EditorInteger2 { Minimum = 1 });
        Assert.Equal([1, 1], fields.Select(field => field.Minimum));

        editor.Minimum = 2;

        Assert.Equal([2, 2], fields.Select(field => field.Minimum));
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Drag_BelowTheMinimum_StopsAtIt(int index)
    {
        var (window, _, fields) = Show(new EditorInteger2 { Minimum = 1 });
        var start = PointerInput.CenterOf(window, fields[index]);

        PointerInput.Drag(window, start, start - new Point(20, 0), start - new Point(60, 0));

        Assert.Equal(1, ((NumberValue)fields[index].DataContext!).Value);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Wheel_BelowTheMinimum_StopsAtIt(int index)
    {
        var (window, _, fields) = Show(new EditorInteger2 { Minimum = 1 });

        for (var i = 0; i < 5; i++)
            PointerInput.Wheel(window, PointerInput.CenterOf(window, fields[index]), new global::Avalonia.Vector(0, -1), RawInputModifiers.Control);

        Assert.Equal(1, ((NumberValue)fields[index].DataContext!).Value);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Paste_BelowTheMinimum_StopsAtIt(int index)
    {
        var (_, _, fields) = Show(new EditorInteger2 { Minimum = 1 });

        ((IValueText)fields[index]).PasteValueText("-5");

        Assert.Equal(1, ((NumberValue)fields[index].DataContext!).Value);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Edit_ANumberBelowTheMinimum_StopsAtIt(int index)
    {
        var (_, _, fields) = Show(new EditorInteger2 { Minimum = 1 });
        fields[index].IsEditing = true;
        Dispatcher.UIThread.RunJobs();

        Parts.Find<TextBox>(fields[index], "PART_TextBox").Text = "-5";
        Parts.Find<NumericInput>(fields[index], "numericInput").Commit();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, ((NumberValue)fields[index].DataContext!).Value);
    }
}
