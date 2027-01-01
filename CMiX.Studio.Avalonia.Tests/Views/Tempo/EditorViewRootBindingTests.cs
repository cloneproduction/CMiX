using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tempo;

// Two editors edit a value and bind a second value through the DataContext of the view root.
public class EditorViewRootBindingTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private void Show(Control view)
    {
        windows.Add(new Window { Content = view, Width = 400, Height = 200 }).Show();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void PanelTempo_WithAMasterBeat_ShowsTheBpmInItsEditor()
    {
        var provider = TestServiceProviderFactory.Create();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var view = new PanelTempo { DataContext = provider.GetRequiredService<CMiX.Studio.Avalonia.Tempo.MasterBeatTempo>() };
        Show(view);
        var editor = view.GetVisualDescendants().OfType<DragValue>().Single(d => d.Caption == "BPM");

        Assert.Equal(masterBeat.BPM, editor.Value, 0.01);

        var bpm = masterBeat.BPM + 20;
        editor.Value = bpm;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(bpm, masterBeat.BPM, 0.01);
    }

    [AvaloniaFact]
    public void PanelTempo_ResetOfTheBpm_BringsBackTheDefaultTempo()
    {
        var provider = TestServiceProviderFactory.Create();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var view = new PanelTempo { DataContext = provider.GetRequiredService<CMiX.Studio.Avalonia.Tempo.MasterBeatTempo>() };
        Show(view);
        var editor = view.GetVisualDescendants().OfType<DragValue>().Single(d => d.Caption == "BPM");
        var bpm = masterBeat.BPM;
        masterBeat.BPM = bpm + 20;

        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(editor)!.Items, "value.reset"));

        Assert.Equal(bpm, masterBeat.BPM);
        Assert.Equal(bpm, editor.Value, 0.01);
    }

    [AvaloniaFact]
    public void LinkClockState_ResetOfTheBeatsPerBar_BringsBackFour()
    {
        var state = new CMiX.Studio.Avalonia.Tempo.LinkClockState { Quantum = 7 };
        var view = new CMiX.Studio.Avalonia.Views.LinkClockState { DataContext = state };
        Show(view);
        var editor = view.GetVisualDescendants().OfType<DragValueInteger>().Single();

        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(editor)!.Items, "value.reset"));

        Assert.Equal(4, state.Quantum);
    }

    [AvaloniaFact]
    public void LinkClockState_ResetOfTheSyncOfStartAndStop_TurnsItOff()
    {
        var state = new CMiX.Studio.Avalonia.Tempo.LinkClockState { SyncStartStop = true };
        var view = new CMiX.Studio.Avalonia.Views.LinkClockState { DataContext = state };
        Show(view);
        var toggle = view.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single();

        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(toggle)!.Items, "value.reset"));

        Assert.False(state.SyncStartStop);
        Assert.False(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void Quantize_WhenDisabled_MakesItsStepsReadOnly()
    {
        var provider = TestServiceProviderFactory.Create();
        var quantize = (CMiX.Core.Tempo.Quantize)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Tempo.Quantize));
        var view = new CMiX.Studio.Avalonia.Views.Quantize { DataContext = quantize };
        Show(view);
        var editor = view.GetVisualDescendants().OfType<DragValueInteger>().Single();
        var toggle = Assert.IsType<ToggleButton>(editor.LeadingContent);

        quantize.IsEnabled.Value = false;
        Dispatcher.UIThread.RunJobs();
        Assert.True(editor.IsReadOnly);
        Assert.False(toggle.IsChecked);

        quantize.IsEnabled.Value = true;
        Dispatcher.UIThread.RunJobs();
        Assert.False(editor.IsReadOnly);
        Assert.True(toggle.IsChecked);
    }
}
