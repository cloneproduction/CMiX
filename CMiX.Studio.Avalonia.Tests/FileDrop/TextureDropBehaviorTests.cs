using Avalonia.Headless.XUnit;
using CMiX.Core.Assets;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.FileDrop;
using CMiX.Studio.Avalonia.Session;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.UI.FileDrop;
using CMiX.Core.Tests.Support;
using Image = CMiX.Core.Texturing.Sources.Image;
using TextureDropBehavior = CMiX.Studio.Avalonia.FileDrop.TextureDropBehavior;

namespace CMiX.Studio.Avalonia.Tests.FileDrop
{
    // Files dropped on a texture list become textures that point to the files.
    public class TextureDropBehaviorTests : IDisposable
    {
        private readonly TempFolder temp = TempFolder.Create("drop");

        public void Dispose() => temp.Dispose();

        private sealed class Dropper : TextureDropBehavior
        {
            public void Drop(IReadOnlyList<string> paths) => OnPathsDropped(paths);
        }

        private static (PrefabManager Textures, UndoManager Undo, Dropper Dropper) Show()
        {
            var provider = TestServiceProviderFactory.Create();
            var textures = provider.GetRequiredService<PrefabManager>();
            var undo = provider.GetRequiredService<UndoManager>();
            return (textures, undo, new Dropper { PrefabManager = textures, PathDropRules = provider.GetRequiredService<PathDropRules>() });
        }

        [AvaloniaFact]
        public void Drop_AnImage_AddsAnImageTextureThatPointsToTheFile()
        {
            var (textures, _, dropper) = Show();
            var path = temp.File("one.png");

            dropper.Drop(new[] { path });

            var image = Assert.IsType<Image>(Assert.Single(textures.ManagerData.Items));
            Assert.Equal(path, image.AssetSelector.Asset.FilePath);
            Assert.Same(image, textures.SelectedItem);
        }

        [AvaloniaFact]
        public void Drop_AnImage_IsOneUndoStep()
        {
            var (textures, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.File("one.png") });
            undo.Undo();

            Assert.Empty(textures.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_ThreeFiles_IsOneUndoStep()
        {
            var (textures, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.File("one.png"), temp.File("two.png"), temp.File("clip.mp4") });
            Assert.Equal(3, textures.ManagerData.Items.Count);
            undo.Undo();

            Assert.Empty(textures.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Create_TheBehavior_AcceptsFilesAndFoldersByDefault()
        {
            Assert.Equal(FileDropMode.FilesAndFolders, new TextureDropBehavior().Mode);
        }

        [AvaloniaFact]
        public void Drop_AFolderWithImages_AddsASequencePlayerThatPointsToTheFolder()
        {
            var (textures, _, dropper) = Show();
            var folder = temp.Folder("frames", "frame_0001.png", "frame_0002.png");

            dropper.Drop(new[] { folder });

            var player = Assert.IsType<SequencePlayer>(Assert.Single(textures.ManagerData.Items));
            Assert.Equal(folder, player.AssetSelector.Asset.FilePath);
            Assert.IsType<ImageSequence>(player.AssetSelector.Asset);
        }

        [AvaloniaFact]
        public void Drop_AFolderWithoutImages_AddsNothing()
        {
            var (textures, _, dropper) = Show();

            dropper.Drop(new[] { temp.Folder("docs", "notes.txt") });

            Assert.Empty(textures.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_AFolderWithImages_IsOneUndoStep()
        {
            var (textures, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.Folder("frames", "frame_0001.png") });
            undo.Undo();

            Assert.Empty(textures.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_AFileOfAnUnknownType_AddsNothing()
        {
            var (textures, _, dropper) = Show();

            dropper.Drop(new[] { temp.File("notes.txt") });

            Assert.Empty(textures.ManagerData.Items);
        }
    }
}
