// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml.Linq;

namespace CMiX.Core.Tests.Support
{
    // Reads the classes of a VL patch that Factory can create: the classes that reach IEngineControl.
    internal sealed class EngineClasses
    {
        private const string RootInterface = "IEngineControl";

        private static readonly XNamespace Property = "property";

        private readonly ILookup<string, string> baseInterfaces;

        private EngineClasses(XElement root)
        {
            baseInterfaces = root.Descendants("Node")
                .Where(node => IsDefinition(node, "InterfaceDefinition"))
                .SelectMany(node => InterfacesOf(node).Select(baseName => (Name: NameOf(node), Base: baseName)))
                .ToLookup(pair => pair.Name, pair => pair.Base);
        }

        // Gives every class of the file, in order.
        public static IReadOnlyList<EngineClass> Of(string patchFile)
        {
            var root = XDocument.Load(patchFile).Root;
            var canvas = root.Elements("Patch").Elements("Canvas")
                .Single(element => (string)element.Attribute("CanvasType") == "FullCategory");

            return new EngineClasses(root).ClassesIn(canvas, (string)canvas.Attribute("DefaultCategory"))
                .OrderBy(engineClass => engineClass.ToString(), StringComparer.Ordinal)
                .ToList();
        }

        // Reads only the canvases. A definition inside a definition is not in the result.
        private IEnumerable<EngineClass> ClassesIn(XElement canvas, string category)
        {
            var classes = canvas.Elements("Node")
                .Where(node => IsDefinition(node, "ClassDefinition") && InterfacesOf(node).Any(Reaches))
                .Select(node => new EngineClass(category, NameOf(node)));

            var inner = canvas.Elements("Canvas").SelectMany(child => ClassesIn(child, CategoryOf(child, category)));
            return classes.Concat(inner);
        }

        // A group is not a part of the category.
        private static string CategoryOf(XElement canvas, string parent)
        {
            if ((string)canvas.Attribute("CanvasType") == "Group")
                return parent;

            return $"{parent}.{(string)canvas.Attribute("Name")}";
        }

        private bool Reaches(string interfaceName) =>
            interfaceName == RootInterface || baseInterfaces[interfaceName].Any(Reaches);

        private static bool IsDefinition(XElement node, string kind) =>
            node.Elements(Property + "NodeReference").Elements("Choice").Any(choice => (string)choice.Attribute("Kind") == kind);

        private static IEnumerable<string> InterfacesOf(XElement node) =>
            node.Elements(Property + "Interfaces").Elements("TypeReference").Elements("Choice")
                .Select(choice => (string)choice.Attribute("Name"));

        private static string NameOf(XElement node) => ((string)node.Attribute("Name")).Split(" (")[0];
    }
}
