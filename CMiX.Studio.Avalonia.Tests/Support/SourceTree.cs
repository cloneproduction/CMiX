using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The AXAML is compiled into the assemblies, so the scanning tests read the files of the source tree.
    internal static class SourceTree
    {
        private static readonly string[] Projects = { "CMiX.Studio.Avalonia", "CMiX.UI" };
        private static readonly string[] CSharpProjects = { "CMiX.Studio.Avalonia", "CMiX.UI", "CMiX.Core" };
        private static readonly string[] CSharpTestProjects = { "CMiX.Studio.Avalonia.Tests", "CMiX.UI.Tests", "CMiX.Core.Tests" };

        // The compiler writes the path of this file into the test assembly. The tests then find the source files
        // from any output folder, not only from a folder under the project.
        private static string ThisFile([CallerFilePath] string path = "") => path;

        public static string Root()
        {
            // This file is in CMiX.Studio.Avalonia.Tests\Support, so the folder two levels above it holds all the projects.
            var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", ".."));
            if (!File.Exists(Path.Combine(root, "CMiX.Studio.Avalonia", "CMiX.Studio.Avalonia.csproj")))
                throw new DirectoryNotFoundException("The folder CMiX.Studio.Avalonia was not found above " + ThisFile());

            return root;
        }

        // Every AXAML file of the Studio and of CMiX.UI, without the build folders.
        public static IEnumerable<string> AxamlFiles() => FilesOf(Projects, "*.axaml");

        // Every C# file of the Studio, of CMiX.UI and of CMiX.Core, without the build folders.
        public static IEnumerable<string> CSharpFiles() => FilesOf(CSharpProjects, "*.cs");

        // Every C# file of CSharpFiles and of the three test projects, without the build folders.
        public static IEnumerable<string> CSharpFilesWithTests() => FilesOf(CSharpProjects.Concat(CSharpTestProjects), "*.cs");

        private static IEnumerable<string> FilesOf(IEnumerable<string> projects, string pattern)
        {
            var root = Root();
            return projects
                .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, project), pattern, SearchOption.AllDirectories))
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                         && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));
        }

        public static string Relative(string file) => Path.GetRelativePath(Root(), file);
    }
}
