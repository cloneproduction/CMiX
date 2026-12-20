// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml.Linq;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests;

// The HAP player uses packages only. It must not know the other projects of CMiX.
public class LibraryBoundaryTests
{
    private static List<string> ProjectReferences(string projectFile)
    {
        var project = XDocument.Load(Path.Combine(SourceTree.Root, projectFile));
        return project.Descendants("ProjectReference")
            .Select(reference => (string?)reference.Attribute("Include") ?? "")
            .ToList();
    }

    [Fact]
    public void ProjectFile_OfThePlayer_HasNoProjectReference()
    {
        var references = ProjectReferences(Path.Combine("CMiX.Hap", "CMiX.Hap.csproj"));

        Assert.Empty(references);
    }

    [Fact]
    public void ProjectFile_OfTheNodes_ReferencesOnlyThePlayer()
    {
        var references = ProjectReferences(Path.Combine("CMiX.Hap.Nodes", "CMiX.Hap.Nodes.csproj"));

        Assert.Equal([@"..\CMiX.Hap\CMiX.Hap.csproj"], references);
    }
}
