// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Factories
{
    public class ItemIdsTests
    {
        private static PrefabManager DiffuseListOf(Entity entity) => entity.Texture.DiffuseTexture.TextureManager;

        [Fact]
        public void Assign_AListInAPart_GivesItTheItemAsOwner()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            var entity = (Entity)factory.Create(typeof(Entity));

            Assert.Same(entity, DiffuseListOf(entity).Collection.Owner);
        }

        [Fact]
        public void Assign_ADuplicate_GivesItsListsTheCopyAsOwner()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var entities = ((Layer)factory.Create(typeof(Layer))).ModelEntityManager;
            entities.AddItem(typeof(Entity));
            var source = (Entity)entities.SelectedItem;

            var copy = (Entity)entities.DuplicateItem(source);

            Assert.Same(copy, DiffuseListOf(copy).Collection.Owner);
            Assert.Same(source, DiffuseListOf(source).Collection.Owner);
        }

        [Fact]
        public void Assign_EveryItemKind_LeavesNoTextureListWithoutAnOwner()
        {
            var provider = TestServiceProviderFactory.Create();
            ProjectWithEveryItem.Fill(provider.GetRequiredService<Project>());
            var repository = provider.GetRequiredService<ControlRepository>();

            var lists = repository.Textures.SelectMany(repository.GetCollectionManagers).Distinct().ToList();

            Assert.True(lists.Count > 10, $"Only {lists.Count} texture lists were found.");
            Assert.DoesNotContain(lists, list => list.Owner == null);
        }
    }
}
