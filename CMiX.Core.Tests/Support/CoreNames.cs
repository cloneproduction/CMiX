// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;

namespace CMiX.Core.Tests.Support
{
    // Tells if a name that a patch holds is a type, a member of a type or a namespace of the CMiX.Core assembly.
    // A patch writes a nested type with a dot and a generic type without its arity.
    internal static class CoreNames
    {
        private static readonly HashSet<string> TypeNames = CollectTypeNames();

        private static readonly HashSet<string> NamespaceNames = CollectNamespaceNames();

        public static bool Resolves(string name)
        {
            if (TypeNames.Contains(name) || NamespaceNames.Contains(name))
                return true;

            var lastDot = name.LastIndexOf('.');
            return lastDot > 0 && TypeNames.Contains(name.Substring(0, lastDot));
        }

        // A patch calls a constructor Create and a deconstruction Split. A suffix such as " (Foo)" picks an overload.
        // The operator = works on every type.
        public static bool ResolvesMember(PatchMember member)
        {
            if (member.Name == "=")
                return true;

            var name = member.Name.Split(" (")[0];
            return CoreTypes().Where(type => IsNamed(type, member.Category)).Any(type => Has(type, name));
        }

        private static bool Has(Type type, string name)
        {
            if (name == "Create" && type.GetConstructors().Length > 0)
                return true;
            if (name == "Split")
                name = "Deconstruct";

            return type.GetInterfaces().Append(type).Any(holder => holder.GetMember(name, PublicMembers).Length > 0);
        }

        private const BindingFlags PublicMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        private static bool IsNamed(Type type, string name)
        {
            var fullName = type.FullName?.Replace('+', '.');
            return fullName is not null && (fullName == name || WithoutArity(fullName) == name);
        }

        private static IEnumerable<Type> CoreTypes() => typeof(IControl).Assembly.GetTypes();

        private static HashSet<string> CollectTypeNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in CoreTypes())
            {
                if (type.FullName is null)
                    continue;

                var name = type.FullName.Replace('+', '.');
                names.Add(name);
                names.Add(WithoutArity(name));
            }

            return names;
        }

        private static HashSet<string> CollectNamespaceNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in CoreTypes())
            {
                if (type.Namespace is not null)
                    names.Add(type.Namespace);
            }

            return names;
        }

        private static string WithoutArity(string name)
        {
            var tick = name.IndexOf('`');
            if (tick < 0)
                return name;

            return name.Substring(0, tick);
        }
    }
}
