using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

public class VideoPlayerModulationViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (VideoPlayer Player, CMiX.Studio.Avalonia.Views.VideoPlayer View) Show()
    {
        var provider = TestServiceProviderFactory.Create();
        var player = (VideoPlayer)provider.GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));

        var view = new CMiX.Studio.Avalonia.Views.VideoPlayer { DataContext = player };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 700 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (player, view);
    }

    private static ToggleButtonCMiX PlayToggle(CMiX.Studio.Avalonia.Views.VideoPlayer view) =>
        view.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => (t.Content as string) == "Play");

    private static ButtonMomentary DoSeekButton(CMiX.Studio.Avalonia.Views.VideoPlayer view) =>
        view.GetVisualDescendants().OfType<ButtonMomentary>().Single();

    [AvaloniaFact]
    public void Show_PlayToggle_HasAModulatorAssignButtonAtItsRight()
    {
        var (player, view) = Show();

        var toggle = PlayToggle(view);

        var assign = toggle.FindAncestorOfType<FrameModulatable>()!
            .GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();
        Assert.Same(player.ModulatorManager, assign.ModulatorManager);
        Assert.True(assign.TranslatePoint(new Point(0, 0), view)!.Value.X > toggle.TranslatePoint(new Point(0, 0), view)!.Value.X);
    }

    [AvaloniaFact]
    public void PlayToggle_APlayingValue_FollowsIt()
    {
        var (player, view) = Show();
        var toggle = PlayToggle(view);
        Assert.True(toggle.IsChecked);

        player.Playing.Value = false;
        Dispatcher.UIThread.RunJobs();

        Assert.False(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void Click_PlayToggleWhileAModulatorIsBound_ChangesNothing()
    {
        var (player, view) = Show();
        player.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)player.ModulatorManager.ManagerData.Items[0];
        var gate = lfo.Outputs.Single(o => o is ModulatorOutput<bool>);
        var toggle = PlayToggle(view);
        Assert.True(toggle.IsHitTestVisible);

        player.Playing.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, gate));
        TestServiceProviderFactory.Pump();

        Assert.False(toggle.IsHitTestVisible);
    }

    [AvaloniaFact]
    public void Show_PlayAndDoSeek_KeepTheCaptionSpaceAndTheWidthOfAValueRow()
    {
        var (_, view) = Show();
        var play = PlayToggle(view);
        var doSeek = DoSeekButton(view);
        var seekFrame = view.GetVisualDescendants().OfType<Border>()
            .First(b => b.Name == "mainBorder" && b.FindAncestorOfType<DragValue>() is not null);

        double Left(Control c) => c.TranslatePoint(new Point(0, 0), view)!.Value.X;

        Assert.Equal(Left(seekFrame), Left(play), 1);
        Assert.Equal(Left(seekFrame), Left(doSeek), 1);
        Assert.Equal(play.Bounds.Width, doSeek.Bounds.Width, 1);
    }

    [AvaloniaFact]
    public void Show_PlayAndDoSeek_AreOnePanelWithRoundedTopAndBottom()
    {
        var (_, view) = Show();
        var play = PlayToggle(view);
        var doSeek = DoSeekButton(view);

        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(play));
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(doSeek));

        var gap = doSeek.TranslatePoint(new Point(0, 0), view)!.Value.Y
                  - (play.TranslatePoint(new Point(0, 0), view)!.Value.Y + play.Bounds.Height);
        Assert.Equal((double)global::Avalonia.Application.Current!.FindResource("SpacingStitched")!, gap, 1);
    }

    [AvaloniaFact]
    public void Show_SeekTarget_IsAModulatableSliderFromZeroToOne()
    {
        var (player, view) = Show();

        var seek = view.GetVisualDescendants().OfType<SliderCMiX>().Single(d => d.Caption == "Seek Target");

        Assert.Equal(0, seek.Minimum);
        Assert.Equal(1, seek.Maximum);
        Assert.IsType<ButtonModulatorAssign>(seek.TrailingContent);
        Assert.Same(player.ModulatorManager, ((ButtonModulatorAssign)seek.TrailingContent!).ModulatorManager);
    }

    [AvaloniaFact]
    public void Show_DoSeek_HasAModulatorAssignButtonAtItsRight()
    {
        var (player, view) = Show();

        var doSeek = DoSeekButton(view);

        var assign = doSeek.FindAncestorOfType<FrameModulatable>()!
            .GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();
        Assert.Same(player.ModulatorManager, assign.ModulatorManager);
        Assert.True(assign.TranslatePoint(new Point(0, 0), view)!.Value.X > doSeek.TranslatePoint(new Point(0, 0), view)!.Value.X);
    }

    [AvaloniaFact]
    public void Press_DoSeekWhileAModulatorIsBound_ChangesNothing()
    {
        var (player, view) = Show();
        player.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        var lfo = (LFOModulator)player.ModulatorManager.ManagerData.Items[0];
        var gate = lfo.Outputs.Single(o => o is ModulatorOutput<bool>);
        var doSeek = DoSeekButton(view);
        Assert.True(doSeek.IsHitTestVisible);

        player.DoSeek.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, gate));
        TestServiceProviderFactory.Pump();

        Assert.False(doSeek.IsHitTestVisible);
    }

    [AvaloniaFact]
    public void Show_TheView_HasTheAddModulatorList()
    {
        var (_, view) = Show();

        Assert.Contains(view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier>(), m => m.Caption == "Add Modulator");
    }

    [AvaloniaFact]
    public void Show_SpeedAndVolume_AreAModulatableDragValueAndSliderFromZero()
    {
        var (_, view) = Show();

        var speed = view.GetVisualDescendants().OfType<DragValue>().Single(d => d.Caption == "Speed");
        var volume = view.GetVisualDescendants().OfType<SliderCMiX>().Single(s => s.Caption == "Volume");

        Assert.Equal(0, speed.Minimum);
        Assert.Equal(0, volume.Minimum);
        Assert.Equal(1, volume.Maximum);
        Assert.IsType<ButtonModulatorAssign>(speed.TrailingContent);
        Assert.IsType<ButtonModulatorAssign>(volume.TrailingContent);
    }

    [AvaloniaFact]
    public void Show_PlayModeAndDirection_FollowTheValuesOfThePlayer()
    {
        var (player, view) = Show();
        var combos = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().ToList();

        player.PlayMode.Value = CMiX.Hap.Playback.PlayMode.PingPong;
        player.Direction.Value = CMiX.Hap.Playback.PlayDirection.Backward;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(CMiX.Hap.Playback.PlayMode.PingPong, combos.Single(c => c.Caption == "Play Mode").SelectedItem);
        Assert.Equal(CMiX.Hap.Playback.PlayDirection.Backward, combos.Single(c => c.Caption == "Direction").SelectedItem);
    }

    [AvaloniaFact]
    public void Show_AVideoThatIsNotHap_GreysOutDirectionAndTheHapPlayModes()
    {
        var (player, view) = Show();
        using var folder = CMiX.Core.Tests.Support.TempFolder.Create("video-player-view");
        var path = Path.Combine(folder.Path, "clip.mp4");
        File.WriteAllText(path, "not a mov");

        player.AssetSelector.SetAssetFromPath(path);
        Dispatcher.UIThread.RunJobs();

        var combos = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().ToList();
        var direction = combos.Single(c => c.Caption == "Direction");
        var playMode = combos.Single(c => c.Caption == "Play Mode");
        Assert.False(direction.IsEffectivelyEnabled);
        Assert.Equal("HAP only", ToolTip.GetTip(Row(view, "Direction")));
        Assert.True(playMode.IsEffectivelyEnabled);
        Assert.Equal(new object[] { CMiX.Hap.Playback.PlayMode.PingPong, CMiX.Hap.Playback.PlayMode.PlayOnceAndEject }, playMode.DisabledItems!.Cast<object>());
    }

    private static string HapFixture => Path.Combine(AppContext.BaseDirectory, "Assets", "Fixtures", "hap-noaudio.mov");

    // The control that shows the caption: a DragValue, a SliderCMiX or a ComboBoxCaptioned.
    private static Control Captioned(CMiX.Studio.Avalonia.Views.VideoPlayer view, string caption)
    {
        var combo = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().SingleOrDefault(c => c.Caption == caption);
        if (combo is not null)
            return combo;

        var slider = view.GetVisualDescendants().OfType<SliderCMiX>().SingleOrDefault(s => s.Caption == caption);
        if (slider is not null)
            return slider;

        return view.GetVisualDescendants().OfType<DragValue>().Single(d => d.Caption == caption);
    }

    // The control of the view that carries the caption: a Modulatable editor holds its DragValue or its SliderCMiX, a ComboBoxEnumValue its ComboBoxCaptioned.
    private static Control Row(CMiX.Studio.Avalonia.Views.VideoPlayer view, string caption)
    {
        var captioned = Captioned(view, caption);
        var modulatable = captioned.FindAncestorOfType<UserControlLimitedModulatable>();
        if (modulatable is not null)
            return modulatable;

        var enumValue = captioned.FindAncestorOfType<CMiX.Studio.Avalonia.Views.ComboBoxEnumValue>();
        if (enumValue is not null)
            return enumValue;

        return captioned;
    }

    private static void AssertEnabled(CMiX.Studio.Avalonia.Views.VideoPlayer view, string caption, bool enabled)
    {
        Assert.Equal(enabled, Row(view, caption).IsEnabled);
        Assert.Equal(enabled, Captioned(view, caption).IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Show_AHapClip_GreysOutOnlyFPS()
    {
        var (player, view) = Show();

        player.AssetSelector.SetAssetFromPath(HapFixture);
        Dispatcher.UIThread.RunJobs();

        AssertEnabled(view, "Speed", true);
        AssertEnabled(view, "Volume", true);
        AssertEnabled(view, "Direction", true);
        AssertEnabled(view, "FPS", false);
    }

    [AvaloniaFact]
    public void Show_AVideoThatIsNotHap_GreysOutDirectionAndFPS()
    {
        var (player, view) = Show();
        using var folder = CMiX.Core.Tests.Support.TempFolder.Create("video-player-view");
        var path = Path.Combine(folder.Path, "clip.mp4");
        File.WriteAllText(path, "not a mov");

        player.AssetSelector.SetAssetFromPath(path);
        Dispatcher.UIThread.RunJobs();

        AssertEnabled(view, "Speed", true);
        AssertEnabled(view, "Volume", true);
        AssertEnabled(view, "Direction", false);
        AssertEnabled(view, "FPS", false);
    }

    [AvaloniaFact]
    public void Show_AFolder_GreysOutSpeedVolumeAndDirection()
    {
        var (player, view) = Show();
        using var folder = CMiX.Core.Tests.Support.TempFolder.Create("video-player-view");

        player.AssetSelector.SetAssetFromPath(folder.Path);
        Dispatcher.UIThread.RunJobs();

        AssertEnabled(view, "Speed", false);
        AssertEnabled(view, "Volume", false);
        AssertEnabled(view, "Direction", false);
        AssertEnabled(view, "FPS", true);
    }

    [AvaloniaFact]
    public void Show_SpeedVolumeAndFPS_SayWhyTheyCanBeGrey()
    {
        var (_, view) = Show();

        Assert.Equal("Not for an image sequence", ToolTip.GetTip(Row(view, "Speed")));
        Assert.Equal("Not for an image sequence", ToolTip.GetTip(Row(view, "Volume")));
        Assert.Equal("Image sequences only", ToolTip.GetTip(Row(view, "FPS")));
        Assert.True(ToolTip.GetShowOnDisabled(Row(view, "Speed")));
        Assert.True(ToolTip.GetShowOnDisabled(Row(view, "Volume")));
        Assert.True(ToolTip.GetShowOnDisabled(Row(view, "FPS")));
    }

    [AvaloniaFact]
    public void Show_TheControls_AreOrderedByHowManyKindsUseThem()
    {
        var (_, view) = Show();
        double Top(string caption) => Row(view, caption).TranslatePoint(new Point(0, 0), view)!.Value.Y;
        var path = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Assets.ComboBoxAssetPath>().Single();

        Assert.True(DoSeekButton(view).TranslatePoint(new Point(0, 0), view)!.Value.Y < path.TranslatePoint(new Point(0, 0), view)!.Value.Y);
        Assert.True(path.TranslatePoint(new Point(0, 0), view)!.Value.Y < Top("Seek Target"));
        Assert.True(Top("Seek Target") < Top("Play Mode"));
        Assert.True(Top("Play Mode") < Top("Speed"));
        Assert.True(Top("Speed") < Top("Volume"));
        Assert.True(Top("Volume") < Top("Direction"));
        Assert.True(Top("Direction") < Top("FPS"));
    }

    [AvaloniaFact]
    public void Show_TheAssetPath_ListsTheVideosAndTheFolders()
    {
        var (player, view) = Show();
        using var folder = CMiX.Core.Tests.Support.TempFolder.Create("video-player-view");
        var video = Path.Combine(folder.Path, "clip.mp4");
        File.WriteAllText(video, "not a mov");
        var sequence = Directory.CreateDirectory(Path.Combine(folder.Path, "frames")).FullName;

        player.AssetSelector.SetAssetFromPath(video);
        player.AssetSelector.SetAssetFromPath(sequence);
        Dispatcher.UIThread.RunJobs();

        var items = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Assets.ComboBoxAssetPath>().Single()
            .ItemsSource!.Cast<CMiX.Core.Assets.IAsset>().ToList();
        Assert.Contains(items, a => a is CMiX.Core.Assets.FileAsset);
        Assert.Contains(items, a => a is CMiX.Core.Assets.FolderAsset);
    }

    [AvaloniaFact]
    public void Show_WithoutAFile_KeepsEveryHapOptionEnabled()
    {
        var (_, view) = Show();

        var combos = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().ToList();
        Assert.True(combos.Single(c => c.Caption == "Direction").IsEffectivelyEnabled);
        Assert.Empty(combos.Single(c => c.Caption == "Play Mode").DisabledItems!.Cast<object>());
    }
}
