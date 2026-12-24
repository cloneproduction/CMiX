// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Choices;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ColorModifier = CMiX.Core.Modulation.Modifiers.ColorModifier;
using ViewColorModifier = CMiX.Studio.Avalonia.Views.ColorModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers;

// The rows of the Color card.
public class ColorModifierTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static double RightOf(Control control, Control root) =>
        control.TranslatePoint(new Point(control.Bounds.Width, 0), root)!.Value.X;

    [AvaloniaTheory]
    [InlineData("Type")]
    [InlineData("Color Mode")]
    public void Show_AListRowAndTheValueRows_EndTheirValueAtTheSameX(string caption)
    {
        var modifier = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorModifier));
        var view = new ViewColorModifier { DataContext = modifier };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var list = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(row => row.Caption == caption)
            .GetVisualDescendants().OfType<ListBox>().Single();
        var value = view.GetVisualDescendants().OfType<DragValueModulatable>().First()
            .GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

        Assert.Equal(RightOf(value, view), RightOf(list, view), 0.5);
    }
}
