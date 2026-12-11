using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using CMiX.Core;
using CMiX.Core.Assets;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.FileDrop;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Prefabs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.UI.FileDrop;
using CMiX.Core.Tests.Support;
using FullscreenQuad = CMiX.Core.Entities.FullscreenQuad;
using Image = CMiX.Core.Texturing.Sources.Image;
using Layer = CMiX.Core.Compositing.Layer;
using TextEntity = CMiX.Core.Entities.TextEntity;
using SequencePlayer = CMiX.Core.Texturing.Sources.SequencePlayer;
using VideoPlayer = CMiX.Core.Texturing.Sources.VideoPlayer;

namespace CMiX.Studio.Avalonia.Tests.FileDrop
{
    // Files and folders dropped on an entity list become entities that point to them.
    public class EntityDropBehaviorTests : IDisposable
    {
        private readonly TempFolder temp = TempFolder.Create("entity-drop");

        private readonly TestWindows windows = new();

        public void Dispose()
        {
            windows.Dispose();
            temp.Dispose();
        }

        private sealed class Dropper : EntityDropBehavior
        {
            public void Drop(IReadOnlyList<string> paths) => OnPathsDropped(paths);
        }


        private static (PrefabManager Entities, UndoManager Undo, Dropper Dropper) Show()
        {
            var provider = TestServiceProviderFactory.Create();
            var entities = provider.GetRequiredService<PrefabManager>();
            var undo = provider.GetRequiredService<UndoManager>();
            return (entities, undo, new Dropper { PrefabManager = entities, PathDropRules = provider.GetRequiredService<PathDropRules>() });
        }

        private static IAssetTextureSource TextureOf(ITexturable textured) =>
            Assert.IsAssignableFrom<IAssetTextureSource>(
                Assert.Single(textured.Texture.DiffuseTexture.TextureManager.ManagerData.Items));

        [AvaloniaFact]
        public void Create_TheBehavior_AcceptsFilesAndFolders()
        {
            Assert.Equal(FileDropMode.FilesAndFolders, new EntityDropBehavior().Mode);
        }

        [AvaloniaFact]
        public void Show_TheEntityListOfALayer_HasTheDropBehaviorOnItsManager()
        {
            var provider = TestServiceProviderFactory.Create();
            var layer = (Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
            var tab = new TabLayerEntity { DataContext = layer };
            var window = windows.Add(new Window { Content = tab, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var slot = tab.GetVisualDescendants().OfType<ListPrefabSlot>().First();
            var behavior = Assert.Single(Interaction.GetBehaviors(slot).OfType<EntityDropBehavior>());

            Assert.Same(layer.ModelEntityManager, behavior.PrefabManager);
        }

        [AvaloniaFact]
        public void Drop_AFolderWithImages_AddsAQuadWithASequencePlayer()
        {
            var (entities, _, dropper) = Show();
            var folder = temp.Folder("frames", "frame_0001.png");

            dropper.Drop(new[] { folder });

            var quad = Assert.IsType<FullscreenQuad>(Assert.Single(entities.ManagerData.Items));
            var source = TextureOf(quad);
            Assert.IsType<SequencePlayer>(source);
            Assert.Equal(folder, source.AssetSelector.Asset.FilePath);
        }

        [AvaloniaFact]
        public void Drop_AFolderWithoutImages_AddsNothing()
        {
            var (entities, _, dropper) = Show();

            dropper.Drop(new[] { temp.Folder("docs", "notes.txt") });

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_AnImage_AddsAnEntityWithTheImage()
        {
            var (entities, _, dropper) = Show();
            var path = temp.File("one.png");

            dropper.Drop(new[] { path });

            var entity = Assert.IsType<Entity>(Assert.Single(entities.ManagerData.Items));
            var source = TextureOf(entity);
            Assert.IsType<Image>(source);
            Assert.Equal(path, source.AssetSelector.Asset.FilePath);
        }

        [AvaloniaFact]
        public void Drop_AVideo_AddsAnEntityWithAVideoPlayer()
        {
            var (entities, _, dropper) = Show();
            var path = temp.File("clip.mp4");

            dropper.Drop(new[] { path });

            var entity = Assert.IsType<Entity>(Assert.Single(entities.ManagerData.Items));
            var source = TextureOf(entity);
            Assert.IsType<VideoPlayer>(source);
            Assert.Equal(path, source.AssetSelector.Asset.FilePath);
        }

        [AvaloniaFact]
        public void Drop_AGeometryFile_AddsAnEntityWithThatMesh()
        {
            var (entities, _, dropper) = Show();
            var path = temp.File("model.obj");

            dropper.Drop(new[] { path });

            var entity = Assert.IsType<Entity>(Assert.Single(entities.ManagerData.Items));
            Assert.Equal(MeshType.FromFile, entity.Mesh.MeshTypeSelector.Value);
            Assert.Equal(path, entity.Mesh.Geometry.Asset.FilePath);
            Assert.Equal(AssetKind.Geometry, Assert.IsType<FileAsset>(entity.Mesh.Geometry.Asset).Kind);
        }

        [AvaloniaFact]
        public void Drop_AFileOfAnUnknownType_AddsNothing()
        {
            var (entities, _, dropper) = Show();

            dropper.Drop(new[] { temp.File("notes.xyz") });

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_ATextFile_AddsATextEntityWithTheTextOfTheFile()
        {
            var (entities, _, dropper) = Show();
            var path = temp.File("notes.txt", "Hello\nWorld");

            dropper.Drop(new[] { path });

            var entity = Assert.IsType<TextEntity>(Assert.Single(entities.ManagerData.Items));
            Assert.Equal("Hello\nWorld", entity.Text.Value);
        }

        [AvaloniaFact]
        public void Drop_ATextFile_IsOneUndoStep()
        {
            var (entities, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.File("notes.txt") });
            undo.Undo();

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_ATextFileThatIsTooLarge_AddsNothing()
        {
            var (entities, _, dropper) = Show();
            var path = temp.File("big.txt", new string('a', (int)PathDropRules.MaxTextBytes + 1));

            dropper.Drop(new[] { path });

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_AnImage_IsOneUndoStep()
        {
            var (entities, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.File("one.png") });
            undo.Undo();

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_AFolderWithImages_IsOneUndoStep()
        {
            var (entities, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.Folder("frames", "frame_0001.png") });
            undo.Undo();

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_AGeometryFile_IsOneUndoStep()
        {
            var (entities, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.File("model.obj") });
            undo.Undo();

            Assert.Empty(entities.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Drop_OfThreeFiles_SendsOneMessage()
        {
            var provider = TestServiceProviderFactory.Create();
            var entities = provider.GetRequiredService<PrefabManager>();
            var dropper = new Dropper { PrefabManager = entities, PathDropRules = provider.GetRequiredService<PathDropRules>() };
            var recorder = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(recorder);

            dropper.Drop(new[] { temp.File("one.png"), temp.File("model.obj"), temp.File("notes.txt") });

            Assert.Equal(3, entities.ManagerData.Items.Count);
            Assert.IsType<MessageTransaction>(Assert.Single(recorder.Outgoing));
        }

        [AvaloniaFact]
        public void Drop_ThreeFiles_IsOneUndoStep()
        {
            var (entities, undo, dropper) = Show();
            undo.Clear();

            dropper.Drop(new[] { temp.File("one.png"), temp.File("model.obj"), temp.File("notes.txt") });
            Assert.Equal(3, entities.ManagerData.Items.Count);
            undo.Undo();

            Assert.Empty(entities.ManagerData.Items);
        }
    }
}
