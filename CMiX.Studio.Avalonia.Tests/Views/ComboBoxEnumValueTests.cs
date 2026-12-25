// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Positioning;
using CMiX.UI.Search;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using SetAlpha = CMiX.Core.Texturing.Filters.SetAlpha;

namespace CMiX.Studio.Avalonia.Tests.Views;

// SetAlpha has two values of two enums: Read and AlphaBlend.
public class ComboBoxEnumValueTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly SetAlpha filter = (SetAlpha)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SetAlpha));

    public void Dispose() => windows.Dispose();

    private void Show(Control control)
    {
        windows.Add(new Window { Content = control, Width = 400, Height = 200 }).Show();
        TestServiceProviderFactory.Pump();
    }

    private ComboBoxEnumValue ShowEditor(IControl value)
    {
        var editor = new ComboBoxEnumValue { Value = value };
        Show(editor);
        return editor;
    }

    private static ComboBoxCaptioned CaptionedBoxOf(ComboBoxEnumValue editor) =>
        editor.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single();

    private static ComboBox BoxOf(ComboBoxEnumValue editor) =>
        editor.GetVisualDescendants().OfType<ComboBox>().Single();

    private static string? ShownCaption(ComboBoxEnumValue editor) =>
        editor.GetVisualDescendants().OfType<ContentCaptioned>().Single().Caption;

    private static T OtherThan<T>(T value) where T : struct, Enum =>
        Enum.GetValues<T>().First(other => !other.Equals(value));

    [AvaloniaFact]
    public void Show_AnEnumValue_ListsEveryMemberAndSelectsTheValue()
    {
        filter.Read.Value = OtherThan(filter.Read.Value);

        var box = BoxOf(ShowEditor(filter.Read));

        Assert.Equal(Enum.GetValues<Read>(), box.Items.Cast<Read>());
        Assert.Equal(filter.Read.Value, box.SelectedItem);
    }

    [AvaloniaFact]
    public void Show_AnEnumValue_KeepsTheTemplateWithTheDisplayName()
    {
        var combo = CaptionedBoxOf(ShowEditor(filter.Read));

        Assert.Same(combo.FindResource("DataTemplateEnumName"), combo.ItemTemplate);
    }

    [AvaloniaFact]
    public void Pick_AnotherMember_WritesTheValue()
    {
        var box = BoxOf(ShowEditor(filter.Read));
        var picked = OtherThan(filter.Read.Value);

        box.SelectedItem = picked;

        Assert.Equal(picked, filter.Read.Value);
    }

    [AvaloniaFact]
    public void Value_ChangedInTheModel_MovesTheSelection()
    {
        var box = BoxOf(ShowEditor(filter.Read));

        filter.Read.Value = OtherThan(filter.Read.Value);
        TestServiceProviderFactory.Pump();

        Assert.Equal(filter.Read.Value, box.SelectedItem);
    }

    [AvaloniaFact]
    public void Value_OfAnotherEnum_ChangesTheListAndKeepsBothValues()
    {
        filter.Read.Value = Enum.GetValues<Read>().Last();
        filter.AlphaBlend.Value = Enum.GetValues<AlphaBlend>().Last();
        var editor = ShowEditor(filter.Read);

        editor.Value = filter.AlphaBlend;
        TestServiceProviderFactory.Pump();

        Assert.Equal(Enum.GetValues<AlphaBlend>(), BoxOf(editor).Items.Cast<AlphaBlend>());
        Assert.Equal(Enum.GetValues<AlphaBlend>().Last(), BoxOf(editor).SelectedItem);
        Assert.Equal(Enum.GetValues<AlphaBlend>().Last(), filter.AlphaBlend.Value);
        Assert.Equal(Enum.GetValues<Read>().Last(), filter.Read.Value);
        Assert.Equal("Alpha Blend", ShownCaption(editor));
    }

    [AvaloniaFact]
    public void Value_SetToNull_EmptiesTheListAndKeepsTheValue()
    {
        var read = OtherThan(filter.Read.Value);
        filter.Read.Value = read;
        var editor = ShowEditor(filter.Read);

        editor.Value = null;
        TestServiceProviderFactory.Pump();

        Assert.Empty(BoxOf(editor).Items);
        Assert.Equal(read, filter.Read.Value);
    }

    [AvaloniaFact]
    public void Caption_NotSet_IsTheLabelOfTheValue()
    {
        Assert.Equal("Alpha Blend", ShownCaption(ShowEditor(filter.AlphaBlend)));
    }

    [AvaloniaFact]
    public void Caption_Written_WinsAndKeepsTheLabelOfTheValue()
    {
        var editor = new ComboBoxEnumValue { Caption = "Other", Value = filter.AlphaBlend };

        Show(editor);

        Assert.Equal("Other", ShownCaption(editor));
        Assert.Equal("Alpha Blend", filter.AlphaBlend.Label);
    }

    [AvaloniaFact]
    public void Reset_AChangedValue_GivesTheDefault()
    {
        var original = filter.Read.Value;
        var editor = ShowEditor(filter.Read);
        filter.Read.Value = OtherThan(original);

        CaptionedBoxOf(editor).ResetCommand!.Execute(null);
        TestServiceProviderFactory.Pump();

        Assert.Equal(original, filter.Read.Value);
        Assert.Equal(original, BoxOf(editor).SelectedItem);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsSearchable_SetOnTheEditor_ReachesTheComboBox(bool isSearchable)
    {
        var editor = new ComboBoxEnumValue { IsSearchable = isSearchable, Value = filter.Read };

        Show(editor);

        Assert.Equal(isSearchable, ComboBoxSearch.GetIsSearchable(BoxOf(editor)));
    }

    [AvaloniaFact]
    public void Position_InAStitchedColumn_ReachesTheComboBox()
    {
        var top = new ComboBoxEnumValue { Value = filter.Read };
        var bottom = new ComboBoxEnumValue { Value = filter.AlphaBlend };

        Show(new StackPanelPositioned { Children = { top, bottom } });

        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(BoxOf(top)));
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(BoxOf(bottom)));
    }
}
