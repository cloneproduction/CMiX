// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// One subject has one word: CMiX.Core gives it, else CMiX.UI, else the Studio. The tests have the folders of the code.
public class FolderWordsTests
{
    private const string Studio = "CMiX.Studio.Avalonia";
    private const string Views = "CMiX.Studio.Avalonia/Views";
    private const string Core = "CMiX.Core";
    private const string Foundation = "CMiX.Foundation";

    // The words that only the Studio has.
    private static readonly (string Folder, string Reason)[] Exceptions =
    [
        ("Views", "it holds the controls of all the subjects"),
        ("Shell", "it holds the parts that run the application"),
        ("Tree", "the project tree is only in the Studio"),
        ("Windows", "the windows are only in the Studio"),
        ("Settings", "the files of the user are only in the Studio"),
        ("Editing", "it joins a control of CMiX.UI to Core"),
        ("Logs", "only the Studio keeps the log of the session"),
        ("Prompts", "only the Studio asks the user something"),
        ("Dialogs", "the dialogs are only in the Studio"),
        ("Keyboard", "the keys of the panels are only in the Studio"),
        ("Preview", "the engine preview is only in the Studio"),
        ("Projects", "only the Studio lists the project files of this PC"),
    ];

    // Folders of CMiX.UI that name a kind of class and not a subject.
    private static readonly string[] KindsOfClass = ["Controls", "Converters", "Panels"];

    private static readonly string[] FirstLevelOfStudio = ["Shell", "Prefabs", "Presets", "Tempo", "Tree", "Views", "Preview", "Language"];

    private static readonly string[] FirstLevelOfViews = ["Shell", "Assets", "Colors", "Compositing", "Curves", "Entities",
        "Materials", "Modulation", "Prefabs", "Presets", "Rendering", "Tempo", "Text", "Texturing", "Transformation", "Tree", "Preview"];

    private static readonly (string Folder, string Reason)[] TestFolders =
    [
        ("Support", "it holds what the tests share"),
        ("Integration", "its tests use the whole Studio"),
        ("Performance", "it measures the speed of the whole Studio"),
    ];

    // A folder counts when it holds a source file, so an empty folder or a build folder does not.
    private static readonly Lazy<List<string>> Files = new(() =>
        SourceTree.CSharpFilesWithTests().Concat(SourceTree.AxamlFiles())
            .Select(file => SourceTree.Relative(file).Replace('\\', '/'))
            .ToList());

    private static HashSet<string> FoldersOf(string parent) =>
        Files.Value
            .Where(file => file.StartsWith(parent + "/", StringComparison.Ordinal))
            .Select(file => file[(parent.Length + 1)..].Split('/'))
            .Where(parts => parts.Length > 1)
            .Select(parts => parts[0])
            .ToHashSet();

    // The folders of CMiX.Core include the folders of CMiX.Foundation, the base of Core.
    private static HashSet<string> FoldersOfCode(string code)
    {
        if (code == Core)
            return FoldersOf(Core).Union(FoldersOf(Foundation)).ToHashSet();

        return FoldersOf(code);
    }

    private static HashSet<string> WordsOfCoreAndUi() =>
        FoldersOfCode(Core).Union(FoldersOf("CMiX.UI").Except(KindsOfClass)).ToHashSet();

    private static List<string> OtherFolders(string parent, IEnumerable<string> words) =>
        FoldersOf(parent).Except(words).Select(folder => $"{parent}/{folder}").ToList();

    private static string Lines(string text, IEnumerable<string> folders) =>
        text + Environment.NewLine + string.Join(Environment.NewLine, folders);

    [Fact]
    public void Word_OfEachStudioFolder_IsAWordOfCoreOrOfTheLibrary()
    {
        var words = WordsOfCoreAndUi().Union(Exceptions.Select(exception => exception.Folder)).ToList();

        var wrong = OtherFolders(Studio, words).Concat(OtherFolders(Views, words))
            .Concat(OtherFolders(Studio + "/Shell", words)).Concat(OtherFolders(Views + "/Shell", words)).ToList();

        Assert.True(FoldersOf(Views).Count > 10, "Too few folders were found. The scan is broken.");
        Assert.True(wrong.Count == 0, Lines("Give each folder the word of CMiX.Core or of CMiX.UI, or add it to the list with its reason:", wrong));
    }

    [Fact]
    public void Exceptions_EveryEntry_IsStillNeeded()
    {
        var needed = FoldersOf(Studio).Union(FoldersOf(Views))
            .Union(FoldersOf(Studio + "/Shell")).Union(FoldersOf(Views + "/Shell")).Except(WordsOfCoreAndUi());

        var stale = Exceptions.Select(exception => exception.Folder).Except(needed).ToList();

        Assert.True(stale.Count == 0, Lines("Take these out of the exceptions, they are not needed:", stale));
    }

    [Theory]
    [InlineData(Studio)]
    [InlineData(Views)]
    public void FirstLevel_OfTheStudioAndOfViews_IsTheAgreedSet(string parent)
    {
        var agreed = FirstLevelOfViews;
        if (parent == Studio)
            agreed = FirstLevelOfStudio;

        var found = FoldersOf(parent);

        var extra = found.Except(agreed).Select(folder => $"extra: {parent}/{folder}");
        var missing = agreed.Except(found).Select(folder => $"missing: {parent}/{folder}");
        var wrong = extra.Concat(missing).ToList();

        Assert.True(wrong.Count == 0, Lines(
            "A new folder at the first level is a question for the owner. A part that runs the application goes into Shell:", wrong));
    }

    [Theory]
    [InlineData("CMiX.Core.Tests", Core)]
    [InlineData("CMiX.Foundation.Tests", Foundation)]
    [InlineData("CMiX.UI.Tests", "CMiX.UI")]
    [InlineData("CMiX.Studio.Avalonia.Tests", Studio)]
    [InlineData("CMiX.Studio.Avalonia.Tests/Views", Views)]
    [InlineData("CMiX.Studio.Avalonia.Tests/Shell", Studio + "/Shell")]
    [InlineData("CMiX.Studio.Avalonia.Tests/Views/Shell", Views + "/Shell")]
    public void Folders_OfTheTests_AreTheFoldersOfTheCode(string tests, string code)
    {
        var wrong = OtherFolders(tests, FoldersOfCode(code).Union(TestFolders.Select(exception => exception.Folder)));

        Assert.True(FoldersOf(tests).Count > 1, "Too few folders were found. The scan is broken.");
        Assert.True(wrong.Count == 0, Lines("Give each folder of tests the name of the folder of the code:", wrong));
    }
}
