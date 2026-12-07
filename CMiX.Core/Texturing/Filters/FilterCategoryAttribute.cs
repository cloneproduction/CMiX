// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Reflection;

namespace CMiX.Core.Texturing.Filters
{
    // Sets the category of a filter type. A derived type inherits it. Every filter must carry one.
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public sealed class FilterCategoryAttribute : Attribute
    {
        private static readonly ConcurrentDictionary<Type, FilterCategory> Cache = new();

        public FilterCategoryAttribute(FilterCategory category) => Category = category;

        public FilterCategory Category { get; }

        public static FilterCategory Of(Type filterType) =>
            Cache.GetOrAdd(filterType, type =>
            {
                var attribute = type.GetCustomAttribute<FilterCategoryAttribute>();
                if (attribute == null)
                    throw new InvalidOperationException($"{type.Name} has no FilterCategoryAttribute.");
                return attribute.Category;
            });
    }
}
