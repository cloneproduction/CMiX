// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Colors.Modifiers;
using CMiX.Core.Compositing;
using CMiX.Core.Materials;
using CMiX.Core.Modifiers;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Tests.Support
{
    // Fills a new project with one item of every type that a list can hold, at each level.
    internal static class ProjectWithEveryItem
    {
        // The parts of an item, and the project: no list holds them.
        private static readonly HashSet<Type> NotItems = new()
        {
            typeof(Project), typeof(Material), typeof(Text3DSettings), typeof(LocalReflection),
        };

        // Every type that a list of the project can hold.
        public static IReadOnlyList<Type> ItemTypes { get; } = TypesOf<IPrefab>()
            .Where(type => !NotItems.Contains(type))
            .Concat(new[] { typeof(RedisAddress), typeof(BeatStep) })
            .Distinct()
            .ToList();

        public static void Fill(Project project)
        {
            project.RedisAddressRegistry.AddAddress();

            var composition = (Composition)Add(project.CompositionManager, typeof(Composition));
            foreach (var filter in TypesOf<ITextureFilter>())
                FillFilter(Add(composition.TextureModifierManager, filter), typeof(LFOModulator));
            FillModifiers(composition.ModifierManager, typeof(Composition));

            FillLayer((Layer)Add(composition.LayerManager, typeof(Layer)));
        }

        private static void FillLayer(Layer layer)
        {
            FillFilter(Add(layer.TextureModifierManager, typeof(Blur)), TypesOf<IModulator>().ToArray());
            FillModifiers(layer.ModifierManager, typeof(Layer));

            foreach (var type in TypesOf<IModelEntity>())
                FillEntity(Add(layer.ModelEntityManager, type));

            var camera = (Camera)Add(layer.CameraManager, typeof(Camera));
            FillModifiers(camera.ModifierManager, typeof(Camera));
            var light = (LightEntity)Add(layer.LightManager, typeof(LightEntity));
            FillModifiers(light.ModifierManager, typeof(LightEntity));
        }

        private static void FillEntity(IControl entity)
        {
            if (entity is IModifiable modifiable)
                FillModifiers(modifiable.ModifierManager, entity.GetType());

            if (entity is ITexturable texturable)
            {
                foreach (var source in TypesOf<ITextureSource>())
                    FillSource(Add(texturable.Texture.DiffuseTexture.TextureManager, source));
                FillSource(Add(texturable.Texture.MaskTexture.TextureManager, typeof(BubbleNoise)));
            }

            if (entity is Entity solid)
            {
                FillSource(Add(solid.Mesh.ExplodeTriangleTextureManager, typeof(Image)));
                FillSource(Add(solid.Mesh.DisplacementTextureManager, typeof(Image)));
            }
        }

        // Each owner type has the modifiers that its panel offers. The modulators of a modifier come with it.
        private static void FillModifiers(PrefabManager list, Type owner)
        {
            foreach (var type in TypesOf<IModifier>().Where(type => ListRules.CanHold(owner, type)))
            {
                var modifier = Add(list, type);
                if (modifier is ColorPaletteModifier palette)
                    Add(palette.ColorManager, typeof(Compositing.Color));
                if (modifier is IModulatable modulatable)
                    FillModulators(modulatable, TypesOf<IModulator>().ToArray());
            }
        }

        private static void FillSource(IControl source)
        {
            if (source is ITextureModifiable modifiable)
                FillFilter(Add(modifiable.TextureModifierManager, typeof(Blur)), typeof(LFOModulator));
            if (source is IModulatable modulatable)
                FillModulators(modulatable, typeof(LFOModulator));
        }

        private static void FillFilter(IControl filter, params Type[] modulators)
        {
            FillModulators((IModulatable)filter, modulators);
            foreach (var selector in ((TextureFilterBase)filter).TextureSelectors)
                FillModulators((IModulatable)Add(selector, typeof(CheckerBoard)), typeof(LFOModulator));
        }

        private static void FillModulators(IModulatable owner, params Type[] modulators)
        {
            foreach (var type in modulators)
            {
                if (Add(owner.ModulatorManager, type) is BeatStepModulator steps)
                    Add(steps.StepManager, typeof(BeatStep));
            }
        }

        private static IControl Add(PrefabManager list, Type type)
        {
            list.AddItem(type);
            return list.SelectedItem;
        }

        private static IEnumerable<Type> TypesOf<T>() =>
            typeof(IControl).Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract && typeof(T).IsAssignableFrom(type))
                .OrderBy(type => type.FullName, StringComparer.Ordinal);
    }
}
