// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Text;

// SplitModifier view: the row of the separator is as high as its text area.
public class SplitModifierViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheSeparatorRow_HoldsTheWholeTextArea()
    {
        var provider = TestServiceProviderFactory.Create();
        var modifier = provider.GetRequiredService<ControlFactory>().Create(typeof(SplitModifier));
        var view = new CMiX.Studio.Avalonia.Views.SplitModifier { DataContext = modifier };
        windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();

        var area = view.GetVisualDescendants().OfType<TextBoxResizable>().Single();
        var row = area.FindAncestorOfType<ContentCaptioned>()!;

        Assert.True(area.Bounds.Height > (double)global::Avalonia.Application.Current!.FindResource("TextAreaHeight2")!);
        Assert.Equal(area.Bounds.Height, row.Bounds.Height);
    }
}
