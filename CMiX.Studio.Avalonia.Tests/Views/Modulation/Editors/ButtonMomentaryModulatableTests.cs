// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class ButtonMomentaryModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly VideoPlayer player =
        (VideoPlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));
    private readonly ButtonMomentaryModulatable editor = new() { Caption = "Run" };
    private readonly Window window;

    public ButtonMomentaryModulatableTests()
    {
        editor.DataContext = player.DoSeek;
        var parent = new StackPanel { Children = { editor } };
        UserControlModulatable.SetModulatorManager(parent, player.ModulatorManager);
        window = windows.Add(new Window { Content = parent, Width = 400, Height = 100 });
        window.Show();
        window.Settle();
    }

    public void Dispose() => windows.Dispose();

    private ButtonMomentary Inner => editor.GetVisualDescendants().OfType<ButtonMomentary>().Single();

    private ButtonModulatorAssign Assign => editor.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();

    private Rect BoundsInEditor(Control control) =>
        new(control.TranslatePoint(new Point(0, 0), editor)!.Value, control.Bounds.Size);

    private void Modulate()
    {
        player.ModulatorManager.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)player.ModulatorManager.ManagerData.Items[0];
        var gate = lfo.Outputs.Single(output => output is ModulatorOutput<bool>);
        player.DoSeek.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, gate));
        window.Settle();
    }

    [AvaloniaFact]
    public void Caption_OfTheEditor_IsTheTextOfTheButton()
    {
        Assert.Equal("Run", Inner.Content);

        editor.Caption = "Hold";

        Assert.Equal("Hold", Inner.Content);
    }

    [AvaloniaFact]
    public void Press_TheButton_IsOnOnlyWhileHeld()
    {
        window.MouseDown(window.CenterOf(Inner), MouseButton.Left);
        Assert.True(player.DoSeek.Value);

        window.MouseUp(window.CenterOf(Inner), MouseButton.Left);
        Assert.False(player.DoSeek.Value);
    }

    [AvaloniaFact]
    public void Press_WhileAModulatorDrivesTheValue_ChangesNothing()
    {
        Modulate();

        window.MouseDown(window.CenterOf(Inner), MouseButton.Left);

        Assert.False(Inner.IsHitTestVisible);
        Assert.False(player.DoSeek.Value);
        window.MouseUp(window.CenterOf(Inner), MouseButton.Left);
    }

    [AvaloniaFact]
    public void Position_OfTheEditor_ReachesTheButton()
    {
        Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(Inner));

        PositionedControl.SetPosition(editor, ControlPosition.Top);
        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(Inner));

        PositionedControl.SetPosition(editor, ControlPosition.Bottom);
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(Inner));
    }

    [AvaloniaFact]
    public void Show_TheEditor_BindsTheButtonAndTheAssignButtonToTheValue()
    {
        Assert.Same(player.DoSeek.ResetCommand, Inner.ResetCommand);
        Assert.Same(player.DoSeek, Assign.DataContext);
        Assert.Same(player.ModulatorManager, Assign.ModulatorManager);
    }

    [AvaloniaFact]
    public void Show_AtAFixedWidth_PutsTheButtonAndTheAssignButtonInTheValueColumn()
    {
        Assert.Equal(new Size(400, 24), editor.Bounds.Size);
        Assert.Equal(new Rect(160, 0, 216, 24), BoundsInEditor(Inner));
        Assert.Equal(new Rect(376, 0, 24, 24), BoundsInEditor(Assign));
    }

    [AvaloniaFact]
    public void Show_WithNoModulatorManager_GivesTheButtonTheWholeValueColumn()
    {
        UserControlModulatable.SetModulatorManager((Control)editor.Parent!, null!);
        window.Settle();

        Assert.False(Assign.IsVisible);
        Assert.Equal(new Rect(160, 0, 240, 24), BoundsInEditor(Inner));
    }

    [AvaloniaFact]
    public void Caption_LanguageChangedTwoTimes_IsDrawnInTheLanguageAtOnce()
    {
        for (var i = 0; i < 2; i++)
        {
            LanguageScope.Run(new() { ["Run"] = "运行" }, () =>
            {
                Assert.Equal("运行", Inner.Content);
                Assert.Equal("Run", editor.Caption);
            });
            Assert.Equal("Run", Inner.Content);
        }
    }
}
