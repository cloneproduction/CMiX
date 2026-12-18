// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    // Loads the templates of PrefabListItemTemplates.axaml once, in order: a derived type comes before its base type.
    public class PrefabListItemTemplates : IDataTemplate
    {
        private static readonly Lazy<DataTemplates> Templates = new(LoadTemplates);

        public bool Match(object? data)
        {
            return data is not null && Templates.Value.Any(template => template.Match(data));
        }

        public Control? Build(object? data)
        {
            return Templates.Value.FirstOrDefault(template => template.Match(data))?.Build(data);
        }

        private static DataTemplates LoadTemplates()
        {
            var uri = new Uri("avares://CMiX.Studio.Avalonia/Views/Prefabs/PrefabListItemTemplates.axaml");
            return (DataTemplates)AvaloniaXamlLoader.Load(uri, null);
        }
    }
}
