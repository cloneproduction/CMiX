// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Colors;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Colors;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using EditorRamp = CMiX.UI.Controls.ColorRamp.EditorRamp;

// The namespace stops at Views: a namespace that ends with Colors hides Avalonia.Media.Colors in the tests below Views.
namespace CMiX.Studio.Avalonia.Tests.Views;

// The ramp editor of a value: the sync of the value and its lifetime, and the views that use it.
public class EditorRampValueTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed record Shown(Window Window, EditorRampValue View, EditorRamp Editor);

    private GenericValue<Ramp> CreateActiveRamp(Ramp ramp)
    {
        var value = _provider.GetRequiredService<GenericValue<Ramp>>();
        value.Value = ramp;
        value.SetDefaults();
        _provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return value;
    }

    private static Ramp WithMiddleStop(float position) =>
        new([new RampStop(0f, "#FF000000"), new RampStop(position, "#FFFF0000"), new RampStop(1f, "#FFFFFFFF")]);

    private Shown Show(GenericValue<Ramp> value)
    {
        var view = new EditorRampValue { Value = value };
        var window = ShowInWindow(view);
        return new Shown(window, view, EditorOf(view));
    }

    private Window ShowInWindow(Control view)
    {
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 900 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void SetContent(Shown shown, Control? content)
    {
        shown.Window.Content = content;
        Dispatcher.UIThread.RunJobs();
    }

    private static EditorRamp EditorOf(Control view) => view.GetVisualDescendants().OfType<EditorRamp>().Single();

    private static float[] Positions(Ramp ramp) => ramp.Stops.Select(stop => stop.Position).ToArray();

    private static float[] EditorPositions(EditorRamp editor) => editor.Ramp!.Stops.Select(stop => stop.Position).ToArray();

    private static GenericValue<Ramp> RampOf(IControl control) => control switch
    {
        Edge edge => edge.Ramp,
        GradientMap gradientMap => gradientMap.Ramp,
        Threshold threshold => threshold.Ramp,
        Gradient gradient => gradient.Ramp,
        _ => throw new ArgumentException(control.GetType().Name),
    };

    [AvaloniaFact]
    public void Show_AValue_GivesTheEditorTheRampAndTheReset()
    {
        var value = CreateActiveRamp(WithMiddleStop(0.3f));

        var shown = Show(value);

        var sync = Assert.IsType<RampEditSync>(shown.Editor.DataContext);
        Assert.Same(sync.Editor, shown.Editor.Ramp);
        Assert.Equal([0f, 0.3f, 1f], EditorPositions(shown.Editor));
        Assert.Same(value.ResetCommand, shown.Editor.ResetCommand);
    }

    [AvaloniaFact]
    public void Edit_InTheEditor_WritesTheValueAsOneUndoStep()
    {
        var undoManager = _provider.GetRequiredService<UndoManager>();
        var value = CreateActiveRamp(Ramp.Default());
        var shown = Show(value);
        var stepsBefore = undoManager.StepCount;

        shown.Editor.Ramp!.Add(0.5f);

        Assert.Equal([0f, 0.5f, 1f], Positions(value.Value));
        Assert.Equal(stepsBefore + 1, undoManager.StepCount);
    }

    [AvaloniaFact]
    public void Detach_FromTheWindow_StopsTheSyncUntilTheViewIsBack()
    {
        var value = CreateActiveRamp(Ramp.Default());
        var shown = Show(value);
        var oldRamp = Assert.IsType<RampEditSync>(shown.Editor.DataContext).Editor;

        SetContent(shown, null);
        value.Value = WithMiddleStop(0.3f);

        Assert.Null(shown.Editor.DataContext);
        Assert.Equal(2, oldRamp.Stops.Count);

        SetContent(shown, shown.View);
        Assert.Equal([0f, 0.3f, 1f], EditorPositions(shown.Editor));

        value.Value = WithMiddleStop(0.6f);
        Assert.Equal([0f, 0.6f, 1f], EditorPositions(shown.Editor));
    }

    [AvaloniaFact]
    public void Value_ANewOne_BuildsANewSyncAndReleasesTheOld()
    {
        var first = CreateActiveRamp(Ramp.Default());
        var second = CreateActiveRamp(WithMiddleStop(0.3f));
        var shown = Show(first);
        var oldSync = Assert.IsType<RampEditSync>(shown.Editor.DataContext);

        shown.View.Value = second;
        first.Value = WithMiddleStop(0.8f);

        Assert.NotSame(oldSync, Assert.IsType<RampEditSync>(shown.Editor.DataContext));
        Assert.Equal(2, oldSync.Editor.Stops.Count);
        Assert.Equal([0f, 0.3f, 1f], EditorPositions(shown.Editor));
    }

    [AvaloniaFact]
    public void Value_SetToNull_EmptiesTheEditor()
    {
        var shown = Show(CreateActiveRamp(Ramp.Default()));

        shown.View.Value = null;

        Assert.Null(shown.Editor.DataContext);
        Assert.Null(shown.Editor.Ramp);
    }

    [AvaloniaTheory]
    [InlineData(typeof(Edge), typeof(CMiX.Studio.Avalonia.Views.Edge))]
    [InlineData(typeof(GradientMap), typeof(CMiX.Studio.Avalonia.Views.GradientMap))]
    [InlineData(typeof(Threshold), typeof(CMiX.Studio.Avalonia.Views.Threshold))]
    [InlineData(typeof(Gradient), typeof(CMiX.Studio.Avalonia.Views.Gradient))]
    public void Show_AViewWithARamp_GivesTheEditorTheRampTheCaptionAndTheReset(Type controlType, Type viewType)
    {
        var control = _provider.GetRequiredService<ControlFactory>().Create(controlType);
        var ramp = RampOf(control);
        ramp.Value = WithMiddleStop(0.3f);
        var view = (Control)Activator.CreateInstance(viewType)!;
        view.DataContext = control;

        ShowInWindow(view);
        foreach (var expander in view.GetVisualDescendants().OfType<Expander>().ToList())
            expander.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();

        var editor = EditorOf(view);
        Assert.Equal([0f, 0.3f, 1f], EditorPositions(editor));
        Assert.Equal("Ramp", editor.Caption);
        Assert.Same(ramp.ResetCommand, editor.ResetCommand);

        editor.Ramp!.Add(0.6f);
        Assert.Equal([0f, 0.3f, 0.6f, 1f], Positions(ramp.Value));
    }
}
