// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Color = Avalonia.Media.Color;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The groups of the inspector for a layer and an entity: a list group has its kind icon, its kind colour and the count of its list.
    // A group of values has an icon and no kind colour. Some closed groups show a summary.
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

        private static Color Token(string key) => (Color)Application.Current!.FindResource(key)!;

        private static Color ColorOf(IBrush? brush) => ((ISolidColorBrush)brush!).Color;

        private static (Layer layer, TabLayerPostFX view) ShowLayer()
        {
            var layer = (Layer)Factory().Create(typeof(Layer));
            return (layer, new TabLayerPostFX { DataContext = layer });
        }

        [AvaloniaFact]
        public void Show_TheTextureFiltersOfALayerWithTwoFilters_HasTheFilterIconColourAndCountTwo()
        {
            var (layer, view) = ShowLayer();
            layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            Show(view);

            var group = Group(view, "Texture Filters");

            Assert.Equal("Filter", group.IconKey);
            Assert.Equal(Token("CategoryFilter"), ColorOf(group.IconBrush));
            Assert.Equal(2, group.Count);
        }

        [AvaloniaFact]
        public void AddItem_AModifierOfALayer_RaisesTheCountOfTheModifiersGroup()
        {
            var (layer, view) = ShowLayer();
            Show(view);
            var group = Group(view, "Modifiers");
            Assert.Equal(0, group.Count);

            layer.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.ScaleModifier));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Modifier", group.IconKey);
            Assert.Equal(Token("CategoryModifier"), ColorOf(group.IconBrush));
            Assert.Equal(1, group.Count);
        }

        [AvaloniaFact]
        public void Show_TheAmbientOcclusionOfALayer_HasThePostFXIconNoKindColourAndTheSummaryOnOrOff()
        {
            var (layer, view) = ShowLayer();
            Show(view);
            var group = view.GetVisualDescendants().OfType<Views.AmbientOcclusion>().Single().GetVisualDescendants().OfType<ExpanderIndented>().First();
            Assert.Equal("Off", group.Summary);

            layer.AmbientOcclusion.IsEnabled.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("PostFX", group.IconKey);
            Assert.Null(group.IconBrush);
            Assert.Equal("On", group.Summary);
        }

        [AvaloniaFact]
        public void Show_TheListGroupsOfACompositionWithItems_HaveTheirKindIconColourAndCount()
        {
            var composition = (CMiX.Core.Compositing.Composition)Factory().Create(typeof(CMiX.Core.Compositing.Composition));
            composition.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            composition.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.AlphaModifier));
            composition.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.AlphaModifier));
            var view = Show(new Views.Composition { DataContext = composition });

            var filters = Group(view, "Filters");
            var modifiers = Group(view, "Modifiers");

            Assert.Equal(("Filter", Token("CategoryFilter"), 1), (filters.IconKey, ColorOf(filters.IconBrush), filters.Count));
            Assert.Equal(("Modifier", Token("CategoryModifier"), 2), (modifiers.IconKey, ColorOf(modifiers.IconBrush), modifiers.Count));
        }

        [AvaloniaFact]
        public void AddItem_AFilterOfATextureSource_RaisesTheCountOfItsFilterGroup()
        {
            var source = (CMiX.Core.Texturing.Sources.CheckerBoard)Factory().Create(typeof(CMiX.Core.Texturing.Sources.CheckerBoard));
            var view = Show(new Views.Texture { DataContext = source });
            var group = Group(view, "Filter");
            Assert.Equal(0, group.Count);

            source.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Filter", group.IconKey);
            Assert.Equal(Token("CategoryFilter"), ColorOf(group.IconBrush));
            Assert.Equal(1, group.Count);
        }

        private static (Entity entity, ModelEntity view) ShowEntity()
        {
            var entity = (Entity)Factory().Create(typeof(Entity));
            return (entity, new ModelEntity { DataContext = entity });
        }

        [AvaloniaFact]
        public void Show_TheModifiersOfAnEntityWithOneModifier_HasTheModifierIconColourAndCountOne()
        {
            var (entity, view) = ShowEntity();
            entity.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.ColorModifier));
            Show(view);

            var group = Group(view, "Modifiers");

            Assert.Equal("Modifier", group.IconKey);
            Assert.Equal(Token("CategoryModifier"), ColorOf(group.IconBrush));
            Assert.Equal(1, group.Count);
        }

        [AvaloniaFact]
        public void Show_TheTextureOfAnEntityWithTwoTextures_HasTheTextureIconColourAndCountTwo()
        {
            var (entity, view) = ShowEntity();
            entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.CheckerBoard));
            entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.BubbleNoise));
            Show(view);

            var group = Group(view, "Texture");

            Assert.Equal("Texture", group.IconKey);
            Assert.Equal(Token("CategoryTexture"), ColorOf(group.IconBrush));
            Assert.Equal(2, group.Count);
        }

        public static TheoryData<string, string> ValueGroupsOfAnEntity => new()
        {
            { "Transform", "TexTransform" },
            { "Material", "Coloration" },
            { "Geometry", "Cube" },
            { "Transform Texture", "TexTransform" },
        };

        [AvaloniaTheory]
        [MemberData(nameof(ValueGroupsOfAnEntity))]
        public void Show_AValueGroupOfAnEntity_HasItsIconAndNoKindColour(string header, string iconKey)
        {
            var (_, view) = ShowEntity();
            Show(view);

            var group = Group(view, header);

            Assert.Equal(iconKey, group.IconKey);
            Assert.Null(group.IconBrush);
            Assert.Equal(0, group.Count);
        }

        [AvaloniaFact]
        public void Value_TheMeshTypeOfAnEntity_IsTheSummaryOfTheGeometryGroup()
        {
            var (entity, view) = ShowEntity();
            Show(view);
            var group = Group(view, "Geometry");

            entity.Mesh.MeshTypeSelector.Value = MeshType.Box;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Box", group.Summary);
        }

        [AvaloniaFact]
        public void Value_ThePipelineOfAnEntity_IsTheSummaryOfTheMaterialGroup()
        {
            var (entity, view) = ShowEntity();
            Show(view);

            Assert.Equal(entity.Material.MaterialSettings.Pipeline.Value.ToString(), Group(view, "Material").Summary);
        }
    }
}
