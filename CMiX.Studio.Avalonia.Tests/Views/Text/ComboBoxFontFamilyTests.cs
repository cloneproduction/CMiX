// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
using CMiX.UI.Search;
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

    private ComboBox OpenList()
    {
        var box = BoxOf(ShowEditor(fontFamily));
        box.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
        return box;
    }

    private static TextBoxSearch SearchFieldOf(ComboBox box) =>
        box.GetVisualDescendants().OfType<Popup>().Single().Child!.GetVisualDescendants().OfType<TextBoxSearch>().Single();

    private static void Search(ComboBox box, string text)
    {
        SearchFieldOf(box).Text = text;
        TestServiceProviderFactory.Pump();
    }

    private static List<string> ShownFonts(ComboBox box) =>
        Enumerable.Range(0, box.ItemCount)
            .Where(index => box.ContainerFromIndex(index)!.IsVisible)
            .Select(index => FontFamilies.SortedByName[index].Name)
            .ToList();

    private static List<string> FontsThatHold(string text) =>
        FontFamilies.SortedByName.Select(font => font.Name)
            .Where(name => name.Contains(text, StringComparison.OrdinalIgnoreCase))
            .ToList();

    [AvaloniaFact]
    public void Open_TheList_ShowsTheSearchFieldAndEveryFont()
    {
        var box = OpenList();

        Assert.True(SearchFieldOf(box).IsVisible);
        Assert.Equal(FontFamilies.SortedByName.Select(font => font.Name), ShownFonts(box));
    }

    [AvaloniaTheory]
    [InlineData("hel")]
    [InlineData("AR")]
    public void Search_AText_LeavesOnlyTheFontsThatHoldItInTheirName(string text)
    {
        var box = OpenList();

        Search(box, text);

        Assert.Equal(FontsThatHold(text), ShownFonts(box));
    }

    [AvaloniaFact]
    public void Search_TwoTextsThenNone_ShowsTheFontsOfEachText()
    {
        var box = OpenList();
        var first = FontFamilies.SortedByName[0].Name.ToUpperInvariant();
        var last = FontFamilies.SortedByName[^1].Name.ToLowerInvariant();

        Search(box, first);
        Assert.Equal(FontsThatHold(first), ShownFonts(box));

        Search(box, last);
        Assert.Equal(FontsThatHold(last), ShownFonts(box));

        Search(box, "");
        Assert.Equal(FontFamilies.SortedByName.Select(font => font.Name), ShownFonts(box));
    }

    [AvaloniaFact]
    public void Search_ThenEnter_WritesTheFontTwice()
    {
        var box = OpenList();
        foreach (var font in new[] { FontFamilies.SortedByName[^1], FontFamilies.SortedByName[0] })
        {
            box.IsDropDownOpen = true;
            Search(box, font.Name);
            var picked = ShownFonts(box)[0];

            SearchFieldOf(box).RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = Key.Enter });

            Assert.Equal(picked, fontFamily.Value);
            Assert.False(box.IsDropDownOpen);
        }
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
