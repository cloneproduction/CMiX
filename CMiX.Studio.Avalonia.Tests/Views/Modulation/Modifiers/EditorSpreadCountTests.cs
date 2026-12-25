// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Modulation.Modifiers;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewLinearModifier = CMiX.Studio.Avalonia.Views.LinearModifier;
using ViewModifierModeSelector = CMiX.Studio.Avalonia.Views.ModifierModeSelector;
using ViewTranslateModifier = CMiX.Studio.Avalonia.Views.TranslateModifier;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modifiers;

// The Count row of a spread modifier, below the Type row of its card.
public class EditorSpreadCountTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static T Create<T>() where T : ModulatableModifier =>
        (T)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(T));

    private void Show(Control view, ModulatableModifier modifier)
    {
        view.DataContext = modifier;
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
    }

    private static T Part<T>(Control view) where T : Control => view.GetVisualDescendants().OfType<T>().Single();

    private static double RightOf(Control control, Control root) =>
        control.TranslatePoint(new Point(control.Bounds.Width, 0), root)!.Value.X;

    private static double GapBetween(Control above, Control below, Control root) =>
        below.TranslatePoint(default, root)!.Value.Y - above.TranslatePoint(new Point(0, above.Bounds.Height), root)!.Value.Y;

    [AvaloniaFact]
    public void Show_TypeRowAndCountRow_EndTheirValueAtTheSameX()
    {
        var view = new ViewLinearModifier();
        Show(view, Create<Core.Modulation.Modifiers.LinearModifier>());

        var type = Part<ListBox>(Part<ListBoxCaptioned>(view));
        var count = Part<EditorSpreadCount>(view).GetVisualDescendants().OfType<Border>().First(b => b.Name == "mainBorder");

        Assert.Equal(RightOf(count, view), RightOf(type, view), 0.5);
    }

    [AvaloniaFact]
    public void Show_TypeRowAndCountRow_HaveTheGapOfTheOtherRows()
    {
        var view = new ViewLinearModifier();
        Show(view, Create<Core.Modulation.Modifiers.LinearModifier>());

        var type = Part<ListBoxCaptioned>(view);
        var count = Part<DragValueIntegerModulatable>(view);
        var values = Part<EditorSpreadCount>(view).GetVisualParent<StackPanelSections>()!.Children.OfType<StackPanelPositioned>().Single();

        var gap = GapBetween(type, count, view);
        Assert.True(gap > 0);
        Assert.Equal(GapBetween(count, values, view), gap, 0.01);
    }

    [AvaloniaFact]
    public void Show_TheCountRow_HasNoCaptionOfItsOwn()
    {
        var view = new ViewLinearModifier();
        Show(view, Create<Core.Modulation.Modifiers.LinearModifier>());

        var editor = Part<EditorSpreadCount>(view);

        Assert.Equal(string.Empty, editor.Caption);
        Assert.Equal(["Count"], ModulatableCaptions.Of(editor));
        Assert.Equal(["Count", "1"], VisibleTexts.Of(editor));
    }

    [AvaloniaFact]
    public void Mode_OfASpreadModifier_EnablesTheCountOnlyInToSpread()
    {
        var modifier = Create<Core.Modulation.Modifiers.LinearModifier>();
        var view = new ViewLinearModifier();
        Show(view, modifier);
        var count = Part<DragValueIntegerModulatable>(view);

        Assert.False(count.IsEnabled);

        modifier.ModifierModeSelector.Mode.Value = ModifierMode.ToSpread;
        Dispatcher.UIThread.RunJobs();
        Assert.True(count.IsEnabled);

        modifier.ModifierModeSelector.Mode.Value = ModifierMode.PerInstance;
        Dispatcher.UIThread.RunJobs();
        Assert.False(count.IsEnabled);
    }

    [AvaloniaFact]
    public void Show_ATranslateCard_HasNoTypeRowAndNoCount()
    {
        var view = new ViewTranslateModifier();
        Show(view, Create<Core.Modulation.Modifiers.TranslateModifier>());

        Assert.Empty(view.GetVisualDescendants().OfType<ViewModifierModeSelector>());
        Assert.Empty(view.GetVisualDescendants().OfType<DragValueIntegerModulatable>());
    }
}
