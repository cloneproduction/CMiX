// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Prefabs;

// An item with modifiers makes its modifier list and ends it.
public class ItemModifiableTests
{
    private static T Create<T>() where T : ItemModifiable =>
        (T)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(T));

    [Theory]
    [InlineData(typeof(Entity))]
    [InlineData(typeof(TextEntity))]
    [InlineData(typeof(Camera))]
    [InlineData(typeof(LightEntity))]
    public void Create_OfAnItemWithModifiers_MakesItsModifierList(Type kind)
    {
        var control = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(kind);

        var item = Assert.IsAssignableFrom<ItemModifiable>(control);
        Assert.NotNull(item.ModifierManager);
        Assert.True(item.ModifierManagerIsExpanded);
    }

    [Fact]
    public void Dispose_CalledTwice_DisposesTheListWithNoError()
    {
        var camera = Create<Camera>();
        camera.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        Assert.Single(camera.ModifierManager.ManagerData.Items);

        camera.Dispose();
        camera.Dispose();

        Assert.Empty(camera.ModifierManager.ManagerData.Items);
    }

    [Fact]
    public void Dispose_OfAnEntity_DisposesTheModifierListAndTheMesh()
    {
        var entity = Create<Entity>();
        var modifiers = entity.ModifierManager;
        var textures = new[]
        {
            entity.Mesh.ExplodeTriangleTextureManager,
            entity.Mesh.DisplacementTextureManager,
            entity.Texture.DiffuseTexture.TextureManager,
            entity.Texture.MaskTexture.TextureManager,
        };
        modifiers.Edits.AddItem(typeof(ScaleModifier));
        foreach (var list in textures)
            list.Edits.AddItem(typeof(CheckerBoard));
        Assert.All(textures.Append(modifiers), list => Assert.Single(list.ManagerData.Items));

        // The base class calls the override of the entity.
        ((ItemModifiable)entity).Dispose();

        Assert.All(textures.Append(modifiers), list => Assert.Empty(list.ManagerData.Items));
    }
}
