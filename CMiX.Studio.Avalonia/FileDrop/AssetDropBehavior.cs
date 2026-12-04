// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.FileDrop;

namespace CMiX.Studio.Avalonia.FileDrop
{
    // Files and folders dropped on the control become assets of the AssetManager of its DataContext.
    // The walk of the folders runs off the UI thread. The assets are added on the UI thread.
    public class AssetDropBehavior : FileDropBehavior
    {
        static AssetDropBehavior()
        {
            ModeProperty.OverrideDefaultValue<AssetDropBehavior>(FileDropMode.FilesAndFolders);
            DragEffectsProperty.OverrideDefaultValue<AssetDropBehavior>(DragDropEffects.Copy | DragDropEffects.Move);
        }

        private IMessageNotice? MessageNotice =>
            (TopLevel.GetTopLevel(AssociatedObject)?.DataContext as MainViewModel)?.MessageNotice;

        protected override void OnPathsDropped(IReadOnlyList<string> paths)
        {
            base.OnPathsDropped(paths);
            _ = AddAssetsAsync(paths);
        }

        protected async Task AddAssetsAsync(IReadOnlyList<string> paths)
        {
            if (AssociatedObject?.DataContext is not Core.Assets.AssetManager assetManager)
                return;

            try
            {
                var filePaths = await Task.Run(() => assetManager.CollectAssetFilePaths(paths));

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    foreach (var filePath in filePaths)
                        assetManager.CreateAssetFromPath(filePath);
                });
            }
            catch (Exception ex)
            {
                var messageNotice = MessageNotice;
                if (messageNotice != null)
                    await messageNotice.ShowErrorAsync(ex.Message, "Add Assets");
            }
        }
    }
}
