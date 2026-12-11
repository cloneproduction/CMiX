// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CMiX.Core.Tests.Support
{
    // Reads the Core names that VL patches hold.
    internal static class PatchNames
    {
        private static readonly Regex CoreName = new(@"LastCategoryFullName=""(CMiX\.Core[\w.]*)""", RegexOptions.Compiled);

        // Gives every distinct Core name of the files, in order.
        public static IReadOnlyList<string> Of(IEnumerable<string> patchFiles)
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var file in patchFiles)
            {
                foreach (Match match in CoreName.Matches(File.ReadAllText(file)))
                    names.Add(match.Groups[1].Value);
            }

            return names.ToList();
        }

        // Gives every distinct member that the nodes of the files call, in order.
        public static IReadOnlyList<PatchMember> MembersOf(IEnumerable<string> patchFiles)
        {
            return patchFiles.SelectMany(file => XDocument.Load(file).Descendants())
                .Where(element => element.Name.LocalName == "NodeReference")
                .SelectMany(MembersOf)
                .Distinct()
                .OrderBy(member => member.ToString(), StringComparer.Ordinal)
                .ToList();
        }

        // Gives every distinct Core type that a slot of the files is pinned to, in order.
        public static IReadOnlyList<string> PinnedTypesOf(IEnumerable<string> patchFiles)
        {
            return patchFiles.SelectMany(file => XDocument.Load(file).Descendants())
                .Where(element => element.Name.LocalName == "FullNameCategoryReference")
                .SelectMany(PinnedTypesOf)
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        private static IEnumerable<string> PinnedTypesOf(XElement reference)
        {
            var category = (string)reference.Attribute("ID");
            if (category == null || !category.StartsWith("CMiX.Core", StringComparison.Ordinal))
                return Enumerable.Empty<string>();

            return reference.Parent.Elements()
                .Where(choice => choice.Name.LocalName == "Choice" && (string)choice.Attribute("Kind") == "TypeFlag")
                .Select(choice => category + "." + (string)choice.Attribute("Name"));
        }

        private static IEnumerable<PatchMember> MembersOf(XElement node)
        {
            var category = (string)node.Attribute("LastCategoryFullName");
            if (category == null || !category.StartsWith("CMiX.Core", StringComparison.Ordinal))
                return Enumerable.Empty<PatchMember>();

            return node.Elements()
                .Where(choice => choice.Name.LocalName == "Choice" && (string)choice.Attribute("Kind") == "OperationCallFlag")
                .Select(choice => new PatchMember(category, (string)choice.Attribute("Name")));
        }
    }
}
