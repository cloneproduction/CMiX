// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Core.Assets;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.FileDrop;
using Xunit;
using CMiX.Core.Tests.Support;
using AssetDropBehavior = CMiX.Studio.Avalonia.FileDrop.AssetDropBehavior;

namespace CMiX.Studio.Avalonia.Tests.FileDrop
{
    // Files and folders dropped on the Assets panel become assets of the AssetManager.
    public class AssetDropBehaviorTests : IDisposable
    {
        private readonly TempFolder temp = TempFolder.Create("asset-drop");

        public void Dispose() => temp.Dispose();

        private sealed class Dropper : AssetDropBehavior
        {
            public Task Drop(IReadOnlyList<string> paths) => AddAssetsAsync(paths);
        }

        private static (AssetRepository Assets, Dropper Dropper) Show(object? dataContext)
        {
            var target = new Border { DataContext = dataContext };
            var dropper = new Dropper();
            global::Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(target).Add(dropper);
            return ((dataContext as AssetManager)?.AssetRepository!, dropper);
        }

        private static (AssetRepository Assets, Dropper Dropper) Show() =>
            Show(new AssetManager(new AssetRepository()));

        // The walk of the folders runs on a task. The assets are added by a job of the UI thread.
        private static void Wait(Task task)
        {
            var end = DateTime.UtcNow.AddSeconds(10);
            while (!task.IsCompleted && DateTime.UtcNow < end)
                Dispatcher.UIThread.RunJobs();
            Assert.True(task.IsCompleted);
            task.GetAwaiter().GetResult();
        }

        [AvaloniaFact]
        public void Create_TheBehavior_AcceptsFilesAndFoldersByDefault()
        {
            Assert.Equal(FileDropMode.FilesAndFolders, new AssetDropBehavior().Mode);
        }

        [AvaloniaFact]
        public void Create_TheBehavior_ShowsCopyAndMoveOverTheControl()
        {
            Assert.Equal(DragDropEffects.Copy | DragDropEffects.Move, new AssetDropBehavior().DragEffects);
        }

        [AvaloniaFact]
        public void Drop_AnImage_AddsAnImageAssetThatPointsToTheFile()
        {
            var (assets, dropper) = Show();
            var path = temp.File("one.png");

            Wait(dropper.Drop(new[] { path }));

            Assert.Equal(path, Assert.Single(assets.Images).FilePath);
        }

        [AvaloniaFact]
        public void Drop_AFolder_AddsTheAssetsOfEveryFileOfTheFolder()
        {
            var (assets, dropper) = Show();
            var folder = temp.Folder("media", "one.png", "clip.mp4");

            Wait(dropper.Drop(new[] { folder }));

            Assert.Single(assets.Images);
            Assert.Single(assets.Videos);
        }

        [AvaloniaFact]
        public void Drop_AFileOfAnUnknownType_AddsNothing()
        {
            var (assets, dropper) = Show();

            Wait(dropper.Drop(new[] { temp.File("notes.txt") }));

            Assert.Empty(assets.Images);
            Assert.Empty(assets.Videos);
            Assert.Empty(assets.Geometries);
            Assert.Empty(assets.ImageSequences);
        }

        [AvaloniaFact]
        public void Drop_OnAControlWithoutAnAssetManager_DoesNothing()
        {
            var (_, dropper) = Show(new object());

            Wait(dropper.Drop(new[] { temp.File("one.png") }));
        }
    }
}
