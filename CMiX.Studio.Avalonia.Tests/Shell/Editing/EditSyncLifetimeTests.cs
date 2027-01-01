// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Colors;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using RampEdit = CMiX.UI.Controls.ColorRamp.RampEdit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Editing;

public class EditSyncLifetimeTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // Records each callback, and the live sync at the time of the callback.
    private sealed class ValueView : Control
    {
        public static readonly StyledProperty<GenericValue<Ramp>?> ValueProperty =
            AvaloniaProperty.Register<ValueView, GenericValue<Ramp>?>(nameof(Value));

        public ValueView()
        {
            Lifetime = new EditSyncLifetime<Ramp, RampEdit, RampEditSync>(this, ValueProperty, value => new RampEditSync(value), Show, Hide);
        }

        public GenericValue<Ramp>? Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public EditSyncLifetime<Ramp, RampEdit, RampEditSync> Lifetime { get; }

        public List<RampEditSync> Shown { get; } = [];

        public List<RampEditSync> Hidden { get; } = [];

        public List<RampEditSync?> LiveAtShow { get; } = [];

        public List<RampEditSync?> LiveAtHide { get; } = [];

        public List<int> ActiveAtShow { get; } = [];

        private void Show(RampEditSync sync)
        {
            Shown.Add(sync);
            LiveAtShow.Add(Lifetime.Sync);
            ActiveAtShow.Add(sync.Editor.ActiveIndex);
        }

        private void Hide(RampEditSync sync)
        {
            Hidden.Add(sync);
            LiveAtHide.Add(Lifetime.Sync);
        }
    }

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

    private static float[] EditorPositions(RampEditSync sync) => sync.Editor.Stops.Select(stop => stop.Position).ToArray();

    private Window ShowInWindow(Control view)
    {
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 300 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void SetContent(Window window, Control? content)
    {
        window.Content = content;
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Value_SetBeforeTheViewIsInAWindow_BuildsNoSync()
    {
        var view = new ValueView { Value = CreateActiveRamp(Ramp.Default()) };

        Assert.Null(view.Lifetime.Sync);
        Assert.Empty(view.Shown);
        Assert.Empty(view.Hidden);
    }

    [AvaloniaFact]
    public void Attach_WithAValue_BuildsTheSyncAndShowsItOnce()
    {
        var view = new ValueView { Value = CreateActiveRamp(WithMiddleStop(0.3f)) };

        ShowInWindow(view);

        var sync = Assert.IsType<RampEditSync>(view.Lifetime.Sync);
        Assert.Equal([0f, 0.3f, 1f], EditorPositions(sync));
        Assert.Same(sync, Assert.Single(view.Shown));
        Assert.Same(sync, Assert.Single(view.LiveAtShow));
        Assert.Empty(view.Hidden);
    }

    [AvaloniaFact]
    public void Attach_WithNoValue_BuildsTheSyncWhenTheValueComes()
    {
        var view = new ValueView();
        ShowInWindow(view);
        Assert.Null(view.Lifetime.Sync);

        view.Value = CreateActiveRamp(Ramp.Default());

        Assert.Same(view.Lifetime.Sync, Assert.Single(view.Shown));
        Assert.Empty(view.Hidden);
    }

    [AvaloniaFact]
    public void Value_ANewOne_EndsTheOldSyncAndBuildsANewOne()
    {
        var first = CreateActiveRamp(Ramp.Default());
        var second = CreateActiveRamp(WithMiddleStop(0.3f));
        var view = new ValueView { Value = first };
        ShowInWindow(view);
        var oldSync = view.Lifetime.Sync!;

        view.Value = second;
        first.Value = WithMiddleStop(0.8f);

        var newSync = view.Lifetime.Sync!;
        Assert.NotSame(oldSync, newSync);
        Assert.Equal([0f, 1f], EditorPositions(oldSync));
        Assert.Equal([0f, 0.3f, 1f], EditorPositions(newSync));
        Assert.Equal([oldSync, newSync], view.Shown);
        Assert.Same(oldSync, Assert.Single(view.Hidden));
    }

    [AvaloniaFact]
    public void Detach_ThenAttachTwice_EndsTheSyncAndBuildsANewOneEachTime()
    {
        var value = CreateActiveRamp(Ramp.Default());
        var view = new ValueView { Value = value };
        var window = ShowInWindow(view);

        for (var pass = 1; pass <= 2; pass++)
        {
            var oldSync = view.Lifetime.Sync!;
            var oldPositions = EditorPositions(oldSync);
            var position = pass * 0.25f;

            SetContent(window, null);
            value.Value = WithMiddleStop(position);

            Assert.Null(view.Lifetime.Sync);
            Assert.Equal(oldPositions, EditorPositions(oldSync));
            Assert.Equal(pass, view.Hidden.Count);
            Assert.Same(oldSync, view.Hidden[^1]);

            SetContent(window, view);

            Assert.NotSame(oldSync, view.Lifetime.Sync);
            Assert.Equal([0f, position, 1f], EditorPositions(view.Lifetime.Sync!));
            Assert.Equal(pass + 1, view.Shown.Count);
        }
    }

    [AvaloniaFact]
    public void Value_SetToNull_EndsTheSyncAndHidesItOnce()
    {
        var value = CreateActiveRamp(Ramp.Default());
        var view = new ValueView { Value = value };
        var window = ShowInWindow(view);
        var oldSync = view.Lifetime.Sync!;

        view.Value = null;
        value.Value = WithMiddleStop(0.3f);
        SetContent(window, null);

        Assert.Null(view.Lifetime.Sync);
        Assert.Equal([0f, 1f], EditorPositions(oldSync));
        Assert.Same(oldSync, Assert.Single(view.Hidden));
        Assert.Null(Assert.Single(view.LiveAtHide));
        Assert.Single(view.Shown);
    }

    // ---- the selection stays with its value

    [AvaloniaFact]
    public void Attach_AgainTwice_GivesTheSelectionBackBeforeTheShow()
    {
        var view = new ValueView { Value = CreateActiveRamp(WithMiddleStop(0.3f)) };
        var window = ShowInWindow(view);

        for (var index = 2; index >= 0; index -= 2)
        {
            view.Lifetime.Sync!.Editor.Select(index);
            SetContent(window, null);
            SetContent(window, view);

            Assert.Equal(index, view.Lifetime.Sync!.Editor.ActiveIndex);
            Assert.Equal(index, view.ActiveAtShow[^1]);
        }
    }

    [AvaloniaFact]
    public void Attach_AnotherViewOfTheValue_GivesItTheSelection()
    {
        var value = CreateActiveRamp(WithMiddleStop(0.3f));
        var view = new ValueView { Value = value };
        var window = ShowInWindow(view);
        view.Lifetime.Sync!.Editor.Select(0);

        var other = new ValueView { Value = value };
        SetContent(window, other);

        Assert.Equal(0, other.Lifetime.Sync!.Editor.ActiveIndex);
    }

    [AvaloniaFact]
    public void Value_AnotherOneAndBack_GivesEachValueItsOwnSelection()
    {
        var first = CreateActiveRamp(WithMiddleStop(0.3f));
        var second = CreateActiveRamp(WithMiddleStop(0.6f));
        var view = new ValueView { Value = first };
        ShowInWindow(view);
        view.Lifetime.Sync!.Editor.Select(2);

        view.Value = second;
        Assert.Equal(1, view.Lifetime.Sync!.Editor.ActiveIndex);
        view.Lifetime.Sync!.Editor.Select(0);

        view.Value = first;
        Assert.Equal(2, view.Lifetime.Sync!.Editor.ActiveIndex);
        view.Value = second;
        Assert.Equal(0, view.Lifetime.Sync!.Editor.ActiveIndex);
    }

    [AvaloniaFact]
    public void Value_SetToNullAndBack_KeepsTheSelection()
    {
        var value = CreateActiveRamp(WithMiddleStop(0.3f));
        var view = new ValueView { Value = value };
        var window = ShowInWindow(view);
        view.Lifetime.Sync!.Editor.Select(2);

        view.Value = null;
        SetContent(window, null);
        view.Value = value;
        SetContent(window, view);

        Assert.Equal(2, view.Lifetime.Sync!.Editor.ActiveIndex);
    }

    [AvaloniaFact]
    public void Attach_AfterAnotherNumberOfStops_GivesTheSelectionOfANewEditor()
    {
        var value = CreateActiveRamp(WithMiddleStop(0.3f));
        var view = new ValueView { Value = value };
        var window = ShowInWindow(view);
        view.Lifetime.Sync!.Editor.Select(0);

        SetContent(window, null);
        value.Value = Ramp.Default();
        SetContent(window, view);

        Assert.Equal(1, view.Lifetime.Sync!.Editor.ActiveIndex);
    }

    // The editor puts the stops in the order of their position. The value keeps its own order until the user edits it.
    [AvaloniaFact]
    public void Attach_AValueThatTheEditorCorrects_WritesNothing()
    {
        var undoManager = _provider.GetRequiredService<UndoManager>();
        var value = CreateActiveRamp(WithMiddleStop(0.3f));
        var view = new ValueView { Value = value };
        var window = ShowInWindow(view);
        view.Lifetime.Sync!.Editor.Select(0);
        SetContent(window, null);
        var unordered = new Ramp([new RampStop(0.8f, "#FF000000"), new RampStop(0.3f, "#FFFF0000"), new RampStop(1f, "#FFFFFFFF")]);
        value.Value = unordered;
        var steps = undoManager.StepCount;

        SetContent(window, view);

        Assert.Equal([0.3f, 0.8f, 1f], EditorPositions(view.Lifetime.Sync!));
        Assert.Equal(0, view.Lifetime.Sync!.Editor.ActiveIndex);
        Assert.Same(unordered, value.Value);
        Assert.Equal(steps, undoManager.StepCount);
    }

    [AvaloniaFact]
    public void Detach_TwoViewsOfOneValue_KeepsTheSelectionOfTheLastOne()
    {
        var value = CreateActiveRamp(WithMiddleStop(0.3f));
        var first = new ValueView { Value = value };
        var second = new ValueView { Value = value };
        var panel = new StackPanel { Children = { first, second } };
        ShowInWindow(panel);
        first.Lifetime.Sync!.Editor.Select(0);
        second.Lifetime.Sync!.Editor.Select(2);

        panel.Children.Clear();
        Dispatcher.UIThread.RunJobs();
        panel.Children.Add(first);
        panel.Children.Add(second);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, first.Lifetime.Sync!.Editor.ActiveIndex);
        Assert.Equal(2, second.Lifetime.Sync!.Editor.ActiveIndex);
    }
}
