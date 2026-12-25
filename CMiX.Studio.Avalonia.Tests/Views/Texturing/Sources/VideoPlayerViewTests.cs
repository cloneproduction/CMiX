using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Assets;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

public class VideoPlayerViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_PlayAndDoSeek_AreAboveTheComboBoxPath()
    {
        var provider = TestServiceProviderFactory.Create();
        var player = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.VideoPlayer));
        var view = new CMiX.Studio.Avalonia.Views.VideoPlayer { DataContext = player };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var play = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Toggles.ToggleButtonCMiX>().Single(t => (t.Content as string) == "Play");
        var doSeek = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonMomentary>().Single();
        var pathSelector = view.GetVisualDescendants().OfType<ComboBoxAssetPath>().Single();

        var playY = play.TranslatePoint(new Point(0, 0), view)!.Value.Y;
        var doSeekY = doSeek.TranslatePoint(new Point(0, 0), view)!.Value.Y;
        var pathY = pathSelector.TranslatePoint(new Point(0, 0), view)!.Value.Y;
        Assert.True(playY < doSeekY);
        Assert.True(doSeekY < pathY);
    }

    [AvaloniaFact]
    public void Show_EveryModulatableRow_KeepsItsCaption()
    {
        var player = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.VideoPlayer));
        var view = new CMiX.Studio.Avalonia.Views.VideoPlayer { DataContext = player };
        windows.Add(new Window { Content = view, Width = 500, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();

        // The first one is the transport, which holds Play and Do Seek and has no caption.
        Assert.Equal(["", "Play", "Do Seek", "Seek Position", "Speed", "Volume"], ModulatableCaptions.Of(view));
    }

    // The user picks a video in the file dialog. The video must appear in the list and be selected.
    [AvaloniaFact]
    public void Choose_AVideoFile_AddsItToTheListAndSelectsIt()
    {
        var provider = TestServiceProviderFactory.Create();
        var player = (CMiX.Core.Texturing.Sources.VideoPlayer)provider.GetRequiredService<ControlFactory>()
            .Create(typeof(CMiX.Core.Texturing.Sources.VideoPlayer));
        var view = new CMiX.Studio.Avalonia.Views.VideoPlayer { DataContext = player };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        using var temp = TempFolder.Create("test");
        var file = temp.File("clip.mp4");
        var pathSelector = view.GetVisualDescendants().OfType<ComboBoxAssetPath>().Single();
        var combo = pathSelector.GetVisualDescendants().OfType<ComboBox>().Single();

        pathSelector.ChoosePath(file);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(file, player.AssetSelector.Asset?.FilePath);
        Assert.Contains(player.AssetSelector.AssetRepository.Videos, v => v.FilePath == file);
        Assert.Equal(file, (combo.SelectedItem as CMiX.Core.Assets.IAsset)?.FilePath);
    }
}
