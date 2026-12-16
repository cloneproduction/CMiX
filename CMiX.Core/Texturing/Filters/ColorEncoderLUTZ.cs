// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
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

        private void OnLutPathChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<string>.Value))
                _ = ReadLut(LutFile.FilePath.Value);
        }

        // Reads the file on a background task. A result for a path that is not the current path is ignored.
        private async Task ReadLut(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                Lut = CubeLutFile.None;
                return;
            }

            var file = await Task.Run(() => CubeLutReader.Read(path));
            if (path != LutFile.FilePath.Value)
                return;

            Lut = file;
        }
    }
}
