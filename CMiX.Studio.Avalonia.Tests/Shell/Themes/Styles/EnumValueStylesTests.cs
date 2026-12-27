// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Materials;
using CMiX.Core.Text;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Search;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Themes.Styles;

// A list of enum values shows each name with spaces. A list of other items does not change.
public class EnumValueStylesTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private void Show(Control control)
    {
        windows.Add(new Window { Content = control, Width = 400, Height = 600 }).Show();
        TestServiceProviderFactory.Pump();
    }

    private ComboBox ShowComboBox(ComboBoxCaptioned comboBox)
    {
        Show(comboBox);
        return comboBox.GetVisualDescendants().OfType<ComboBox>().Single();
    }

    private static void Open(ComboBox box)
    {
        box.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
    }

    private static Visual PopupOf(ComboBox box) => box.GetVisualDescendants().OfType<Popup>().Single().Child!;

    private static TextBlock TextOf(Visual part) => part.GetVisualDescendants().OfType<TextBlock>().Single();

    private static TextBlock ClosedText(ComboBox box) =>
        TextOf(box.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "toggle"));

    private static TextBlock EntryText(ComboBox box, object item) => TextOf(box.ContainerFromItem(item)!);

    [AvaloniaFact]
    public void Show_AComboBoxOfBlendModes_ShowsTheNameWithSpacesInTheBoxAndInTheList()
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = BlendModeOrder.All, SelectedItem = BlendMode.ColorBurn });

        Assert.Equal("Color Burn", ClosedText(box).Text);

        Open(box);
        Assert.Equal("Color Burn", EntryText(box, BlendMode.ColorBurn).Text);
        Assert.Equal("Soft Light", EntryText(box, BlendMode.SoftLight).Text);
    }

    [AvaloniaFact]
    public void Show_AComboBoxOfBlendModes_KeepsThePaddingOfATextPart()
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = BlendModeOrder.All, SelectedItem = BlendMode.ColorBurn });
        var padding = (Thickness)Application.Current!.FindResource("PaddingText")!;

        Open(box);

        Assert.Equal(padding, ClosedText(box).Padding);
        Assert.Equal(padding, EntryText(box, BlendMode.ColorBurn).Padding);
    }

    [AvaloniaFact]
    public void Show_AComboBoxOfTexts_KeepsEachText()
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = new[] { "ColorBurn", "Arial" }, SelectedItem = "ColorBurn" });

        Assert.Equal("ColorBurn", ClosedText(box).Text);

        Open(box);
        Assert.Equal("ColorBurn", EntryText(box, "ColorBurn").Text);
    }

    [AvaloniaFact]
    public void Show_AListBoxOfAnEnum_ShowsTheNamesWithSpaces()
    {
        var list = new ListBoxCaptioned { ItemsSource = Enum.GetValues<TransparencyType>() };
        Show(list);

        var texts = list.GetVisualDescendants().OfType<ListBoxItem>().Select(item => TextOf(item).Text);

        Assert.Equal(["Blend", "Cut Off"], texts);
    }

    [AvaloniaTheory]
    [InlineData("color b")]
    [InlineData("colorburn")]
    public void Search_TheNameWithOrWithoutASpace_KeepsOnlyColorBurn(string text)
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = BlendModeOrder.All, IsSearchable = true });
        Open(box);

        PopupOf(box).GetVisualDescendants().OfType<TextBoxSearch>().Single().Text = text;
        TestServiceProviderFactory.Pump();

        var shown = BlendModeOrder.All.Where(mode => box.ContainerFromItem(mode)!.IsVisible);
        Assert.Equal([BlendMode.ColorBurn], shown);
    }

    [AvaloniaTheory]
    [InlineData(TransferCurve.SRgb, "sRGB")]
    [InlineData(LomographKind.BlackWhite, "Black & White")]
    public void Show_AComboBoxOfAValueWithADescription_ShowsTheDescriptionInTheBoxAndInTheList(Enum value, string expected)
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = Enum.GetValues(value.GetType()), SelectedItem = value });

        Assert.Equal(expected, ClosedText(box).Text);
        Assert.IsNotType<AccessText>(ClosedText(box));

        Open(box);
        Assert.Equal(expected, EntryText(box, value).Text);
        Assert.IsNotType<AccessText>(EntryText(box, value));
    }

    [AvaloniaTheory]
    [InlineData(TransferCurve.SRgb, "srgb")]
    [InlineData(BlendMode.PNormA, "p-norm")]
    [InlineData(BlendMode.PNormA, "pnorm")]
    [InlineData(Read.OklabL, "oklab lightness")]
    public void Search_TheDescriptionOrTheName_KeepsOnlyThatValue(Enum value, string text)
    {
        var values = Enum.GetValues(value.GetType());
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = values, IsSearchable = true });
        Open(box);

        PopupOf(box).GetVisualDescendants().OfType<TextBoxSearch>().Single().Text = text;
        TestServiceProviderFactory.Pump();

        var shown = values.Cast<Enum>().Where(item => box.ContainerFromItem(item)!.IsVisible);
        Assert.Equal([value], shown);
    }

    private static readonly Dictionary<string, string> Words = new()
    {
        ["Color Burn"] = "颜色加深",
        ["BlendMode|Screen"] = "滤色",
        ["Screen"] = "屏幕",
        ["Blend"] = "混合",
        ["Center"] = "居中",
        ["TextAnchor|Center"] = "中心",
    };

    // The text changes at once, and English comes back.
    private static void AssertInTwoLanguages(string english, string chinese, Func<string?> shown)
    {
        Assert.Equal(english, shown());
        LanguageScope.Run(Words, () =>
        {
            TestServiceProviderFactory.Pump();
            Assert.Equal(chinese, shown());
        });
        TestServiceProviderFactory.Pump();
        Assert.Equal(english, shown());
    }

    private static ItemsControl ListOf(Control control) => control.GetVisualDescendants().OfType<ListBox>().Single();

    [AvaloniaTheory]
    [InlineData(BlendMode.ColorBurn, "Color Burn", "颜色加深")]
    [InlineData(BlendMode.Screen, "Screen", "滤色")]
    [InlineData(AlphaBlend.Screen, "Screen", "屏幕")]
    [InlineData(BlendMode.PNormA, "P-Norm A", "P-Norm A")]
    public void Name_OfAComboBox_FollowsTheLanguageInTheBoxAndInTheList(Enum value, string english, string chinese)
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = Enum.GetValues(value.GetType()), SelectedItem = value });
        AssertInTwoLanguages(english, chinese, () => ClosedText(box).Text);

        Open(box);
        box.ScrollIntoView(value);
        TestServiceProviderFactory.Pump();
        AssertInTwoLanguages(english, chinese, () => EntryText(box, value).Text);
    }

    [AvaloniaTheory]
    [InlineData(TransparencyType.Blend, "Blend", "混合")]
    [InlineData(TransparencyType.CutOff, "Cut Off", "Cut Off")]
    public void Name_OfAListBox_FollowsTheLanguage(TransparencyType value, string english, string chinese)
    {
        var list = new ListBoxCaptioned { ItemsSource = Enum.GetValues<TransparencyType>() };
        Show(list);

        AssertInTwoLanguages(english, chinese, () => TextOf(ListOf(list).ContainerFromItem(value)!).Text);
    }

    [AvaloniaFact]
    public void Tooltip_OfAnIcon_FollowsTheLanguage()
    {
        var list = new ListBoxCaptioned { ItemsSource = Enum.GetValues<TextHorizontalAlignment>() };
        list.ItemTemplate = (IDataTemplate)Application.Current!.FindResource("DataTemplateEnumIcon")!;
        Show(list);

        string? TipOf(TextHorizontalAlignment value) =>
            ToolTip.GetTip(ListOf(list).ContainerFromItem(value)!.GetVisualDescendants().OfType<AppIcon>().Single()) as string;

        AssertInTwoLanguages("Center", "居中", () => TipOf(TextHorizontalAlignment.Center));
        AssertInTwoLanguages("Left", "Left", () => TipOf(TextHorizontalAlignment.Left));
    }

    [AvaloniaFact]
    public void Name_WithAnIcon_FollowsTheLanguageInTheBoxAndInTheList()
    {
        var comboBox = new ComboBoxCaptioned { ItemsSource = Enum.GetValues<TextAnchor>(), SelectedItem = TextAnchor.Center };
        comboBox.ItemTemplate = (IDataTemplate)Application.Current!.FindResource("DataTemplateEnumIconName")!;
        var box = ShowComboBox(comboBox);
        AssertInTwoLanguages("Center", "中心", () => ClosedText(box).Text);

        Open(box);
        AssertInTwoLanguages("Center", "中心", () => EntryText(box, TextAnchor.Center).Text);
    }

    private void SearchAndPickColorBurn(string text)
    {
        var box = ShowComboBox(new ComboBoxCaptioned { ItemsSource = BlendModeOrder.All, SelectedItem = BlendMode.Normal, IsSearchable = true });
        Open(box);
        var search = PopupOf(box).GetVisualDescendants().OfType<TextBoxSearch>().Single();

        search.Text = text;
        TestServiceProviderFactory.Pump();
        Assert.True(box.ContainerFromItem(BlendMode.ColorBurn)!.IsVisible);
        Assert.False(box.ContainerFromItem(BlendMode.Screen)!.IsVisible);

        search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        TestServiceProviderFactory.Pump();
        Assert.Equal(BlendMode.ColorBurn, box.SelectedItem);
        Assert.False(box.IsDropDownOpen);
    }

    // Color Burn is the first of the Burn modes in the list.
    [AvaloniaTheory]
    [InlineData("burn")]
    [InlineData("颜色加深")]
    public void Search_InChinese_FindsBothLanguagesAndEnterPicks(string text)
    {
        LanguageScope.Run(Words, () => SearchAndPickColorBurn(text));
    }

    [AvaloniaFact]
    public void Search_InEnglish_EnterPicksTheFirstBurnMode()
    {
        SearchAndPickColorBurn("burn");
    }
}
