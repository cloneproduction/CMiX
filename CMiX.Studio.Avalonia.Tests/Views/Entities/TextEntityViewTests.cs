// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Text;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Positioning;
using CMiX.UI.Search;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Entities;

// TextEntity view: the horizontal alignment is a row of icon buttons. The text field has the look of a search field.
public class TextEntityViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_HorizontalAlignment_IsARowOfIconButtons()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Entities.TextEntity));
        var view = new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var row = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(c => c.Caption == "Horizontal Alignment");

        var icons = row.GetVisualDescendants().OfType<AppIcon>().ToArray();
        Assert.Equal(["AlignLeft", "AlignCenter", "AlignRight"], icons.Select(icon => icon.IconKey));
        Assert.Equal(["Left", "Center", "Right"], icons.Select(ToolTip.GetTip));
    }

    [AvaloniaFact]
    public void Show_Anchor_IsAComboBoxCaptionedWithTheIconAndTheName()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Entities.TextEntity));
        var view = new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var anchor = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(c => c.Caption == "Anchor");

        var box = anchor.GetVisualDescendants().OfType<ComboBox>().Single();
        var entry = Assert.Single(box.GetVisualDescendants().OfType<ContentIconName>());
        Assert.Equal("AnchorCenter", entry.IconKey);
        Assert.Equal("Center", entry.Text);

        box.SelectedItem = TextAnchor.TopLeft;
        Dispatcher.UIThread.RunJobs();
        entry = Assert.Single(box.GetVisualDescendants().OfType<ContentIconName>());
        Assert.Equal("AnchorTopLeft", entry.IconKey);
        Assert.Equal("Top Left", entry.Text);
    }

    [AvaloniaFact]
    public void Show_Style_IsTogglesTextStyleBoundToStyle()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (CMiX.Core.Entities.TextEntity)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Entities.TextEntity));
        var view = new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        source.Style.Value = TextStyle.Bold;
        Dispatcher.UIThread.RunJobs();

        var control = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Text.TogglesTextStyle>().Single();
        var bold = control.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => Equals(ToolTip.GetTip(t), "Bold"));
        Assert.True(bold.IsChecked);
    }

    [AvaloniaFact]
    public void Show_FontSize_RowSaysFontSize()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (CMiX.Core.Entities.TextEntity)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Entities.TextEntity));
        var view = new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();

        var row = view.GetVisualDescendants().OfType<DragValue>().Single(drag => drag.DataContext == source.FontSize);

        Assert.Equal("Font Size", row.Caption);
    }

    [AvaloniaFact]
    public void Show_FontSize_RowHasAMinimumOf0()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (CMiX.Core.Entities.TextEntity)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Entities.TextEntity));
        var view = new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();

        var row = view.GetVisualDescendants().OfType<DragValue>().Single(drag => drag.DataContext == source.FontSize);

        Assert.Equal(0, row.Minimum);
    }

    private static (Color Fill, Color Outline) Look(Control field)
    {
        var border = field.GetVisualDescendants().OfType<BorderPositioned>().First();
        return (((ISolidColorBrush)border.Background!).Color, ((ISolidColorBrush)border.BorderBrush!).Color);
    }

    private static void SetPointerOver(Control field, bool on)
    {
        foreach (var part in field.GetSelfAndVisualDescendants().OfType<Control>())
            ((IPseudoClasses)part.Classes).Set(":pointerover", on);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Focus(TextBox textBox)
    {
        textBox.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(textBox.IsFocused);
    }

    [AvaloniaFact]
    public void Show_TextField_HasTheLookOfATextBoxSearchFieldInEveryState()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Entities.TextEntity));
        var view = new CMiX.Studio.Avalonia.Views.TextEntity { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        var search = new TextBoxSearch { Width = 160 };
        windows.Add(new Window { Content = search, Width = 300, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();
        var text = view.GetVisualDescendants().OfType<TextBoxResizable>().Single();
        var field = search.GetVisualDescendants().OfType<TextBox>().First();
        Assert.Equal(Look(field), Look(text));

        SetPointerOver(text, true);
        SetPointerOver(field, true);
        Assert.Equal(Look(field), Look(text));

        SetPointerOver(text, false);
        SetPointerOver(field, false);
        Focus(text.GetVisualDescendants().OfType<TextBox>().Single());
        var focusedText = Look(text);
        Focus(field);
        Assert.Equal(Look(field), focusedText);
    }
}
