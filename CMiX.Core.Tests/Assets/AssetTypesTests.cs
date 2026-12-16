// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using Xunit;

namespace CMiX.Core.Tests.Assets
{
    public class AssetTypesTests
    {
        [Theory]
        [InlineData(AssetKind.Image, new[] { "DDS", "PNG", "JPG", "JPEG", "BMP" })]
        [InlineData(AssetKind.Geometry, new[] { "OBJ", "FBX" })]
        [InlineData(AssetKind.Video, new[] { "MOV", "MP4", "AVI" })]
        [InlineData(AssetKind.Lut, new[] { "CUBE" })]
        public void ExtensionsOf_AKind_GivesOnlyTheExtensionsOfThatKind(AssetKind kind, string[] expected)
        {
            Assert.Equal(expected, AssetTypes.ExtensionsOf(kind));
        }

        [Theory]
        [InlineData("look.cube")]
        [InlineData("look.CUBE")]
        public void TryResolve_ACubeFile_GivesLut(string path)
        {
            Assert.True(AssetTypes.TryResolve(path, out var kind));
            Assert.Equal(AssetKind.Lut, kind);
        }
    }
}
