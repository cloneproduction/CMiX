// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

public class LargeSamplesTests
{
    [SkippableFact]
    public void Folder_WhenTheVariableIsSet_HoldsMovClips()
    {
        var folder = LargeSamples.Folder();
        Skip.If(folder == null, $"{LargeSamples.FolderVariable} is not set or the folder does not exist.");

        Assert.NotEmpty(Directory.GetFiles(folder!, "*.mov"));
    }
}
