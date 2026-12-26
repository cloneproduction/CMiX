// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Transformation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Vectors;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Transformation;

public class TransformSRTViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheVectorRows_HaveTheCaptionsOfTheirLabels()
    {
        var transform = (TransformSRT)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TransformSRT));
        var view = new CMiX.Studio.Avalonia.Views.TransformSRT { DataContext = transform };
        windows.Add(new Window { Content = view, Width = 500, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var rows = view.GetVisualDescendants().OfType<EditorVector3>().ToList();

        Assert.Equal(["Scale", "Rotation", "Position"], rows.Select(row => row.Caption));
        Assert.Equal([transform.Scale.Label, transform.Rotation.Label, transform.Position.Label], rows.Select(row => row.Caption));
    }
}
