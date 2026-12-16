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

        // The .cube file of the lookup table. The patch makes the texture of Input 2 from it.
        public AssetSelector LutFile { get; set; }

        // The error of the .cube file, empty when the file is good or when no file is set.
        [ObservableProperty]
        private string lutError = string.Empty;

        private void OnLutPathChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GenericValue<string>.Value))
                _ = ReadLutError(LutFile.FilePath.Value);
        }

        // Reads the file on a background task. A result for a path that is not the current path is ignored.
        private async Task ReadLutError(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                LutError = string.Empty;
                return;
            }

            var file = await Task.Run(() => CubeLutReader.Read(path));
            if (path != LutFile.FilePath.Value)
                return;

            LutError = file.Error;
        }
    }
}
