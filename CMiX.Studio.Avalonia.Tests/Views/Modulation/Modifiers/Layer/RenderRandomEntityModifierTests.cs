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
using RenderRandomEntityModifier = CMiX.Core.Modulation.Modifiers.RenderRandomEntityModifier;
using RenderSequenceEntityModifier = CMiX.Core.Modulation.Modifiers.RenderSequenceEntityModifier;
using ViewRenderRandomEntityModifier = CMiX.Studio.Avalonia.Views.RenderRandomEntityModifier;
using ViewRenderSequenceEntityModifier = CMiX.Studio.Avalonia.Views.RenderSequenceEntityModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers.Layer;

// The rows of the Render Random Entity card and of the Render Sequence Entity card, which has the same rows.
public class RenderRandomEntityModifierTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static double RightOf(Control control, Control root) =>
        control.TranslatePoint(new Point(control.Bounds.Width, 0), root)!.Value.X;

    [AvaloniaTheory]
    [InlineData(typeof(ViewRenderRandomEntityModifier), typeof(RenderRandomEntityModifier))]
    [InlineData(typeof(ViewRenderSequenceEntityModifier), typeof(RenderSequenceEntityModifier))]
    public void Show_EntityTypeRowAndControlRow_EndTheirValueAtTheSameX(Type viewType, Type modifierType)
    {
        var view = (Control)Activator.CreateInstance(viewType)!;
        view.DataContext = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(modifierType);
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var entityType = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single().GetVisualDescendants().OfType<ListBox>().Single();
        var control = view.GetVisualDescendants().OfType<SliderModulatable>().Single()
            .GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

        Assert.Equal(RightOf(control, view), RightOf(entityType, view), 0.5);
    }
}
