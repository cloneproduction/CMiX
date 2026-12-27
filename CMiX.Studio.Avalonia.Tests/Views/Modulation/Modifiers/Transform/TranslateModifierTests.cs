// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TranslateModifier = CMiX.Core.Modulation.Modifiers.TranslateModifier;
using ViewTranslateModifier = CMiX.Studio.Avalonia.Views.TranslateModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Transform;

// The three rows of the vector on the Translate card.
public class TranslateModifierTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_ATranslateCard_BindsTheThreeRowsToThePosition()
    {
        var modifier = (TranslateModifier)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(TranslateModifier));
        var view = new ViewTranslateModifier { DataContext = modifier };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var rows = view.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

        Assert.Equal(3, rows.Count);
        Assert.Equal("Position X", rows[0].Caption);
        Assert.Same(modifier.Position.X, rows[0].DataContext);
        Assert.Same(modifier.Position.Y, rows[1].DataContext);
        Assert.Same(modifier.Position.Z, rows[2].DataContext);
    }
}
