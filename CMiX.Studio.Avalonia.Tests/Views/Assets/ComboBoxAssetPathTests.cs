using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Assets;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Assets;
using CMiX.UI.FileDrop;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets;

// The path a user chooses or drops becomes an asset of the repository.
public class ComboBoxAssetPathTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("assets");

    private readonly TestWindows windows = new();

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    private sealed class Dropper : ComboBoxAssetPath
    {
        public void Drop(IReadOnlyList<string> paths) => OnPathsDropped(paths);
    }

    // Stands for the file dialog: the Browse button gets the path that the user would pick.
    private sealed class BrowsingTo : ComboBoxAssetPath
    {
        private readonly string? _picked;

        public BrowsingTo(string? picked) => _picked = picked;

        protected override Task<string?> BrowseAsync() => Task.FromResult(_picked);
    }

    private void ClickBrowse(Control selector)
    {
        var window = windows.Add(new Window { Content = selector, Width = 400, Height = 100 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        selector.GetVisualDescendants().OfType<Button>().Single(b => b.GetType() == typeof(Button)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static CMiX.Core.Texturing.Sources.Image NewImage() =>
        (CMiX.Core.Texturing.Sources.Image)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.Image));

    [AvaloniaFact]
    public void Browse_TheAssetOfAnImage_AsksForTheImageFileTypes()
    {
        var image = NewImage();
        var selector = new ComboBoxAssetPath();

        selector.DataContext = image.AssetSelector;

        Assert.Equal("Assets", selector.FileTypeName);
        Assert.Equal(AssetTypes.ExtensionsOf(AssetKind.Image), selector.Extensions);
        Assert.Equal("Filename", selector.Caption);
    }

    private static CMiX.Core.Texturing.Sources.VideoPlayer NewVideoPlayer() =>
        (CMiX.Core.Texturing.Sources.VideoPlayer)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.VideoPlayer));

    [AvaloniaFact]
    public void Browse_TheAssetOfAVideoPlayer_AsksForTheVideoAndTheImageFileTypes()
    {
        var player = NewVideoPlayer();
        var selector = new ComboBoxAssetPath();

        selector.DataContext = player.AssetSelector;

        Assert.Equal(AssetTypes.ExtensionsOf(AssetKind.Video).Concat(AssetTypes.ExtensionsOf(AssetKind.Image)), selector.Extensions);
    }

    [AvaloniaFact]
    public void Drop_AnImageOnTheBoxOfAVideoPlayer_SelectsItsFolder()
    {
        var player = NewVideoPlayer();
        var frames = temp.Folder("frames");
        var image = Path.Combine(frames, "frame_0001.png");
        File.WriteAllText(image, "x");
        var selector = new Dropper { DataContext = player.AssetSelector };

        selector.Drop([image]);

        Assert.Contains(player.AssetSelector.AssetRepository.ImageSequences, s => s.FilePath == frames);
        Assert.Equal(frames, player.AssetSelector.FilePath.Value);
        Assert.Equal(frames, player.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Drop_TwoImagesOfOneFolderOnTheBoxOfAVideoPlayer_AddsOneMedia()
    {
        var player = NewVideoPlayer();
        var frames = temp.Folder("frames");
        var first = Path.Combine(frames, "frame_0001.png");
        var second = Path.Combine(frames, "frame_0002.png");
        File.WriteAllText(first, "x");
        File.WriteAllText(second, "x");
        var selector = new Dropper { DataContext = player.AssetSelector };

        selector.Drop([first]);
        selector.Drop([second]);

        var media = Assert.Single(player.AssetSelector.AssetRepository.Media);
        Assert.Equal(frames, media.FilePath);
    }

    [AvaloniaFact]
    public void Drop_AFolderOnTheBoxOfAVideoPlayer_SelectsTheFolder()
    {
        var player = NewVideoPlayer();
        var frames = temp.Folder("frames");
        var selector = new Dropper { DataContext = player.AssetSelector };

        selector.Drop([frames]);

        Assert.Contains(player.AssetSelector.AssetRepository.ImageSequences, s => s.FilePath == frames);
        Assert.Equal(frames, player.AssetSelector.FilePath.Value);
    }

    [AvaloniaFact]
    public void Drop_AVideoOnTheBoxOfAnImage_AddsNothing()
    {
        var image = NewImage();
        var video = temp.File("clip.mp4");
        var selector = new Dropper { DataContext = image.AssetSelector };

        selector.Drop([video]);

        Assert.Null(image.AssetSelector.AssetRepository.FindByPath(video));
        Assert.Null(image.AssetSelector.Asset);
    }

    [AvaloniaFact]
    public void Drop_AKnownVideoOnTheBoxOfAnImage_KeepsItsPath()
    {
        var image = NewImage();
        var still = temp.File("still.png");
        var video = temp.File("clip.mp4");
        image.AssetSelector.AssetRepository.Add(new FileAsset(video, AssetKind.Video));
        image.AssetSelector.SetAssetFromPath(still);
        var selector = new Dropper { DataContext = image.AssetSelector };

        selector.Drop([video]);
        selector.Drop([video]);

        Assert.Equal(still, image.AssetSelector.FilePath.Value);
        Assert.Equal(still, image.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Drop_AKnownVideoAndAnImageOnTheBoxOfAnImage_SelectsTheImage()
    {
        var image = NewImage();
        var still = temp.File("still.png");
        var video = temp.File("clip.mp4");
        image.AssetSelector.AssetRepository.Add(new FileAsset(video, AssetKind.Video));
        var selector = new Dropper { DataContext = image.AssetSelector };

        selector.Drop([video, still]);

        Assert.Equal(still, image.AssetSelector.FilePath.Value);
        Assert.Equal(still, image.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Choose_APath_SelectsItsAsset()
    {
        var image = NewImage();
        var path = temp.File("one.png");
        var selector = new ComboBoxAssetPath { DataContext = image.AssetSelector };

        selector.ChoosePath(path);

        Assert.NotNull(image.AssetSelector.AssetRepository.FindByPath(path));
        Assert.Equal(path, image.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Drop_SeveralFiles_AddsThemAndSelectsTheFirst()
    {
        var image = NewImage();
        var first = temp.File("first.png");
        var second = temp.File("second.png");
        var selector = new Dropper { DataContext = image.AssetSelector };

        selector.Drop([first, second]);

        var repository = image.AssetSelector.AssetRepository;
        Assert.NotNull(repository.FindByPath(first));
        Assert.NotNull(repository.FindByPath(second));
        Assert.Equal(first, image.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Browse_ToAFolder_AddsAnImageSequenceAndSelectsIt()
    {
        var player = (CMiX.Core.Texturing.Sources.VideoPlayer)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.VideoPlayer));
        var frames = temp.Folder("frames");
        var selector = new BrowsingTo(frames) { DataContext = player.AssetSelector, Accepts = FileDropMode.Folders };

        ClickBrowse(selector);

        Assert.Contains(player.AssetSelector.AssetRepository.ImageSequences, s => s.FilePath == frames);
        Assert.Equal(frames, player.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Browse_ToAFile_AddsTheAssetAndSelectsIt()
    {
        var image = NewImage();
        var path = temp.File("browsed.png");
        var selector = new BrowsingTo(path) { DataContext = image.AssetSelector };

        ClickBrowse(selector);

        Assert.NotNull(image.AssetSelector.AssetRepository.FindByPath(path));
        Assert.Equal(path, image.AssetSelector.Asset.FilePath);
    }

    [AvaloniaFact]
    public void Browse_ACancelledDialog_ChangesNothing()
    {
        var image = NewImage();
        var selector = new BrowsingTo(null) { DataContext = image.AssetSelector };

        ClickBrowse(selector);

        Assert.Empty(image.AssetSelector.AssetRepository.Images);
    }

    [AvaloniaFact]
    public void Drop_AFileOfAnUnknownTypeOnTheBox_AddsNothing()
    {
        var image = NewImage();
        var text = temp.File("notes.txt");
        var selector = new Dropper { DataContext = image.AssetSelector };

        selector.Drop([text]);

        Assert.Null(image.AssetSelector.AssetRepository.FindByPath(text));
    }

    [AvaloniaFact]
    public void Menu_OfTheBoxOfAnImage_CopiesPastesAndResetsTheFile()
    {
        var image = NewImage();
        var first = temp.File("first.png");
        var second = temp.File("second.png");
        var view = new CMiX.Studio.Avalonia.Views.Image { DataContext = image };
        windows.Add(new Window { Content = view, Width = 400, Height = 200 }).Show();
        Dispatcher.UIThread.RunJobs();
        var selector = view.GetVisualDescendants().OfType<ComboBoxAssetPath>().Single();
        IValueText text = selector;
        Assert.False(text.CanCopyValueText());

        text.PasteValueText(first);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(first, text.CopyValueText());
        text.PasteValueText(second);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(second, text.CopyValueText());

        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(selector)!.Items, "value.reset"));

        Assert.Equal(string.Empty, image.AssetSelector.FilePath.Value);
        Assert.Null(image.AssetSelector.Asset);
        Assert.False(text.CanCopyValueText());
    }
}
