// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// Tells a HAP file from another video file, so that the engine can choose the player.
public static class HapFile
{
    // Reads only the index of the file, not the frames. A file that the HAP player cannot read gives false.
    public static bool IsHap(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var index = MovReader.Read(stream);
            return HapCodecTag.TryParse(index.Video.Description.CodecTag, out _);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
