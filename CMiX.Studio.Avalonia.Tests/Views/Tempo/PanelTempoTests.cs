// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tempo;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tempo;

public class PanelTempoTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly MasterBeat masterBeat;
    private readonly BeatAnimations beatAnimations;

    public PanelTempoTests()
    {
        var provider = TestServiceProviderFactory.Create();
        masterBeat = provider.GetRequiredService<MasterBeat>();
        beatAnimations = provider.GetRequiredService<BeatAnimations>();
    }

    public void Dispose() => windows.Dispose();

    private PanelTempo ShowPanel() =>
        ShowPanel(new MasterBeatTempo(masterBeat, beatAnimations, LanguageScope.WatcherOf(new InterfaceState())));

    private PanelTempo ShowPanel(MasterBeatTempo tempo)
    {
        var view = new PanelTempo { DataContext = tempo };
        windows.Add(new Window { Content = view, Width = 400, Height = 200 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheClockSources()
    {
        var view = ShowPanel();
        var sources = view.GetVisualDescendants().OfType<ComboBox>().Single(box => box.ItemsSource is IReadOnlyList<ClockSource>);
        sources.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        string?[] Names() => Enumerable.Range(0, sources.ItemCount)
            .Select(index => sources.ContainerFromIndex(index)!.GetVisualDescendants().OfType<ContentIconName>().Single().Text)
            .ToArray();

        LanguageScope.ChangeTwoTimes(
            () =>
            {
                Assert.Equal(["内部", "Link（尚不可用）", "MIDI（尚不可用）"], Names());
                Assert.Equal("时钟源：内部", ToolTip.GetTip(sources));
            },
            () =>
            {
                Assert.Equal(["Internal", "Link (not available yet)", "MIDI (not available yet)"], Names());
                Assert.Equal("Clock source: Internal", ToolTip.GetTip(sources));
            });
    }

    // The step buttons of a DragValue have a name. The Multiply button and the Divide button have none.
    private static ButtonIcon ButtonOf(PanelTempo view, string iconKey) =>
        view.GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name is null && button.IconKey == iconKey);

    [AvaloniaFact]
    public void Show_AtTheLowestIndex_TheMultiplyButtonIsDisabledUntilADivide()
    {
        var view = ShowPanel();
        var multiply = ButtonOf(view, "Add");
        var divide = ButtonOf(view, "Sub");
        Assert.True(multiply.IsEffectivelyEnabled);

        for (var i = 0; i < 3; i++)
            masterBeat.Multiply();
        Dispatcher.UIThread.RunJobs();

        Assert.False(multiply.IsEffectivelyEnabled);
        Assert.True(divide.IsEffectivelyEnabled);

        masterBeat.Divide();
        Dispatcher.UIThread.RunJobs();

        Assert.True(multiply.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Show_AtTheHighestIndex_TheDivideButtonIsDisabledUntilAMultiply()
    {
        var view = ShowPanel();
        var multiply = ButtonOf(view, "Add");
        var divide = ButtonOf(view, "Sub");
        Assert.True(divide.IsEffectivelyEnabled);

        for (var i = 0; i < 3; i++)
            masterBeat.Divide();
        Dispatcher.UIThread.RunJobs();

        Assert.False(divide.IsEffectivelyEnabled);
        Assert.True(multiply.IsEffectivelyEnabled);

        masterBeat.Multiply();
        Dispatcher.UIThread.RunJobs();

        Assert.True(divide.IsEffectivelyEnabled);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void IsEngineBeatLost_OnAndOffTwice_ColorsOnlyTheLitPadAndTheFlash(bool isPaused)
    {
        using var engine = new FakeEngineBeats();
        var view = ShowPanel(engine.Provider.GetRequiredService<MasterBeatTempo>());
        engine.MasterBeat.Pause.Value = isPaused;
        var height = view.DesiredSize.Height;
        AssertStrip("TextBrush");

        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            engine.Animations.Tick();
            AssertStrip("TextBrush");

            engine.Advance(1000);
            engine.Animations.Tick();
            AssertStrip("StatusWarningBrush");
        }

        engine.Receive(4.5);
        engine.Animations.Tick();
        AssertStrip("TextBrush");

        void AssertStrip(string brush)
        {
            Dispatcher.UIThread.RunJobs();
            var pads = view.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("pad")).ToArray();
            var flash = view.GetVisualDescendants().OfType<BorderPositioned>().Single(border => border.Classes.Contains("barFlash"));
            var status = view.GetVisualDescendants().OfType<TextBlockShadowed>().Single(text => text.Classes.Contains("status"));

            Assert.Equal(4, pads.Length);
            Assert.Equal(TreeLook.Token(brush), TreeLook.ColorOf(pads.Single(pad => pad.Classes.Contains("lit")).Background));
            Assert.All(pads.Where(pad => !pad.Classes.Contains("lit")), pad => Assert.Equal(TreeLook.Token("SurfaceInputBrush"), TreeLook.ColorOf(pad.Background)));
            Assert.Equal(TreeLook.Token(brush), TreeLook.ColorOf(flash.BorderBrush));
            Assert.False(status.IsEffectivelyVisible);
            Assert.Equal(height, view.DesiredSize.Height);
        }
    }

    private static object? ResyncTipOf(PanelTempo view)
    {
        Dispatcher.UIThread.RunJobs();
        return ToolTip.GetTip(view.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "resyncButton"));
    }

    [AvaloniaFact]
    public void ResyncTip_BeatLostOnAndOffTwice_ShowsTheReasonOnlyWhileItIsLost()
    {
        using var engine = new FakeEngineBeats();
        var view = ShowPanel(engine.Provider.GetRequiredService<MasterBeatTempo>());
        Assert.Equal(new TipContent("Resync"), ResyncTipOf(view));

        foreach (var beats in new[] { 1260.3, 7.85 })
        {
            engine.Receive(beats);
            engine.Animations.Tick();
            Assert.Equal(new TipContent("Resync"), ResyncTipOf(view));

            engine.Advance(1000);
            engine.Animations.Tick();
            Assert.Equal(new TipContent("Resync", Reason: "No beat from the engine"), ResyncTipOf(view));
        }

        engine.Receive(4.5);
        engine.Animations.Tick();
        Assert.Equal(new TipContent("Resync"), ResyncTipOf(view));
    }

    [AvaloniaFact]
    public void ResyncTip_LanguageChangedTwoTimes_IsInTheNewLanguageAlsoWhileTheBeatIsLost()
    {
        using var engine = new FakeEngineBeats();
        engine.Provider.GetRequiredService<LanguageWatcher>().Attach();
        var state = engine.Provider.GetRequiredService<InterfaceState>();
        var view = ShowPanel(engine.Provider.GetRequiredService<MasterBeatTempo>());

        engine.Receive(1260.3);
        engine.Animations.Tick();
        LanguageScope.ChangeTwoTimes(
            state,
            () => Assert.Equal(new TipContent("重新对齐"), ResyncTipOf(view)),
            () => Assert.Equal(new TipContent("Resync"), ResyncTipOf(view)));

        engine.Advance(1000);
        engine.Animations.Tick();
        LanguageScope.ChangeTwoTimes(
            state,
            () => Assert.Equal(new TipContent("重新对齐", Reason: "没有来自渲染引擎的节拍"), ResyncTipOf(view)),
            () => Assert.Equal(new TipContent("Resync", Reason: "No beat from the engine"), ResyncTipOf(view)));
    }
}
