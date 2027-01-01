// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

// The links are junctions: they need no administrator rights.
public class ProjectsFolderLinkTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("projectsfolderlink");
    private readonly List<string> junctions = [];

    // Directory.Delete without recursion removes the junction and keeps its target.
    public void Dispose()
    {
        foreach (var junction in junctions.Where(Directory.Exists))
            Directory.Delete(junction);
        temp.Dispose();
    }

    [AvaloniaFact]
    public async Task Refresh_AJunctionToTheParentFolder_GivesEachProjectOneTime()
    {
        var show = temp.File(@"shows\show.cmix");
        var tour = temp.File(@"shows\tour\tour.cmix");
        CreateJunction(@"shows\tour\back", temp.PathOf("shows"));

        Assert.Equal([show, tour], await PathsIn(temp.PathOf("shows")));
    }

    [AvaloniaFact]
    public async Task Refresh_AProjectsFolderThatIsAJunction_GivesItsProjects()
    {
        temp.File(@"shows\show.cmix");
        temp.File(@"shows\tour\tour.cmix");
        var link = CreateJunction("link", temp.PathOf("shows"));

        Assert.Equal([Path.Combine(link, "show.cmix"), Path.Combine(link, "tour", "tour.cmix")], await PathsIn(link));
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

    private async Task<IEnumerable<string>> PathsIn(string path)
    {
        var state = new StartPageState(new SettingsFile<StartPageSettings>(temp.PathOf(StartPageSettings.FileName)));
        state.ChooseFolder(path);
        var folder = new ProjectsFolder(state);
        var read = new TaskCompletionSource();
        folder.Changed += read.SetResult;

        folder.Refresh();
        await read.Task.WaitAsync(TimeSpan.FromSeconds(10));

        return folder.Items.Select(project => project.Path).Order(StringComparer.Ordinal);
    }
}
