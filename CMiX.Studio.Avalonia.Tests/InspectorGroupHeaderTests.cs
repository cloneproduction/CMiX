// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Badges;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Badges;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The groups of the inspector for a layer and an entity: a list group has its kind icon, its kind colour and the count of its list.
    // A group of values has an icon and no kind colour.
    public class InspectorGroupHeaderTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static ControlFactory Factory() => TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        private T Show<T>(T view) where T : Control
        {
            windows.Add(new Window { Content = view, Width = 500, Height = 2000 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        private static ExpanderIndented Group(Control view, string header) =>
            view.GetVisualDescendants().OfType<ExpanderIndented>().First(expander => Equals(expander.Header, header));

        private static IReadOnlyList<KindCount> KindCounts(ExpanderIndented group) => SectionBadges.GetState(group)!.KindCounts;

        private static (Layer layer, TabLayerPostFX view) ShowLayer()
        {
            var layer = (Layer)Factory().Create(typeof(Layer));
            return (layer, new TabLayerPostFX { DataContext = layer });
        }

        [AvaloniaFact]
        public void Show_TheFiltersOfALayerWithTwoFilters_HasTheFilterIconColourAndCountTwo()
        {
            var (layer, view) = ShowLayer();
            layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            Show(view);

            var group = Group(view, "Filters");

            Assert.Equal(new[] { new KindCount(TreeCategory.Filter, 2) }, KindCounts(group));
        }

        [AvaloniaFact]
        public void AddItem_AModifierOfALayer_RaisesTheCountOfTheModifiersGroup()
        {
            var (layer, view) = ShowLayer();
            Show(view);
            var group = Group(view, "Modifiers");
            Assert.Empty(KindCounts(group));

            layer.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.ScaleModifier));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { new KindCount(TreeCategory.Modifier, 1) }, KindCounts(group));
        }

        [AvaloniaFact]
        public void Show_TheAmbientOcclusionOfALayer_HasNoIcon()
        {
            var (layer, view) = ShowLayer();
            Show(view);
            var group = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.AmbientOcclusion>().Single().GetVisualDescendants().OfType<ExpanderIndented>().First();

            layer.AmbientOcclusion.IsEnabled.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Null(SectionBadges.GetState(group));
        }

        [AvaloniaFact]
        public void Show_TheListGroupsOfACompositionWithItems_HaveTheirKindIconColourAndCount()
        {
            var composition = (CMiX.Core.Compositing.Composition)Factory().Create(typeof(CMiX.Core.Compositing.Composition));
            composition.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            composition.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.AlphaModifier));
            composition.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.AlphaModifier));
            var view = Show(new CMiX.Studio.Avalonia.Views.Composition { DataContext = composition });

            var filters = Group(view, "Filters");
            var modifiers = Group(view, "Modifiers");

            Assert.Equal(new[] { new KindCount(TreeCategory.Filter, 1) }, KindCounts(filters));
            Assert.Equal(new[] { new KindCount(TreeCategory.Modifier, 2) }, KindCounts(modifiers));
        }

        [AvaloniaFact]
        public void AddItem_AFilterOfATextureSource_RaisesTheCountOfItsFilterGroup()
        {
            var source = (CMiX.Core.Texturing.Sources.CheckerBoard)Factory().Create(typeof(CMiX.Core.Texturing.Sources.CheckerBoard));
            var view = Show(new CMiX.Studio.Avalonia.Views.Texture { DataContext = source });
            var group = Group(view, "Filter");
            Assert.Empty(KindCounts(group));

            source.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { new KindCount(TreeCategory.Filter, 1) }, KindCounts(group));
        }

        private static (Entity entity, PanelEntity view) ShowEntity()
        {
            var entity = (Entity)Factory().Create(typeof(Entity));
            return (entity, new PanelEntity { DataContext = entity });
        }

        [AvaloniaFact]
        public void Show_TheModifiersOfAnEntityWithOneModifier_HasTheModifierIconColourAndCountOne()
        {
            var (entity, view) = ShowEntity();
            entity.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.ColorModifier));
            Show(view);

            var group = Group(view, "Modifiers");

            Assert.Equal(new[] { new KindCount(TreeCategory.Modifier, 1) }, KindCounts(group));
        }

        [AvaloniaFact]
        public void Show_TheTextureOfAnEntityWithTwoTextures_HasTheTextureIconColourAndCountTwo()
        {
            var (entity, view) = ShowEntity();
            entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.CheckerBoard));
            entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.BubbleNoise));
            Show(view);

            var group = Group(view, "Texture");

            Assert.Equal(new[] { new KindCount(TreeCategory.Texture, 2) }, KindCounts(group));
        }

        public static TheoryData<string> ValueGroupsOfAnEntity => new()
        {
            "Transform",
            "Material",
            "Geometry",
            "Transform Texture",
        };

        [AvaloniaTheory]
        [MemberData(nameof(ValueGroupsOfAnEntity))]
        public void Show_AValueGroupOfAnEntity_HasNoIconAndNoCount(string header)
        {
            var (_, view) = ShowEntity();
            Show(view);

            var group = Group(view, header);

            Assert.Null(SectionBadges.GetState(group));
        }
    }
}
