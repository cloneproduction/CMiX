// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls.Texture;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every texture input of a filter view is the shared SelectorTexture. A new filter is found by reflection.
    public class SelectorTextureTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static IEnumerable<Type> FilterTypes() =>
            typeof(TextureFilterBase).Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract && typeof(TextureFilterBase).IsAssignableFrom(type))
                .OrderBy(type => type.Name, StringComparer.Ordinal);

        private Control ShowFilterView(TextureFilterBase filter)
        {
            var view = (Control)Activator.CreateInstance(typeof(PanelFilter).Assembly.GetType("CMiX.Studio.Avalonia.Views." + filter.GetType().Name)!)!;
            view.DataContext = filter;
            windows.Add(new Window { Content = view, Width = 500, Height = 2000 }).Show();
            Dispatcher.UIThread.RunJobs();
            foreach (var expander in view.GetVisualDescendants().OfType<ExpanderIndented>().ToList())
                expander.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        [AvaloniaFact]
        public void Scan_EveryFilterViewWithASelector_UsesSelectorTexture()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var scanned = 0;

            foreach (var type in FilterTypes())
            {
                var filter = (TextureFilterBase)factory.Create(type);
                var selectors = filter.TextureSelectors.ToList();
                if (selectors.Count == 0)
                    continue;

                var view = ShowFilterView(filter);
                var shown = view.GetVisualDescendants().OfType<SelectorTexture>().Select(selector => selector.DataContext).ToList();

                Assert.True(selectors.Count == shown.Count, $"{type.Name} shows {shown.Count} SelectorTexture for {selectors.Count} selectors.");
                Assert.All(selectors, selector => Assert.Contains(selector, shown));
                Assert.All(view.GetVisualDescendants().OfType<SelectorPrefab>(),
                    prefab => Assert.True(prefab.FindAncestorOfType<SelectorTexture>() is not null, $"{type.Name} holds a SelectorPrefab outside a SelectorTexture."));
                scanned++;
            }

            Assert.Equal(12, scanned);
        }
    }
}
