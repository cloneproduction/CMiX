// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

public class RecordingLogSinkTests
{
    [AvaloniaFact]
    public void BindingErrors_AWrongPath_NamesThePropertyTheExpressionAndTheView()
    {
        var label = new TextBlock { Name = "label", DataContext = "text" };
        using var windows = new TestWindows();
        var window = windows.Add(new Window { Content = new Border { Name = "box", Child = label } });
        window.Show();
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(null);
        Logger.Sink = sink;
        try
        {
            label.Bind(TextBlock.TextProperty, new Binding("Wrong.Name"));
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        var error = Assert.Single(sink.BindingErrors);
        Assert.StartsWith("An error occurred binding Text to Wrong.Name at Wrong: ", error);
        Assert.EndsWith(" In TextBlock#label < Border#box < Window", error);
    }
}
