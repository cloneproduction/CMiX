// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace CMiX.Studio.Avalonia.Views
{
    // Finds the view of a model by name: the view has the type name of the model. The views are
    // the controls in the root namespace. A child namespace holds support controls.
    public class ViewModelToViewTemplate : IDataTemplate
    {
        private readonly Assembly _viewsAssembly;
        private readonly string _rootNamespace;
        private readonly Dictionary<Type, Type?> _cache = new();
        private Dictionary<string, Type>? _index;

        public ViewModelToViewTemplate()
            : this(typeof(ViewsAssemblyMarker).Assembly, typeof(ViewsAssemblyMarker).Namespace!)
        {
        }

        public ViewModelToViewTemplate(Assembly viewsAssembly, string rootNamespace)
        {
            _viewsAssembly = viewsAssembly;
            _rootNamespace = rootNamespace;
        }

        public bool Match(object? data)
        {
            return data is not null && ResolveViewType(data.GetType()) is not null;
        }

        public Control Build(object? data)
        {
            var viewType = ResolveViewType(data!.GetType());
            if (viewType is null)
                throw new InvalidOperationException($"No view found for view model type '{data.GetType().Name}'.");

            return (Control)Activator.CreateInstance(viewType)!;
        }

        private Type? ResolveViewType(Type vmType)
        {
            if (_cache.TryGetValue(vmType, out var cached))
                return cached;

            _index ??= BuildIndex();
            _index.TryGetValue(vmType.Name, out var viewType);
            _cache[vmType] = viewType;
            return viewType;
        }

        private Dictionary<string, Type> BuildIndex()
        {
            return _viewsAssembly.GetTypes().Where(IsView).ToDictionary(type => type.Name);
        }

        private bool IsView(Type type)
        {
            if (!type.IsClass || type.IsAbstract || !typeof(Control).IsAssignableFrom(type))
                return false;

            return type.Namespace == _rootNamespace;
        }
    }
}
