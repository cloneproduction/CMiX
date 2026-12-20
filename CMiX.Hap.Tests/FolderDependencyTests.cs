// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests;

// Mov and Codec use no other folder of the library. Mov does not know Codec, and Codec does not know Mov.
// Audio uses only Mov.
public class FolderDependencyTests
{
    [Fact]
    public void Scan_MovFolder_UsesNoAudioPlaybackOrCodec()
    {
        Assert.Empty(Violations("Mov", "Audio", "Playback", "Codec"));
    }

    [Fact]
    public void Scan_CodecFolder_UsesNoAudioPlaybackOrMov()
    {
        Assert.Empty(Violations("Codec", "Audio", "Playback", "Mov"));
    }

    [Fact]
    public void Scan_AudioFolder_UsesNoPlaybackOrCodec()
    {
        Assert.Empty(Violations("Audio", "Playback", "Codec"));
    }

    private static List<string> Violations(string folder, params string[] forbidden)
    {
        var result = new List<string>();
        var path = Path.Combine(SourceTree.Root, "CMiX.Hap", folder);
        Assert.True(Directory.Exists(path), $"The folder {path} does not exist.");
        foreach (var file in Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories))
        {
            var code = CodeText.Strip(File.ReadAllText(file));
            foreach (var name in forbidden)
            {
                if (code.Contains($"CMiX.Hap.{name}"))
                    result.Add($"{SourceTree.Relative(file)} uses CMiX.Hap.{name}");
            }
        }
        return result;
    }
}
