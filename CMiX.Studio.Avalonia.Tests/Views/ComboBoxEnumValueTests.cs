// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Hap.Playback;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Positioning;
using CMiX.UI.Search;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using LFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using SetAlpha = CMiX.Core.Texturing.Filters.SetAlpha;
using VideoPlayer = CMiX.Core.Texturing.Sources.VideoPlayer;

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

    // The editor is at the top of the window, so the open list has room below it.
    private ComboBoxEnumValue ShowOpenEditor(Read[] disabled)
    {
        var editor = new ComboBoxEnumValue { Value = filter.Read, DisabledItems = disabled, VerticalAlignment = VerticalAlignment.Top };
        Show(editor);
        Open(editor);
        return editor;
    }

    private static void Open(ComboBoxEnumValue editor)
    {
        BoxOf(editor).IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
    }

    private static Control EntryOf<T>(ComboBoxEnumValue editor, T value) where T : struct, Enum =>
        BoxOf(editor).ContainerFromIndex(Array.IndexOf(Enum.GetValues<T>(), value))!;

    // The headless mouse hit-tests the window, as a real click does, so it skips a disabled entry.
    private static void ClickEntry(ComboBoxEnumValue editor, Read value)
    {
        var window = (Window)TopLevel.GetTopLevel(editor)!;
        PointerInput.Click(window, window.CenterOf(EntryOf(editor, value)));
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void DisabledItems_TwoValues_GreysOutOnlyTheirEntries()
    {
        var editor = ShowOpenEditor([Read.Red, Read.Blue]);

        Assert.True(EntryOf(editor, Read.Luma).IsEnabled);
        Assert.False(EntryOf(editor, Read.Red).IsEnabled);
        Assert.True(EntryOf(editor, Read.Green).IsEnabled);
        Assert.False(EntryOf(editor, Read.Blue).IsEnabled);
        Assert.Contains(":disabled", EntryOf(editor, Read.Red).Classes);
    }

    [AvaloniaFact]
    public void Click_ADisabledEntry_KeepsTheValue()
    {
        filter.Read.Value = Read.Luma;
        var editor = ShowOpenEditor([Read.Red]);

        ClickEntry(editor, Read.Red);

        Assert.Equal(Read.Luma, filter.Read.Value);
    }

    [AvaloniaFact]
    public void Click_AnEnabledEntry_WritesTheValue()
    {
        filter.Read.Value = Read.Luma;
        var editor = ShowOpenEditor([Read.Red]);

        ClickEntry(editor, Read.Green);

        Assert.Equal(Read.Green, filter.Read.Value);
    }

    [AvaloniaFact]
    public void Pick_ADisabledValue_GoesBackToTheValue()
    {
        filter.Read.Value = Read.Luma;
        var editor = new ComboBoxEnumValue { Value = filter.Read, DisabledItems = new[] { Read.Red } };
        Show(editor);

        BoxOf(editor).SelectedItem = Read.Red;
        TestServiceProviderFactory.Pump();

        Assert.Equal(Read.Luma, filter.Read.Value);
        Assert.Equal(Read.Luma, BoxOf(editor).SelectedItem);
    }

    [AvaloniaFact]
    public void DisabledItems_BoundToThePlayModesNotTaken_FollowsTheMediaWhileOpen()
    {
        var player = (VideoPlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));
        var editor = new ComboBoxEnumValue { Value = player.PlayMode };
        editor.Bind(ComboBoxEnumValue.DisabledItemsProperty, new Binding(nameof(VideoPlayer.PlayModesNotTaken)) { Source = player });
        Show(editor);
        Open(editor);
        Assert.True(EntryOf(editor, PlayMode.PingPong).IsEnabled);

        player.AssetSelector.FilePath.Value = "clip.mp4";
        TestServiceProviderFactory.Pump();

        Assert.False(EntryOf(editor, PlayMode.PingPong).IsEnabled);
        Assert.False(EntryOf(editor, PlayMode.PlayOnceAndEject).IsEnabled);
        Assert.True(EntryOf(editor, PlayMode.Loop).IsEnabled);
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

    // A row of a view, and the value of the model that it edits.
    private sealed record EnumRow(ComboBoxCaptioned Row, dynamic Value)
    {
        public ComboBox Box => Row.GetVisualDescendants().OfType<ComboBox>().Single();
        public Enum[] Members => Enum.GetValues(((object)Value.Value).GetType()).Cast<Enum>().ToArray();
        public Enum OtherMember => Members.Last(member => !member.Equals((object)Value.Value));
        public string? ShownCaption => Row.GetVisualDescendants().OfType<ContentCaptioned>().Single()
            .GetVisualDescendants().OfType<TextBlock>().First().Text;
    }

    private EnumRow ShowRow(string caption)
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var layer = (Layer)factory.Create(typeof(Layer));
        var light = ((LightEntity)factory.Create(typeof(LightEntity))).Settings;
        var blur = (Blur)factory.Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)blur.ModulatorManager.SelectedItem;
        lfo.Easing.IsEnabled.Value = true;

        (Control View, IControl Value) shown = caption switch
        {
            "Channel" => (new SettingsComposableMask { DataContext = layer }, layer.Mask.MaskChannel),
            "Wave Type" => (new CMiX.Studio.Avalonia.Views.LFOModulator { DataContext = lfo }, lfo.WaveType),
            "Type" => (new CMiX.Studio.Avalonia.Views.LightSettings { DataContext = light }, light.Type),
            "Function" => (new CMiX.Studio.Avalonia.Views.Easing { DataContext = lfo.Easing }, lfo.Easing.Transition),
            "Mode" => (new CMiX.Studio.Avalonia.Views.Easing { DataContext = lfo.Easing }, lfo.Easing.Mode),
            _ => throw new ArgumentOutOfRangeException(nameof(caption)),
        };
        windows.Add(new Window { Content = shown.View, Width = 400, Height = 900 }).Show();
        TestServiceProviderFactory.Pump();
        var row = shown.View.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(combo => combo.Caption == caption);
        return new EnumRow(row, shown.Value);
    }

    [AvaloniaTheory]
    [InlineData("Channel", "通道")]
    [InlineData("Wave Type", "波形类型")]
    [InlineData("Type", "类型")]
    [InlineData("Function", "函数")]
    [InlineData("Mode", "模式")]
    public void Row_OfAView_ShowsItsCaptionInEachLanguage(string caption, string chinese)
    {
        var row = ShowRow(caption);

        Assert.Equal(caption, row.ShownCaption);
        LanguageScope.Run(new() { [caption] = chinese }, () => Assert.Equal(chinese, row.ShownCaption));
    }

    [AvaloniaTheory]
    [InlineData("Channel")]
    [InlineData("Wave Type")]
    [InlineData("Type")]
    [InlineData("Function")]
    [InlineData("Mode")]
    public void Row_OfAView_ShowsItsValueAndTheNameOfEveryMember(string caption)
    {
        var row = ShowRow(caption);
        Assert.Equal((object)row.Value.Value, row.Box.SelectedItem);

        row.Box.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        Assert.Equal(row.Members, row.Box.Items.Cast<Enum>());
        Assert.Equal(row.Members.Select(TypeDisplayName.OfValue), row.Members.Select((_, index) => EntryTextOf(row.Box, index)));
    }

    // The list makes only the entries in view, so it scrolls to the entry first.
    private static string? EntryTextOf(ComboBox box, int index)
    {
        box.ScrollIntoView(index);
        TestServiceProviderFactory.Pump();
        return box.ContainerFromIndex(index)!.GetVisualDescendants().OfType<TextBlock>().Single().Text;
    }

    [AvaloniaTheory]
    [InlineData("Channel")]
    [InlineData("Wave Type")]
    [InlineData("Type")]
    [InlineData("Function")]
    [InlineData("Mode")]
    public void Row_OfAView_WritesThePickAndResets(string caption)
    {
        var row = ShowRow(caption);
        var original = (object)row.Value.Value;
        var picked = row.OtherMember;

        row.Box.SelectedItem = picked;
        TestServiceProviderFactory.Pump();
        Assert.Equal(picked, (object)row.Value.Value);

        row.Row.ResetCommand!.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.Equal(original, (object)row.Value.Value);
        Assert.Equal(original, row.Box.SelectedItem);
    }
}
