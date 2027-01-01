// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using PlayerTransport = CMiX.Studio.Avalonia.Views.Texturing.PlayerTransport;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class ToggleButtonModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly ModulatorOutputScreen screen = new();
    private readonly VideoPlayer player;
    private readonly ToggleButtonModulatable editor = new() { Caption = "Run" };
    private readonly Window window;

    public ToggleButtonModulatableTests()
    {
        player = screen.Create<VideoPlayer>();
        editor.DataContext = player.Playing;
        var parent = new StackPanel { Children = { editor } };
        UserControlModulatable.SetModulatorManager(parent, player.ModulatorManager);
        window = windows.Add(new Window { Content = parent, Width = 400, Height = 100 });
        window.Show();
        window.Settle();
    }

    public void Dispose()
    {
        windows.Dispose();
        screen.Dispose();
    }

    private ToggleButtonCMiX Inner => editor.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single();

    private ButtonModulatorAssign Assign => editor.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();

    private Rect BoundsInEditor(Control control) =>
        new(control.TranslatePoint(new Point(0, 0), editor)!.Value, control.Bounds.Size);

    private void Modulate()
    {
        player.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)player.ModulatorManager.ManagerData.Items[0];
        var gate = lfo.Outputs.Single(output => output is ModulatorOutput<bool>);
        player.Playing.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, gate));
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
    public void Click_TheButton_KeepsTheNewValue()
    {
        player.Playing.Value = false;

        window.Click(Inner);
        Assert.True(player.Playing.Value);

        window.Click(Inner);
        Assert.False(player.Playing.Value);
    }

    [AvaloniaFact]
    public void Click_WhileAModulatorDrivesTheValue_ChangesNothing()
    {
        player.Playing.Value = false;
        Modulate();

        window.Click(Inner);

        Assert.False(Inner.IsHitTestVisible);
        Assert.False(player.Playing.Value);
    }

    [AvaloniaFact]
    public void IconKeys_OfTheEditor_ReachTheButton()
    {
        ContentIconLead.SetIconKey(editor, "Play");
        ContentIconLead.SetIconKeyChecked(editor, "Pause");

        Assert.Equal("Play", ContentIconLead.GetIconKey(Inner));
        Assert.Equal("Pause", ContentIconLead.GetIconKeyChecked(Inner));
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
        Assert.Same(player.Playing.ResetCommand, Inner.ResetCommand);
        Assert.Same(player.Playing, Assign.DataContext);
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
        ContentIconLead.SetIconKey(editor, "Play");

        for (var i = 0; i < 2; i++)
        {
            LanguageScope.Run(new() { ["Run"] = "运行" }, () =>
            {
                Assert.Equal("运行", Inner.Content);
                Assert.Equal("Run", editor.Caption);
                Assert.Equal("Play", ContentIconLead.GetIconKey(Inner));
            });
            Assert.Equal("Run", Inner.Content);
        }
    }

    // The toggle shows the state of the engine.

    [AvaloniaFact]
    public void Frame_AModulatedValueWithAFreshOutput_ShowsTheOutput()
    {
        player.Playing.Value = false;
        var modulator = Bind(player);
        var transport = new PlayerTransport { DataContext = player };
        screen.ShowWithContext(transport);
        var shown = transport.GetVisualDescendants().OfType<ToggleButtonModulatable>().Single();

        foreach (var (state, iconKey) in new[] { (true, "Pause"), (false, "Play"), (true, "Pause") })
        {
            screen.Receive(modulator, state);
            screen.RunFrames();

            AssertShows(shown, state);
            AssertIcon(shown, iconKey);
            Assert.False(player.Playing.Value);
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Frame_AfterTheOutputStopsAndComesBack_ShowsTheStoredValueThenTheOutput(bool stored)
    {
        player.Playing.Value = stored;
        var modulator = Bind(player);
        var shown = ShowWithContext(player);

        for (var round = 0; round < 2; round++)
        {
            screen.Receive(modulator, !stored);
            screen.RunFrames();
            AssertShows(shown, !stored);

            screen.PassOneSecond();
            screen.RunFrames();
            AssertShows(shown, stored);
            Assert.Equal(stored, player.Playing.Value);
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Frame_AValueWithNoModulator_ReadsNothing(bool stored)
    {
        player.Playing.Value = stored;
        var shown = ShowWithContext(player);

        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        AssertShows(shown, stored);
        Assert.Equal(stored, player.Playing.Value);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void SetModulator_ToNone_ShowsTheStoredValueAndIsEditable(bool stored)
    {
        player.Playing.Value = stored;
        var shown = ShowWithContext(player);

        for (var round = 0; round < 2; round++)
        {
            var modulator = Bind(player);
            screen.Receive(modulator, !stored);
            screen.RunFrames();
            AssertShows(shown, !stored);
            Assert.False(InnerOf(shown).IsHitTestVisible);

            player.Playing.SetModulatorCommand.Execute(null);
            AssertShows(shown, stored);
            var reads = screen.ReadCount;
            screen.RunFrames();

            AssertShows(shown, stored);
            Assert.True(InnerOf(shown).IsHitTestVisible);
            Assert.Equal(stored, player.Playing.Value);
            Assert.Equal(reads, screen.ReadCount);
        }
    }

    [AvaloniaFact]
    public void DataContext_AnotherValue_ShowsTheOutputOfThatValue()
    {
        var other = screen.Create<VideoPlayer>();
        player.Playing.Value = false;
        other.Playing.Value = true;
        var modulator = Bind(player);
        var otherModulator = Bind(other);
        var shown = ShowWithContext(player);
        screen.Receive(modulator, true);
        screen.Receive(otherModulator, false);
        screen.RunFrames();
        AssertShows(shown, true);

        shown.DataContext = other.Playing;
        Assert.Null(InnerOf(shown).ShownValue);
        screen.RunFrames();

        AssertShows(shown, false);
        Assert.False(player.Playing.Value);
        Assert.True(other.Playing.Value);
    }

    [AvaloniaFact]
    public void Content_TheToggleLeavesTheWindowAndComesBack_ReadsNothingThenShowsTheOutput()
    {
        player.Playing.Value = false;
        var modulator = Bind(player);
        var shown = ShowWithContext(player);

        for (var round = 0; round < 2; round++)
        {
            screen.Receive(modulator, true);
            screen.RunFrames();
            AssertShows(shown, true);

            screen.Window.Content = null;
            Assert.Null(InnerOf(shown).ShownValue);
            var reads = screen.ReadCount;
            screen.RunFrames();
            Assert.Equal(reads, screen.ReadCount);

            screen.Window.Content = shown;
            screen.Receive(modulator, true);
            screen.RunFrames();
            AssertShows(shown, true);
            Assert.False(player.Playing.Value);
        }
    }

    // The last lines change the value, so the test shows that each check can fail.
    [AvaloniaFact]
    public async Task Frame_AFreshOutput_LeavesTheProjectUnchanged()
    {
        var source = screen.AddToTheProject<VideoPlayer>(MaskTexturesOf);
        source.Playing.Value = false;
        var modulator = Bind(source);
        var shown = ShowWithContext(source);
        var recorder = await screen.RecordMessages();
        var undo = screen.Provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var unsaved = screen.Provider.GetRequiredService<UnsavedChanges>();
        unsaved.MarkSaved();

        screen.Receive(modulator, true);
        screen.RunFrames();
        AssertShows(shown, true);
        screen.SendHeldValues();

        Assert.False(source.Playing.Value);
        Assert.Equal(0, undo.StepCount);
        Assert.Empty(recorder.Outgoing);
        Assert.False(unsaved.HasChanges);

        source.Playing.Value = true;
        screen.SendHeldValues();
        Assert.NotEmpty(recorder.Outgoing);
        Assert.Equal(1, undo.StepCount);
        Assert.True(unsaved.HasChanges);
    }

    private static PrefabManager MaskTexturesOf(Layer layer)
    {
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        return ((Entity)layer.ModelEntityManager.SelectedItem).Texture.MaskTexture.TextureManager;
    }

    private static LFOModulator Bind(VideoPlayer source) =>
        ModulatorOutputScreen.Bind(source.ModulatorManager, source.Playing);

    private ToggleButtonModulatable ShowWithContext(VideoPlayer source)
    {
        var shown = new ToggleButtonModulatable { DataContext = source.Playing };
        screen.ShowWithContext(shown);
        return shown;
    }

    private static ToggleButtonCMiX InnerOf(ToggleButtonModulatable shown) =>
        shown.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single();

    private static void AssertShows(ToggleButtonModulatable shown, bool state)
    {
        var classes = InnerOf(shown).Classes;
        Assert.Equal(state, classes.Contains(":checked"));
        Assert.Equal(!state, classes.Contains(":unchecked"));
    }

    private static void AssertIcon(ToggleButtonModulatable shown, string iconKey)
    {
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(iconKey, shown.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.Name == "PART_Icon").IconKey);
    }
}
