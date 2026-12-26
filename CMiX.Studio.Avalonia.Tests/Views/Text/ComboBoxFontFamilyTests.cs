// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Text;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Text;

public class ComboBoxFontFamilyTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly ControlFactory factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
    private readonly GenericValue<string> fontFamily;

    public ComboBoxFontFamilyTests()
    {
        fontFamily = Create<TextEntity>().FontFamily;
    }

    public void Dispose() => windows.Dispose();

    private T Create<T>() => (T)factory.Create(typeof(T));

    private void Show(Control control)
    {
        windows.Add(new Window { Content = control, Width = 400, Height = 200 }).Show();
        TestServiceProviderFactory.Pump();
    }

    private ComboBoxFontFamily ShowEditor(GenericValue<string> value)
    {
        var editor = new ComboBoxFontFamily { Value = value };
        Show(editor);
        return editor;
    }

    private static ComboBox BoxOf(ComboBoxFontFamily editor) =>
        editor.GetVisualDescendants().OfType<ComboBox>().Single();

    private static string? ShownCaption(ComboBoxFontFamily editor) =>
        editor.GetVisualDescendants().OfType<ContentCaptioned>().Single().Caption;

    private static FontFamily FontOtherThan(string name) =>
        FontFamilies.SortedByName.First(font => font.Name != name);

    [AvaloniaFact]
    public void Show_AFontFamily_ListsTheSortedFamilies()
    {
        var box = BoxOf(ShowEditor(fontFamily));

        Assert.Equal(FontFamilies.SortedByName, box.Items.Cast<FontFamily>());
    }

    [AvaloniaFact]
    public void Show_AFontFamily_SelectsTheValueAndKeepsIt()
    {
        var font = FontOtherThan(fontFamily.Value);
        fontFamily.Value = font.Name;

        var box = BoxOf(ShowEditor(fontFamily));

        Assert.Equal(font, box.SelectedItem);
        Assert.Equal(font.Name, fontFamily.Value);
    }

    [AvaloniaFact]
    public void Pick_AnotherFamily_WritesTheValue()
    {
        var box = BoxOf(ShowEditor(fontFamily));
        var picked = FontOtherThan(fontFamily.Value);

        box.SelectedItem = picked;

        Assert.Equal(picked.Name, fontFamily.Value);
    }

    [AvaloniaFact]
    public void Value_ChangedInTheModel_MovesTheSelection()
    {
        var box = BoxOf(ShowEditor(fontFamily));
        var font = FontOtherThan(fontFamily.Value);

        fontFamily.Value = font.Name;
        TestServiceProviderFactory.Pump();

        Assert.Equal(font, box.SelectedItem);
    }

    [AvaloniaFact]
    public void Value_SetToNull_ClearsTheSelectionAndKeepsTheValue()
    {
        var font = FontOtherThan(fontFamily.Value);
        fontFamily.Value = font.Name;
        var editor = ShowEditor(fontFamily);

        editor.Value = null;
        TestServiceProviderFactory.Pump();

        Assert.Null(BoxOf(editor).SelectedItem);
        Assert.Equal(font.Name, fontFamily.Value);
    }

    [AvaloniaFact]
    public void Reset_AChangedValue_GivesTheDefault()
    {
        var original = fontFamily.Value;
        var editor = ShowEditor(fontFamily);
        fontFamily.Value = FontOtherThan(original).Name;

        editor.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single().ResetCommand!.Execute(null);
        TestServiceProviderFactory.Pump();

        Assert.Equal(original, fontFamily.Value);
    }

    [AvaloniaFact]
    public void Caption_NotSet_IsTheLabelOfEachFontFamily()
    {
        Assert.Equal("Font Family", ShownCaption(ShowEditor(fontFamily)));
        Assert.Equal("Font Family", ShownCaption(ShowEditor(Create<Text3DSettings>().FontFamily)));
        Assert.Equal("Font Family", ShownCaption(ShowEditor(Create<TypeWriter>().FontFamily)));
    }

    [AvaloniaFact]
    public void Show_TheThreeTextViews_EachHasTheRowOfItsFontFamily()
    {
        var text = Create<TextEntity>();
        var text3D = Create<Text3DSettings>();
        var typeWriter = Create<TypeWriter>();

        AssertRow(new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = text }, text.FontFamily);
        AssertRow(new CMiX.Studio.Avalonia.Views.Text3DSettings { DataContext = text3D }, text3D.FontFamily);
        AssertRow(new CMiX.Studio.Avalonia.Views.TypeWriter { DataContext = typeWriter }, typeWriter.FontFamily);
    }

    private void AssertRow(Control view, GenericValue<string> value)
    {
        Show(view);

        var row = view.GetVisualDescendants().OfType<ComboBoxFontFamily>().Single();
        Assert.Same(value, row.Value);
    }
}
