// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Text;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

// TypeWriter view: the style is a pair of Bold and Italic toggles.
public class TypeWriterViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_Style_IsTogglesTextStyleBoundToStyle()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (TypeWriter)provider.GetRequiredService<ControlFactory>().Create(typeof(TypeWriter));
        var view = new CMiX.Studio.Avalonia.Views.TypeWriter { DataContext = source };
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
    public void Show_TheTextField_EditsTheText()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (TypeWriter)provider.GetRequiredService<ControlFactory>().Create(typeof(TypeWriter));
        var view = new CMiX.Studio.Avalonia.Views.TypeWriter { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();
        var field = view.GetVisualDescendants().OfType<TextBox>().First();
        Assert.Equal("CMiX", field.Text);

        field.Text = "Hello";

        Assert.Equal("Hello", source.Text.Value);
    }

    [AvaloniaFact]
    public void Show_TheTextField_HasTheInputOutline()
    {
        StudioIcons.Register();
        var provider = TestServiceProviderFactory.Create();
        var source = (TypeWriter)provider.GetRequiredService<ControlFactory>().Create(typeof(TypeWriter));
        var view = new CMiX.Studio.Avalonia.Views.TypeWriter { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();

        var field = view.GetVisualDescendants().OfType<TextBox>().First();
        var outline = (ISolidColorBrush)global::Avalonia.Application.Current!.FindResource("OutlineInputBrush")!;
        var line = field.GetVisualDescendants().OfType<BorderPositioned>().First();
        Assert.Equal(global::Avalonia.Application.Current!.FindResource("OutlineThickness"), line.BorderThickness);
        Assert.Equal(outline.Color, ((ISolidColorBrush)line.BorderBrush!).Color);
        Assert.Equal((double)global::Avalonia.Application.Current!.FindResource("TextAreaHeight2")!, field.Height);
        Assert.IsNotType<Border>(field.GetVisualParent());
    }
}
