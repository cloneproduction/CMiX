// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Reflection;

namespace CMiX.Core.Texturing.Sources
{
    // Sets the category of a texture source type. A derived type inherits it. Every source must carry one.
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public sealed class SourceCategoryAttribute : Attribute
    {
        private static readonly ConcurrentDictionary<Type, SourceCategory> Cache = new();

        public SourceCategoryAttribute(SourceCategory category) => Category = category;

        public SourceCategory Category { get; }

        public static SourceCategory Of(Type sourceType) =>
            Cache.GetOrAdd(sourceType, type =>
            {
                var attribute = type.GetCustomAttribute<SourceCategoryAttribute>();
                if (attribute is null)
                    throw new InvalidOperationException($"{type.Name} has no SourceCategoryAttribute.");
                return attribute.Category;
            });
    }
}
