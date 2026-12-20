// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests;

// A file of CMiX.Hap holds one top-level type, with the name of the file.
// A nested type is private. The test reads the C# text, without comments and strings, and follows the braces.
public class OneTypePerFileTests
{
    private static readonly Regex Declaration = new(
        @"\b(?:record\s+(?:struct|class)|record|class|struct|interface|enum)\s+(@?[A-Za-z_]\w*)", RegexOptions.Compiled);

    private static readonly Regex Delegate = new(
        @"\bdelegate\s+[\w.<>\[\],?\s]+?\s(@?[A-Za-z_]\w*)\s*(?:<[^<>()]*>)?\s*\(", RegexOptions.Compiled);

    private static readonly Regex Access = new(@"\b(public|internal|protected|private)\b", RegexOptions.Compiled);

    [Fact]
    public void Scan_EverySourceFile_DeclaresOneTypeNamedAsTheFile()
    {
        var problems = new List<string>();
        foreach (var file in SourceTree.Files("CMiX.Hap"))
        {
            var types = TopLevelTypes(File.ReadAllText(file));
            var expected = Path.GetFileNameWithoutExtension(file);
            if (types.Count != 1 || BaseName(types[0]) != expected)
                problems.Add($"{SourceTree.Relative(file)}: {string.Join(", ", types)}");
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Scan_NestedTypes_ArePrivate()
    {
        var problems = new List<string>();
        foreach (var file in SourceTree.Files("CMiX.Hap"))
            problems.AddRange(NestedNotPrivate(File.ReadAllText(file)).Select(type => $"{SourceTree.Relative(file)}: {type}"));
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string BaseName(string type)
    {
        var generic = type.IndexOf('<');
        if (generic >= 0)
            return type[..generic];
        return type;
    }

    private static List<string> TopLevelTypes(string text)
    {
        var result = new List<string>();
        foreach (var declaration in Declarations(text))
        {
            if (declaration.Depth == 0)
                result.Add(declaration.Name);
        }
        return result;
    }

    private static IEnumerable<string> NestedNotPrivate(string text)
    {
        foreach (var declaration in Declarations(text))
        {
            if (declaration.Depth > 0 && declaration.Access is "public" or "internal" or "protected")
                yield return declaration.Name;
        }
    }

    private sealed record Found(string Name, int Depth, string Access);

    // Each declaration with its depth below the namespace and its first access word.
    private static List<Found> Declarations(string text)
    {
        var code = CodeText.Strip(text);
        var result = new List<Found>();
        var depth = 0;
        var namespaceBraces = 0;
        foreach (var line in code.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("namespace ") && trimmed.EndsWith('{'))
                namespaceBraces++;
            var match = Declaration.Match(trimmed);
            if (!match.Success)
                match = Delegate.Match(trimmed);
            if (match.Success && IsDeclarationStart(trimmed, match))
                result.Add(new Found(match.Groups[1].Value, depth - namespaceBraces, Access.Match(trimmed).Value));
            depth += trimmed.Count(c => c == '{') - trimmed.Count(c => c == '}');
        }
        return result;
    }

    private static bool IsDeclarationStart(string line, Match match) =>
        match.Index == 0 || Regex.IsMatch(line[..match.Index], @"^(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|ref|unsafe|new|file)\s+)*$");
}
