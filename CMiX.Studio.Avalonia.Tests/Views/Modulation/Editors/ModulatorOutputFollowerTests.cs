// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The follower gives a plain control the values of the engine.
public sealed class ModulatorOutputFollowerTests : IDisposable
{
    private readonly ModulatorOutputScreen screen = new();
    private readonly Blur blur;
    private readonly VideoPlayer player;
    private readonly Border control = new();

    public ModulatorOutputFollowerTests()
    {
        blur = screen.Create<Blur>();
        player = screen.Create<VideoPlayer>();
    }

    public void Dispose() => screen.Dispose();

    [AvaloniaFact]
    public void Frame_AWholeNumberWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = ModulatorOutputScreen.Bind(blur.ModulatorManager, blur.Samples);
        var shown = Follow(blur.Samples);

        foreach (var number in new[] { 7, -3 })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();

            Assert.Equal(number, shown[^1]);
        }
    }

    [AvaloniaFact]
    public void Frame_AnOnOrOffWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = ModulatorOutputScreen.Bind(player.ModulatorManager, player.Playing);
        var shown = Follow(player.Playing);

        foreach (var isOn in new[] { true, false, true })
        {
            screen.Receive(modulator, isOn);
            screen.RunFrames();

            Assert.Equal(isOn, shown[^1]);
        }
    }

    [AvaloniaFact]
    public void Frame_AValueWithNoModulator_ReadsNothing()
    {
        var shown = Follow(blur.Samples);

        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        Assert.All(shown, played => Assert.Null(played));
    }

    [AvaloniaFact]
    public void Frame_AValueOfAnotherKind_ReadsNothing()
    {
        screen.Receive(ModulatorOutputScreen.Bind(blur.ModulatorManager, blur.Samples), 7);
        var shown = Follow<bool>(blur.Samples);

        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        Assert.All(shown, played => Assert.Null(played));
    }

    [AvaloniaFact]
    public void Content_TheControlLeavesTheWindowAndComesBack_LeavesTheValueThenFollowsAgain()
    {
        var modulator = ModulatorOutputScreen.Bind(blur.ModulatorManager, blur.Samples);
        var shown = Follow(blur.Samples);

        foreach (var number in new[] { 7, 9 })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            Assert.Equal(number, shown[^1]);

            screen.Window.Content = null;
            Assert.Null(shown[^1]);
            var reads = screen.ReadCount;
            var calls = shown.Count;
            modulator = ModulatorOutputScreen.Bind(blur.ModulatorManager, blur.Samples);
            screen.RunFrames();
            Assert.Equal(reads, screen.ReadCount);
            Assert.Equal(calls, shown.Count);

            screen.Window.Content = control;
            screen.Receive(modulator, number + 1);
            screen.RunFrames();
            Assert.Equal(number + 1, shown[^1]);
        }
    }

    // Shows the control in the window. The list holds each value that the follower gives.
    private List<T?> Follow<T>(ModulatableValue<T> value) where T : struct => Follow<T>((object)value);

    private List<T?> Follow<T>(object context) where T : struct
    {
        var shown = new List<T?>();
        new ModulatorOutputFollower<T>(control, shown.Add);
        control.DataContext = context;
        screen.ShowWithContext(control);
        return shown;
    }
}
