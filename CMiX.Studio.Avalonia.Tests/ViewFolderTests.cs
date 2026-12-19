// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A view with the name of a Core class is in the folder that the class has in CMiX.Core or in CMiX.Foundation.
public class ViewFolderTests
{
    private const string ViewsFolder = "CMiX.Studio.Avalonia/Views/";
    private static readonly string[] CoreFolders = ["CMiX.Core/", "CMiX.Foundation/"];

    private static readonly Regex ViewClass = new(@"x:Class=""CMiX\.Studio\.Avalonia\.Views\.(\w+)""", RegexOptions.Compiled);

    private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

    private static string FolderOf(string file)
    {
        var end = file.LastIndexOf('/');
        if (end < 0)
            return "";

        return file[..end];
    }

    // The path of a file of CMiX.Core or of CMiX.Foundation from its project folder, else null.
    private static string? PathInCore(string file)
    {
        foreach (var folder in CoreFolders)
        {
            if (file.StartsWith(folder, StringComparison.Ordinal))
                return file[folder.Length..];
        }

        return null;
    }

    private static ILookup<string, string> FoldersOfCoreClasses() =>
        SourceTree.CSharpFiles()
            .Select(Relative)
            .Select(PathInCore)
            .OfType<string>()
            .ToLookup(file => Path.GetFileNameWithoutExtension(file), FolderOf);

    // The views of a Core class: the path of each view from the folder Views, with the folders of its class.
    internal static Dictionary<string, List<string>> CoreFoldersOfViews()
    {
        var coreFolders = FoldersOfCoreClasses();
        var views = new Dictionary<string, List<string>>();

        foreach (var file in SourceTree.AxamlFiles())
        {
            var path = Relative(file);
            if (!path.StartsWith(ViewsFolder, StringComparison.Ordinal))
                continue;

            var view = ViewClass.Match(File.ReadAllText(file));
            if (view.Success && coreFolders.Contains(view.Groups[1].Value))
                views[path[ViewsFolder.Length..]] = coreFolders[view.Groups[1].Value].ToList();
        }

        return views;
    }

    private static List<string> ViewsInAnotherFolder(Dictionary<string, List<string>> views) =>
        views.Where(view => !view.Value.Contains(FolderOf(view.Key))).Select(view => view.Key).ToList();

    [Fact]
    public void Folder_OfEachView_IsTheFolderOfItsCoreClass()
    {
        var views = CoreFoldersOfViews();

        var wrong = ViewsInAnotherFolder(views)
            .Select(view => $"{view}, its class is in {string.Join(" and ", views[view])}")
            .ToList();

        Assert.True(views.Count > 50, $"Only {views.Count} views of a Core class were found. The scan is broken.");
        Assert.True(wrong.Count == 0,
            $"{wrong.Count} views are not in the folder of their Core class:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }
}
