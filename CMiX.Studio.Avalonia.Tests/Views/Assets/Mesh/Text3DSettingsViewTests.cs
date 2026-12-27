// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets.Mesh;

// Text3DSettings view: the text alignment and the paragraph alignment are rows of icon buttons. The size takes decimals.
public class Text3DSettingsViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private CMiX.Studio.Avalonia.Views.Text3DSettings Show()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = provider.GetRequiredService<ControlFactory>().Create(typeof(Text3DSettings));
        var view = new CMiX.Studio.Avalonia.Views.Text3DSettings { DataContext = source };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private static AppIcon[] IconsOfTheRow(Control view, string caption) =>
        view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(c => c.Caption == caption)
            .GetVisualDescendants().OfType<AppIcon>().ToArray();

    [AvaloniaTheory]
    [InlineData("Text Alignment", new[] { "AlignLeft", "AlignCenter", "AlignRight", "AlignJustify" }, new[] { "Leading", "Center", "Trailing", "Justified" })]
    [InlineData("Paragraph Alignment", new[] { "AlignTop", "AlignMiddle", "AlignBottom" }, new[] { "Near", "Center", "Far" })]
    public void Show_Alignments_AreRowsOfIconButtons(string caption, string[] keys, string[] tips)
    {
        var icons = IconsOfTheRow(Show(), caption);

        Assert.Equal(keys, icons.Select(icon => icon.IconKey));
        Assert.Equal(tips, icons.Select(ToolTip.GetTip));
    }

    [AvaloniaFact]
    public void Click_TheFirstTextAlignment_WritesLeading()
    {
        var view = Show();
        var settings = (Text3DSettings)view.DataContext!;
        Assert.Equal(TextAlignment.Center, settings.TextAlignment.Value);

        ((Window)TopLevel.GetTopLevel(view)!).Click(IconsOfTheRow(view, "Text Alignment")[0]);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(TextAlignment.Leading, settings.TextAlignment.Value);
    }

    [AvaloniaFact]
    public void Click_TheFirstParagraphAlignment_WritesNear()
    {
        var view = Show();
        var settings = (Text3DSettings)view.DataContext!;
        Assert.Equal(ParagraphAlignment.Center, settings.ParagraphAlignment.Value);

        ((Window)TopLevel.GetTopLevel(view)!).Click(IconsOfTheRow(view, "Paragraph Alignment")[0]);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(ParagraphAlignment.Near, settings.ParagraphAlignment.Value);
    }

    [AvaloniaFact]
    public void Edit_TheSizeRow_TakesDecimals()
    {
        var view = Show();
        var settings = (Text3DSettings)view.DataContext!;
        var row = view.GetVisualDescendants().OfType<DragValue>().Single(drag => drag.DataContext == settings.FontSize);
        Assert.Equal("Font Size", row.Caption);
        Assert.Same(NumberKind.Decimal, row.Kind);

        row.Value = 12.5;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(12.5f, settings.FontSize.Value);
        Assert.Equal(12.5, row.Value);
    }

    [AvaloniaFact]
    public void Show_FontSize_RowHasAMinimumOf0()
    {
        var view = Show();
        var settings = (Text3DSettings)view.DataContext!;

        var row = view.GetVisualDescendants().OfType<DragValue>().Single(drag => drag.DataContext == settings.FontSize);

        Assert.Equal(0, row.Minimum);
    }
}
