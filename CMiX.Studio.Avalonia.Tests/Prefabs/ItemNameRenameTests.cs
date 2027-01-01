// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.Core.Compositing;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Language;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

// A rename box with the shown name of a real item. The project gets only a name that the user typed.
public sealed class ItemNameRenameTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly UndoManager undo;
    private readonly Layer layer;
    private readonly TextBoxEditable box;
    private readonly Button other = new() { Content = "other" };
    private readonly Window window;

    public ItemNameRenameTests()
    {
        var provider = TestServiceProviderFactory.Create();
        undo = provider.GetRequiredService<UndoManager>();
        var stack = provider.GetRequiredService<Project>().CompositionManager;
        stack.Edits.AddItem(typeof(Layer));
        layer = (Layer)stack.ManagerData.Items[^1];

        box = new TextBoxEditable { DataContext = layer };
        box.Bind(TextBoxEditable.TextProperty, new Binding("Name.Value", BindingMode.TwoWay));
        box.Bind(TextBoxEditable.ShownTextProperty, (IBinding)new ItemNameExtension().ProvideValue(null!));
        window = windows.Add(new Window { Content = new StackPanel { Children = { box, other } }, Width = 400, Height = 200 });
        window.Show();
        TestServiceProviderFactory.Pump();
    }

    public void Dispose() => windows.Dispose();

    private TextBox Input => box.FindControl<TextBox>("inputValue")!;

    private string? Shown => box.FindControl<TextBlock>("textDisplay")!.Text;

    private static string Word => UiText.Of("Scene");

    private void StartRename()
    {
        box.IsEditing = true;
        TestServiceProviderFactory.Pump();
    }

    private void EndRename(string end)
    {
        if (end == "Enter")
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        else if (end == "Tab")
            window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        else if (end == "Press outside")
            PointerInput.Click(window, other, MouseButton.Left);
        else
            other.Focus();

        TestServiceProviderFactory.Pump();
        Assert.False(box.IsEditing);
    }

    [AvaloniaTheory]
    [InlineData("Enter")]
    [InlineData("Tab")]
    [InlineData("Press outside")]
    [InlineData("Lost focus")]
    public void Rename_WithNoChangeInChinese_KeepsTheNameAndAddsNoUndoStep(string end)
    {
        var name = layer.Name.Value;
        var steps = undo.StepCount;

        LanguageScope.RunInChinese(() =>
        {
            Assert.NotEqual("Scene", Word);
            for (var i = 0; i < 2; i++)
            {
                StartRename();
                Assert.Equal(Word, Input.Text);
                EndRename(end);

                Assert.Equal("Scene", name);
                Assert.Equal(name, layer.Name.Value);
                Assert.Equal(steps, undo.StepCount);
                Assert.Equal(Word, Shown);
            }
        });

        Assert.Equal("Scene", Shown);
    }

    [AvaloniaFact]
    public void Rename_WithAChangeOfTheLanguageInBetween_KeepsTheNameAndAddsNoUndoStep()
    {
        var steps = undo.StepCount;

        for (var i = 0; i < 2; i++)
        {
            StartRename();
            LanguageScope.RunInChinese(() =>
            {
                Assert.Equal("Scene", Input.Text);
                EndRename("Enter");
                Assert.Equal(Word, Shown);
                StartRename();
            });
            EndRename("Enter");

            Assert.Equal("Scene", Shown);
            Assert.Equal("Scene", layer.Name.Value);
            Assert.Equal(steps, undo.StepCount);
        }
    }

    // The word that the user types is a typed name: it stays the same in English.
    [AvaloniaFact]
    public void Rename_ToTheChineseWord_WritesItAsOneUndoStep()
    {
        var word = "";
        LanguageScope.RunInChinese(() => word = Word);
        var steps = undo.StepCount;

        StartRename();
        Input.Text = word;
        EndRename("Enter");

        Assert.Equal(word, layer.Name.Value);
        Assert.Equal(word, Shown);
        Assert.Equal(steps + 1, undo.StepCount);

        undo.Undo();
        Assert.Equal("Scene", layer.Name.Value);
        LanguageScope.RunInChinese(() => Assert.Equal(word, Shown));
        Assert.Equal("Scene", Shown);
    }

    [AvaloniaFact]
    public void Rename_InChineseToANewName_ShowsItInTheTwoLanguages()
    {
        LanguageScope.RunInChinese(() =>
        {
            StartRename();
            Input.Text = "背景";
            EndRename("Enter");
            Assert.Equal("背景", Shown);
        });

        Assert.Equal("背景", layer.Name.Value);
        Assert.Equal("背景", Shown);
    }
}
