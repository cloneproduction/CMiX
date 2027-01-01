// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Projects;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

// The links are junctions: they need no administrator rights.
public class ProjectsFolderSearchTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("projectsfoldersearch");
    private readonly List<string> junctions = [];

    // Directory.Delete without recursion removes the junction and keeps its target.
    public void Dispose()
    {
        foreach (var junction in junctions.Where(Directory.Exists))
            Directory.Delete(junction);
        temp.Dispose();
    }

    [Fact]
    public void Run_AJunctionToTheParentFolder_GivesEachProjectOneTime()
    {
        var show = temp.File(@"shows\show.cmix");
        var tour = temp.File(@"shows\tour\tour.cmix");
        CreateJunction(@"shows\tour\back", temp.PathOf("shows"));

        Assert.Equal([show, tour], PathsIn(temp.PathOf("shows")));
    }

    [Fact]
    public void Run_AProjectsFolderThatIsAJunction_GivesItsProjects()
    {
        temp.File(@"shows\show.cmix");
        temp.File(@"shows\tour\tour.cmix");
        var link = CreateJunction("link", temp.PathOf("shows"));

        Assert.Equal([Path.Combine(link, "show.cmix"), Path.Combine(link, "tour", "tour.cmix")], PathsIn(link));
    }

    private string CreateJunction(string name, string target)
    {
        var junction = temp.PathOf(name);
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{junction}\" \"{target}\"")
        {
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        junctions.Add(junction);
        Assert.Equal(target, new DirectoryInfo(junction).LinkTarget);
        return junction;
    }

    private static IEnumerable<string> PathsIn(string path) =>
        ProjectsFolderSearch.Run(path).Select(project => project.Path).Order(StringComparer.Ordinal);
}
