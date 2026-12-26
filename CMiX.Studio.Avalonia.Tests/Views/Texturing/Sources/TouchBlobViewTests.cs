// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

// TouchBlob view: the captions come from the labels of the values.
public class TouchBlobViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheValuesWithALabel_HaveTheCaptionsOfTheirLabels()
    {
        var source = (TouchBlob)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TouchBlob));
        var view = new CMiX.Studio.Avalonia.Views.TouchBlob { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        var controls = view.GetVisualDescendants().ToList();

        Assert.Equal("Size", controls.OfType<DragValue>().Single(drag => drag.DataContext == source.Size).Caption);
        Assert.Equal(["Color", "Background"], controls.OfType<SelectorColor>().Select(selector => selector.Caption));
    }

    [AvaloniaFact]
    public void Show_TheSizeRow_HasTheMinimumZero()
    {
        var source = (TouchBlob)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TouchBlob));
        var view = new CMiX.Studio.Avalonia.Views.TouchBlob { DataContext = source };
        windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();

        var row = view.GetVisualDescendants().OfType<DragValue>().Single(drag => drag.DataContext == source.Size);

        Assert.Equal(0, row.Minimum);
    }
}
