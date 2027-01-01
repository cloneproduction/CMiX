// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Modes;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.ComponentModel;
using Xunit;

namespace CMiX.UI.Tests.Modes;

// The typed text of a TextBox with TextEdit.Text goes to the source only on a commit. A cancel puts back the old text.
public class TextEditTests
{
    private sealed class Model : ObservableObject
    {
        private string _name = "First";

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }
    }

    private sealed class Scene
    {
        public Model Model { get; } = new();
        public TextBox Box { get; } = new() { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
        public Border Other { get; } = new()
        {
            Width = 100,
            Height = 30,
            Background = Brushes.Gray,
            ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Other" } } },
        };
        public Window Window { get; }

        public Scene()
        {
            Box.Bind(TextEdit.TextProperty, new Binding(nameof(Model.Name)) { Source = Model });
            Window = TestWindow.ShowWithoutClips(new StackPanel { Children = { Box, Other } }, 400, 200);
        }

        public void Type(string text)
        {
            Box.Focus();
            Dispatcher.UIThread.RunJobs();
            Box.SelectAll();
            KeyInput.TypeOnFocus(Box, text);
        }
    }

    [AvaloniaFact]
    public void Type_InTheBox_LeavesTheSource()
    {
        var scene = new Scene();

        scene.Type("Second");

        Assert.Equal("Second", scene.Box.Text);
        Assert.Equal("First", scene.Model.Name);
    }

    [AvaloniaFact]
    public void Enter_AfterTyping_CommitsTheTextAndEndsTheFocus()
    {
        var scene = new Scene();
        scene.Type("Second");

        KeyInput.Press(scene.Box, Key.Enter);

        Assert.Equal("Second", scene.Model.Name);
        Assert.Equal("Second", scene.Box.Text);
        Assert.False(scene.Box.IsKeyboardFocusWithin);
    }

    [AvaloniaTheory]
    [InlineData(false, "First")]
    [InlineData(true, "Second")]
    public void Undo_InTheNextEdit_GivesNoTextOfTheItemBefore(bool isOfAnotherItem, string expected)
    {
        var scene = new Scene();
        scene.Box.DataContext = "item 1";
        scene.Type("Typed");
        KeyInput.Press(scene.Box, Key.Enter);
        scene.Model.Name = "Second";
        if (isOfAnotherItem)
            scene.Box.DataContext = "item 2";

        scene.Box.Focus();
        for (var i = 0; i < 5; i++)
            scene.Box.Undo();

        Assert.True(scene.Box.IsUndoEnabled);
        Assert.Equal(expected, scene.Box.Text);
    }

    [AvaloniaFact]
    public void LeftPress_Outside_CommitsTheText()
    {
        var scene = new Scene();
        scene.Type("Second");

        PointerInput.Click(scene.Window, scene.Other, MouseButton.Left);

        Assert.Equal("Second", scene.Model.Name);
        Assert.False(scene.Box.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Escape_AfterTyping_PutsBackTheOldTextAndLeavesTheSource()
    {
        var scene = new Scene();
        scene.Type("Second");

        KeyInput.Press(scene.Box, Key.Escape);

        Assert.Equal("First", scene.Box.Text);
        Assert.Equal("First", scene.Model.Name);
        Assert.False(scene.Box.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Escape_AfterTheSourceChangedDuringTheEdit_ShowsTheNewSource()
    {
        var scene = new Scene();
        scene.Type("Second");
        scene.Model.Name = "Third";

        KeyInput.Press(scene.Box, Key.Escape);

        Assert.Equal("Third", scene.Box.Text);
        Assert.Equal("Third", scene.Model.Name);
    }

    [AvaloniaFact]
    public void RightPress_Outside_PutsBackTheOldTextEndsTheFocusAndOpensNoMenu()
    {
        var scene = new Scene();
        scene.Type("Second");

        PointerInput.Click(scene.Window, scene.Other, MouseButton.Right);

        Assert.Equal("First", scene.Box.Text);
        Assert.Equal("First", scene.Model.Name);
        Assert.False(scene.Box.IsKeyboardFocusWithin);
        Assert.False(scene.Other.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void Source_ChangedOutsideAnEdit_ShowsInTheBox()
    {
        var scene = new Scene();

        scene.Model.Name = "Third";

        Assert.Equal("Third", scene.Box.Text);
    }

    [AvaloniaFact]
    public void ShownText_SetAndCleared_ShowsItThenTheText()
    {
        var scene = new Scene();

        TextEdit.SetShownText(scene.Box, "第一");
        Assert.Equal("第一", scene.Box.Text);

        TextEdit.SetShownText(scene.Box, null);
        Assert.Equal("First", scene.Box.Text);
        Assert.Equal("First", scene.Model.Name);
    }

    // The source changes during the edit, as a rename on the other peer. The unchanged text does not write over it.
    [AvaloniaFact]
    public void Enter_WithAnUnchangedShownText_LeavesTheNewSource()
    {
        var scene = new Scene();
        TextEdit.SetShownText(scene.Box, "第一");
        scene.Box.Focus();
        scene.Model.Name = "Third";

        KeyInput.Press(scene.Box, Key.Enter);

        Assert.Equal("Third", scene.Model.Name);
    }

    [AvaloniaFact]
    public void Enter_AfterTypingOverAShownText_CommitsTheText()
    {
        var scene = new Scene();
        TextEdit.SetShownText(scene.Box, "第一");
        scene.Type("Second");

        KeyInput.Press(scene.Box, Key.Enter);

        Assert.Equal("Second", scene.Model.Name);
    }
}
