// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A list of the channel to read has many entries. The user finds an entry with the search field of the list.
public class ReadListSearchTests
{
    private static readonly Regex ComboBoxCaptioned = new(@"<ui:ComboBoxCaptioned\b[^>]*>", RegexOptions.Compiled);
    private static readonly Regex ComboBoxEnumValue = new(@"<Views:ComboBoxEnumValue\b[^>]*\bValue=""\{Binding (?<name>\w+)\}""[^>]*>", RegexOptions.Compiled);

    // A filter view has the name of its filter, so the bound property gives the enum of the list.
    private static bool IsReadValue(string file, string name) =>
        typeof(SetAlpha).Assembly.GetType($"{typeof(SetAlpha).Namespace}.{Path.GetFileNameWithoutExtension(file)}")
            ?.GetProperty(name)?.PropertyType == typeof(GenericValue<Read>);

    private static IEnumerable<string> ReadLists(string file)
    {
        var text = File.ReadAllText(file);
        var written = ComboBoxCaptioned.Matches(text).Where(match => match.Value.Contains("{Views:EnumValues {x:Type Shaders:Read}}"));
        var fromValue = ComboBoxEnumValue.Matches(text).Where(match => IsReadValue(file, match.Groups["name"].Value));
        return written.Concat(fromValue).Select(match => match.Value);
    }

    [Fact]
    public void Scan_EveryReadList_IsSearchable()
    {
        var readLists = SourceTree.AxamlFiles()
            .SelectMany(file => ReadLists(file).Select(tag => (File: SourceTree.Relative(file), Tag: tag)))
            .ToList();
        var notSearchable = readLists
            .Where(list => !list.Tag.Contains("IsSearchable=\"True\""))
            .Select(list => list.File)
            .ToList();

        // Eleven filter views hold a Read list.
        Assert.True(readLists.Count >= 11, $"The scan found only {readLists.Count} Read lists. The scan is broken.");
        Assert.True(notSearchable.Count == 0,
            "Set IsSearchable=\"True\" on the Read list:" + Environment.NewLine + string.Join(Environment.NewLine, notSearchable));
    }
}
