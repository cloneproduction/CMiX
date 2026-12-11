// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Text.RegularExpressions;

namespace CMiX.Core.Tests.Support
{
    // The namespace of a C# file, and the one that its folder gives. CMiX.Studio.Avalonia.Tests links this file.
    internal static class FileNamespace
    {
        private static readonly Regex Declaration = new(@"^\s*namespace\s+([\w.]+)", RegexOptions.Compiled | RegexOptions.Multiline);

        // Empty when the file declares no namespace.
        public static string Of(string file) => Declaration.Match(File.ReadAllText(file)).Groups[1].Value;

        // The path starts with the folder of the project and has slashes.
        public static string OfFolder(string path) => path[..path.LastIndexOf('/')].Replace('/', '.');
    }
}
