// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A file of the Studio or of CMiX.UI has the namespace of its folder. The view of a Core class has the one of Views.
    public class FolderTests
    {
        private const string ViewsFolder = "CMiX.Studio.Avalonia/Views/";
        private const string ViewsNamespace = "CMiX.Studio.Avalonia.Views";
        private const string CodeBehind = ".axaml.cs";

        // A file, or a folder that ends with a slash, below Views, and the namespace that its files keep.
        private static readonly (string Path, string Namespace, string Reason)[] Exceptions =
        {
            ("Modulation/Assignment/", ViewsNamespace + ".Modulation", "one namespace holds all the controls of the modulation"),
            ("Modulation/Editors/", ViewsNamespace + ".Modulation", "one namespace holds all the controls of the modulation"),
            ("Modulation/Modulators/", ViewsNamespace + ".Modulation", "one namespace holds all the controls of the modulation"),
            ("Tempo/LinkClockState", ViewsNamespace, "the view of a model of the Studio"),
            ("Tempo/MidiClockState", ViewsNamespace, "the view of a model of the Studio"),
        };

        private static List<string> Files() =>
            SourceTree.CSharpFiles()
                .Where(file => FileNamespace.Of(file) != "")
                .Select(file => SourceTree.Relative(file).Replace('\\', '/'))
                .Where(file => !file.StartsWith("CMiX.Core/", StringComparison.Ordinal))
                .ToList();

        private static string NamespaceOf(string file) => FileNamespace.Of(Path.Combine(SourceTree.Root(), file));

        private static HashSet<string> CodeOfCoreViews() =>
            ViewFolderTests.CoreFoldersOfViews().Keys.Select(view => $"{ViewsFolder}{view}.cs").ToHashSet();

        private static bool Covers(string path, string file)
        {
            if (path.EndsWith('/'))
                return file.StartsWith(ViewsFolder + path, StringComparison.Ordinal);

            return file == ViewsFolder + path + CodeBehind;
        }

        private static string ExpectedNamespaceOf(string file, HashSet<string> codeOfCoreViews)
        {
            if (codeOfCoreViews.Contains(file))
                return ViewsNamespace;

            foreach (var exception in Exceptions)
            {
                if (Covers(exception.Path, file))
                    return exception.Namespace;
            }

            return FileNamespace.OfFolder(file);
        }

        [Fact]
        public void Namespace_OfEachFile_IsItsFolder()
        {
            var files = Files();
            var codeOfCoreViews = CodeOfCoreViews();

            var wrong = files.Where(file => NamespaceOf(file) != ExpectedNamespaceOf(file, codeOfCoreViews))
                .Select(file => $"{file}: {NamespaceOf(file)}, expected {ExpectedNamespaceOf(file, codeOfCoreViews)}")
                .ToList();

            Assert.True(files.Count > 500, $"Only {files.Count} files were found. The scan is broken.");
            Assert.True(wrong.Count == 0,
                $"{wrong.Count} files have a namespace that is not their folder:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
        }

        [Fact]
        public void Exceptions_EveryEntry_IsStillNeeded()
        {
            var codeOfCoreViews = CodeOfCoreViews();
            var files = Files().Where(file => !codeOfCoreViews.Contains(file)).ToList();

            var stale = Exceptions
                .Where(exception => !files.Any(file => Covers(exception.Path, file) && FileNamespace.OfFolder(file) != exception.Namespace))
                .Select(exception => exception.Path)
                .ToList();

            Assert.True(stale.Count == 0,
                $"Take these out of the exceptions, they are not needed:{Environment.NewLine}{string.Join(Environment.NewLine, stale)}");
        }
    }
}
