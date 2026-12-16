// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.IO;
using System.Threading;
using CMiX.Core.Assets;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Luts;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class ColorEncoderLUTZ : TextureFilterBase
    {
        // The time with no change of the file before a read. A save writes the file in several steps.
        private static readonly TimeSpan ReloadDelay = TimeSpan.FromMilliseconds(200);

        private FileSystemWatcher fileWatcher;
        private SynchronizationContext fileContext;
        private CancellationTokenSource reloadDelay;
        private int readVersion;

        public ColorEncoderLUTZ(PartFactory parts) : base(parts)
        {
            LutFile = parts.Make<AssetSelector>().OfKind(AssetKind.Lut);
            LutFile.FilePath.PropertyChanged += OnLutPathChanged;
        }

        // The .cube file of the lookup table. Only its path syncs.
        public AssetSelector LutFile { get; set; }

        // The table of the .cube file, read on each peer from its own disk. It does not sync and is not saved.
        // The patch makes the texture of Input 2 from its Colors and its Size.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(LutError))]
        private CubeLutFile lut = CubeLutFile.None;

        // The error of the .cube file, empty when the file is good or when no file is set.
        public string LutError => Lut.Error;

        public override void Dispose()
        {
            base.Dispose();
            StopWatchingFile();
            CancelReload();
        }

        private void OnLutPathChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(GenericValue<string>.Value))
                return;

            var path = LutFile.FilePath.Value;
            CancelReload();
            WatchFile(path);
            _ = ReadLut(path);
        }

        // Watches the file on the disk of this peer, so a change of the file reads it again.
        private void WatchFile(string path)
        {
            StopWatchingFile();
            if (string.IsNullOrEmpty(path))
                return;

            var folder = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;

            fileContext = SynchronizationContext.Current;
            fileWatcher = new FileSystemWatcher(folder, Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
            };
            fileWatcher.Changed += OnFileChanged;
            fileWatcher.Renamed += OnFileChanged;
            fileWatcher.EnableRaisingEvents = true;
        }

        private void StopWatchingFile()
        {
            if (fileWatcher == null)
                return;

            fileWatcher.EnableRaisingEvents = false;
            fileWatcher.Changed -= OnFileChanged;
            fileWatcher.Renamed -= OnFileChanged;
            fileWatcher.Dispose();
            fileWatcher = null;
        }

        private void OnFileChanged(object sender, FileSystemEventArgs e)
        {
            var delay = new CancellationTokenSource();
            CancelSource(Interlocked.Exchange(ref reloadDelay, delay));
            _ = ReloadAfterDelay(delay.Token, LutFile.FilePath.Value);
        }

        private void CancelReload() => CancelSource(Interlocked.Exchange(ref reloadDelay, null));

        private static void CancelSource(CancellationTokenSource source)
        {
            if (source == null)
                return;

            source.Cancel();
            source.Dispose();
        }

        // Reads the file once the changes stop for ReloadDelay. The read runs on the context of the path change.
        private async Task ReloadAfterDelay(CancellationToken cancel, string path)
        {
            try
            {
                await Task.Delay(ReloadDelay, cancel).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (path != LutFile.FilePath.Value)
                return;

            var context = fileContext;
            if (context == null)
                _ = ReadLut(path);
            else
                context.Post(_ => _ = ReadLut(path), null);
        }

        // Reads the file on a background task. A result of a read that is not the last read is ignored.
        private async Task ReadLut(string path)
        {
            var version = Interlocked.Increment(ref readVersion);
            if (string.IsNullOrEmpty(path))
            {
                Lut = CubeLutFile.None;
                return;
            }

            var file = await Task.Run(() => ReadWithRetry(path));
            if (version == Volatile.Read(ref readVersion))
                Lut = file;
        }

        // A file that is still being written can be unreadable, so an unreadable file waits and reads once more.
        private static async Task<CubeLutFile> ReadWithRetry(string path)
        {
            var file = CubeLutReader.Read(path);
            if (!file.IsUnreadable)
                return file;

            await Task.Delay(ReloadDelay);
            return CubeLutReader.Read(path);
        }
    }
}
